
# Generated once and kept in state. Never regenerate SA_PASSWORD after the
# database exists: SQL Server only reads it when the volume is first created.
resource "random_password" "sa" {
  length           = 32
  min_upper        = 2
  min_lower        = 2
  min_numeric      = 2
  min_special      = 2
  override_special = "!#%*-_=+:?"   # no $ ' " ; - those break .env or the connection string
}

resource "random_password" "jwt" {
  length  = 64
  special = false                    # letters and digits only; 64 chars is plenty for HMAC-SHA256
}

locals {
  secure_settings = {
    SA_PASSWORD    = random_password.sa.result
    JWT_KEY        = random_password.jwt.result
    ADMIN_PASSWORD = var.admin_password
    EMAIL_PASSWORD = var.email_password
  }

  plain_settings = {
    DOMAIN              = var.domain
    IMAGE_PREFIX        = var.image_prefix
    IMAGE_TAG           = local.image_tag
    ADMIN_EMAIL         = var.admin_email
    EMAIL_HOST          = var.email_host
    EMAIL_PORT          = var.email_port
    EMAIL_SECURITY_TYPE = var.email_security_type
    EMAIL_FROM_ADDRESS  = var.email_from_address
    EMAIL_FROM_NAME     = var.email_from_name
    EMAIL_USERNAME      = var.email_username
	EMAIL_PROVIDER      = var.email_provider
	AWS_REGION          = var.aws_region
  }
}

locals {
  # (secure_settings and plain_settings stay as they are)

  # Optional secrets come only from variables, which are known at plan time
  optional_secure_keys = nonsensitive([
    for k, v in { EMAIL_PASSWORD = var.email_password } : k if v != ""
  ])

  # Generated and required secrets are always present: no filtering needed
  secure_keys = toset(concat(
    ["SA_PASSWORD", "JWT_KEY", "ADMIN_PASSWORD"],
    local.optional_secure_keys
  ))
}

resource "aws_ssm_parameter" "secure" {
  for_each = local.secure_keys

  name  = "${var.ssm_prefix}/${each.key}"
  type  = "SecureString"
  value = local.secure_settings[each.key]
}

resource "aws_ssm_parameter" "plain" {
  for_each = toset([for k, v in local.plain_settings : k if v != ""])

  name  = "${var.ssm_prefix}/${each.key}"
  type  = "String"
  value = local.plain_settings[each.key]
}
