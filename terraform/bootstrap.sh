#!/bin/bash

# =============================================================================
# Knight School - EC2 bootstrap script
#
# Prepares a fresh Ubuntu 24.04 (x86_64) EC2 instance to run the app stack:
#   1. System package update
#   2. 2 GB swap file (persists across reboots)
#   3. Docker Engine + Compose plugin (from Docker's official repo)
#   4. Lets the 'ubuntu' user run Docker without sudo
#   5. Verifies everything
#
# HOW TO USE
#   Option A - automatically at launch (EC2 "User data"):
#     Launch instance -> Advanced details -> User data -> paste this whole file.
#     It runs once, as root, on the instance's first boot.
#     Watch progress after SSH-ing in:   cloud-init status --wait
#     Full log:                          /var/log/knightschool-bootstrap.log
#
#   Option B - manually on an existing instance:
#     scp it over, then:   sudo bash bootstrap.sh
#
# Safe to run more than once: every step checks whether it's already done.
#
# NEVER put secrets (passwords, JWT keys, connection strings) in this file.
# User data is visible in the EC2 console and readable from inside the
# instance. Secrets belong in SSM Parameter Store.
# =============================================================================
set -euo pipefail   # stop on any error, unset variable, or failed pipe

# ----- Settings --------------------------------------------------------------
APP_USER="ubuntu"   # the user that will run docker commands
SWAP_SIZE="2G"      # swap file size
SWAP_FILE="/swapfile"
AUTO_REBOOT="${auto_reboot:-false}" # header sets it; manual runs default to false
                    # (handy for user data; leave "false" for manual runs)
LOG_FILE="/var/log/knightschool-bootstrap.log"
AWS_REGION="${AWS_REGION:-us-east-1}"
SSM_PREFIX="${SSM_PREFIX:-/knightschool/prod}"
CONFIG_BASE_URL="${CONFIG_BASE_URL:?CONFIG_BASE_URL must be set}"
APP_DIR="/opt/knightschool"
COMPOSE_FILE_NAME="compose.production.yml"

# Send all output to the screen AND the log file
exec > >(tee -a "$LOG_FILE") 2>&1

log() {
  echo "[bootstrap] $(date '+%Y-%m-%d %H:%M:%S') $*"
}

# ----- Pre-flight checks -----------------------------------------------------
if [ "$(id -u)" -ne 0 ]; then
  echo "This script must run as root. Use: sudo bash bootstrap.sh"
  exit 1
fi

# shellcheck disable=SC1091  # system file, only exists on the target machine
. /etc/os-release
if [ "${ID}" != "ubuntu" ]; then
  echo "This script supports Ubuntu only (found: ${ID})."
  exit 1
fi

# Keep apt from stopping to ask questions (there's no one to answer in user data)
export DEBIAN_FRONTEND=noninteractive
export NEEDRESTART_MODE=a

# Wait up to 5 minutes if another apt/dpkg process holds the lock.
# On first boot, Ubuntu's automatic updates often run at the same time.
APT_GET=(apt-get -y -o DPkg::Lock::Timeout=300
         -o Dpkg::Options::=--force-confdef
         -o Dpkg::Options::=--force-confold)

wait_for_apt() {
  local waited=0
  while fuser /var/lib/dpkg/lock-frontend /var/lib/apt/lists/lock >/dev/null 2>&1; do
    if [ "$waited" -ge 300 ]; then
      log "Gave up waiting for the apt lock after 5 minutes."
      exit 1
    fi
    log "Another apt process is running; waiting..."
    sleep 10
    waited=$((waited + 10))
  done
}

log "Starting bootstrap on $(hostname) (${PRETTY_NAME})"

# ----- 1. System update ------------------------------------------------------
log "Step 1/5: Updating system packages"
wait_for_apt
"${APT_GET[@]}" update
"${APT_GET[@]}" upgrade

# ----- 2. Swap file ----------------------------------------------------------
log "Step 2/5: Configuring ${SWAP_SIZE} swap"
if swapon --show=NAME --noheadings | grep -qx "$SWAP_FILE"; then
  log "Swap already active - skipping"
else
  if [ ! -f "$SWAP_FILE" ]; then
    fallocate -l "$SWAP_SIZE" "$SWAP_FILE"
  fi
  chmod 600 "$SWAP_FILE"
  mkswap "$SWAP_FILE"
  swapon "$SWAP_FILE"
fi

# Make swap survive reboots (Learner Lab restarts the instance every session)
if ! grep -q "^${SWAP_FILE} " /etc/fstab; then
  echo "${SWAP_FILE} none swap sw 0 0" >> /etc/fstab
fi

# ----- 3. Docker Engine + Compose plugin -------------------------------------
log "Step 3/5: Installing Docker"
if command -v docker >/dev/null 2>&1; then
  log "Docker already installed - skipping"
else
  wait_for_apt
  "${APT_GET[@]}" install ca-certificates curl

  # Docker's signing key, so apt can verify the packages are genuine
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc

  # Docker's apt repository for this Ubuntu release
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu ${UBUNTU_CODENAME:-$VERSION_CODENAME} stable" \
    > /etc/apt/sources.list.d/docker.list

  "${APT_GET[@]}" update
  "${APT_GET[@]}" install docker-ce docker-ce-cli containerd.io \
                          docker-buildx-plugin docker-compose-plugin
