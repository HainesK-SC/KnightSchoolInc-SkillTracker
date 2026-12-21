#!/bin/bash
# Installs Terraform into ~/bin. CloudShell keeps only your home folder between
# sessions, so a normal system install would vanish; ~/bin survives.
set -euo pipefail

TF_VERSION="$(curl -fsSL https://checkpoint-api.hashicorp.com/v1/check/terraform | grep -o '"current_version":"[^"]*"' | cut -d'"' -f4)"

case "$(uname -m)" in
  x86_64)  ARCH="amd64" ;;
  aarch64) ARCH="arm64" ;;
  *) echo "Unsupported CPU: $(uname -m)"; exit 1 ;;
esac

mkdir -p "$HOME/bin"
curl -fsSLo /tmp/terraform.zip \
  "https://releases.hashicorp.com/terraform/${TF_VERSION}/terraform_${TF_VERSION}_linux_${ARCH}.zip"
unzip -o -q /tmp/terraform.zip -d "$HOME/bin"
rm /tmp/terraform.zip

if ! grep -q 'HOME/bin' "$HOME/.bashrc"; then
  echo 'export PATH="$HOME/bin:$PATH"' >> "$HOME/.bashrc"
fi
export PATH="$HOME/bin:$PATH"

if ! grep -q 'TF_DATA_DIR' "$HOME/.bashrc"; then
  echo 'export TF_DATA_DIR=/tmp/terraform-data' >> "$HOME/.bashrc"
fi
export TF_DATA_DIR=/tmp/terraform-data

terraform version