fi

# Start Docker now and on every boot, so containers return after lab restarts
systemctl enable --now containerd docker

# ----- 4. Docker access for the app user -------------------------------------
log "Step 4/5: Adding '${APP_USER}' to the docker group"
if id "$APP_USER" >/dev/null 2>&1; then
  usermod -aG docker "$APP_USER"
else
  log "WARNING: user '${APP_USER}' does not exist - skipped"
fi

# ----- 5. Verify -------------------------------------------------------------
log "Step 5/5: Verifying"
docker --version
docker compose version
docker run --rm hello-world >/dev/null && log "Docker test container ran OK"
free -h
echo "docker service at boot: $(systemctl is-enabled docker)"

# ----- 6. AWS CLI ------------------------------------------------------------
log "Step 6: Installing the AWS CLI"
export PATH="$PATH:/snap/bin"       # snap installs here; cloud-init's PATH may not include it
if ! command -v aws >/dev/null 2>&1; then
  snap install aws-cli --classic
fi
aws --version

# ----- 7. Deployment files ---------------------------------------------------
log "Step 7: Downloading deployment files"
mkdir -p "$APP_DIR"
curl -fsSL "$CONFIG_BASE_URL/$COMPOSE_FILE_NAME" -o "$APP_DIR/$COMPOSE_FILE_NAME"
curl -fsSL "$CONFIG_BASE_URL/Caddyfile" -o "$APP_DIR/Caddyfile"

# ----- 8. .env from SSM Parameter Store --------------------------------------
log "Step 8: Writing .env from SSM ($SSM_PREFIX)"
TMP_ENV="$(mktemp)"
chmod 600 "$TMP_ENV"

# Each parameter /knightschool/prod/NAME becomes NAME='value'.
# Single quotes stop Compose from expanding $ inside values.
aws ssm get-parameters-by-path \
    --region "$AWS_REGION" --path "$SSM_PREFIX" --with-decryption \
    --query 'Parameters[*].[Name,Value]' --output text |
while IFS=$'\t' read -r name value; do
  key="${name##*/}"                  # keep only the part after the last /
  if [[ "$value" == *"'"* ]]; then
    log "ERROR: $key contains a single quote, which .env cannot hold. Change it in SSM."
    exit 1
  fi
  printf "%s='%s'\n" "$key" "$value" >> "$TMP_ENV"
done

# Fail early if the essentials are missing (never print the values)
for required in SA_PASSWORD JWT_KEY DOMAIN IMAGE_PREFIX IMAGE_TAG; do
  if ! grep -q "^${required}=" "$TMP_ENV"; then
    log "ERROR: $required not found under $SSM_PREFIX"
    exit 1
  fi
done

mv "$TMP_ENV" "$APP_DIR/.env"
chown root:root "$APP_DIR/.env"
chmod 600 "$APP_DIR/.env"
log ".env written with $(wc -l < "$APP_DIR/.env") settings"

# ----- 9. Wait for DNS -------------------------------------------------------
# Caddy requests a certificate on start; if DNS doesn't point here yet the
# request fails, and Let's Encrypt allows only 5 failures per hour.
DOMAIN="$(grep '^DOMAIN=' "$APP_DIR/.env" | cut -d"'" -f2)"
IMDS_TOKEN="$(curl -fsS -X PUT http://169.254.169.254/latest/api/token \
              -H 'X-aws-ec2-metadata-token-ttl-seconds: 300')"

log "Step 9: Waiting for $DOMAIN to point at this server"
waited=0
while true; do
  my_ip="$(curl -fsS -H "X-aws-ec2-metadata-token: $IMDS_TOKEN" \
           http://169.254.169.254/latest/meta-data/public-ipv4 || true)"
  dns_ip="$(getent ahostsv4 "$DOMAIN" | awk 'NR==1 {print $1}' || true)"

  if [ -n "$my_ip" ] && [ "$my_ip" = "$dns_ip" ]; then
    log "DNS OK: $DOMAIN -> $my_ip"
    break
  fi
  if [ "$waited" -ge 3600 ]; then
    log "WARNING: after 10 minutes $DOMAIN resolves to '${dns_ip}', this server is '${my_ip}'. Starting anyway."
    break
  fi
  sleep 15
  waited=$((waited + 15))
done

# ----- 10. Start the stack ---------------------------------------------------
log "Step 10: Pulling images and starting the stack"
cd "$APP_DIR"
docker compose -f "$COMPOSE_FILE_NAME" pull
docker compose -f "$COMPOSE_FILE_NAME" up -d
docker compose -f "$COMPOSE_FILE_NAME" ps	

# ----- Reboot if a kernel update needs it ------------------------------------
if [ -f /var/run/reboot-required ]; then
  if [ "$AUTO_REBOOT" = "true" ]; then
    log "Bootstrap complete. Rebooting to finish the kernel update..."
    reboot
  else
    log "Bootstrap complete. A reboot is required: run 'sudo reboot'."
  fi
else
  log "Bootstrap complete. No reboot needed."
fi

log "Log out and back in for the docker group change to take effect."

# test comment
