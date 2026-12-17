variable "ssm_prefix" {
  description = "SSM path that holds every app setting"
  type        = string
  default     = "/knightschool/prod"
}

variable "domain" {
  description = "Site address without https://, e.g. app.example.com"
  type        = string
}

variable "image_prefix" {
  description = "Image name without -api/-web, e.g. ghcr.io/yourorg/knightschool (lowercase)"
  type        = string
}

variable "admin_email" {
  type = string
}

variable "admin_password" {
  type      = string
  sensitive = true
}

variable "email_host" {
  type = string
}

variable "email_port" {
  type    = string
  default = "587"
}

variable "email_security_type" {
  type    = string
  default = "StartTls"
}

variable "email_from_address" {
  type = string
}

variable "email_from_name" {
  type    = string
  default = "Knight School Inc."
}

variable "email_username" {
  type    = string
  default = ""
}

variable "email_password" {
  type      = string
  default   = ""
  sensitive = true
}

variable "github_repo" {
  description = "owner/repo that holds deploy/compose.production.yml and deploy/Caddyfile"
  type        = string
}

variable "email_provider" {
  type    = string
  default = "Ses"
}

variable "aws_region" {
  type    = string
  default = "us-east-1"
}

variable "aws_profile" {
  description = "Named AWS CLI profile. Leave unset in CloudShell, which is already signed in."
  type        = string
  default     = null
}

variable "app_version" {
  description = "Release to run, e.g. v1.0.0. Pins both the images and the deploy files."
  type        = string
}

variable "image_tag_override" {
  description = "Emergency only: run a specific image tag (e.g. a commit SHA) instead of app_version"
  type        = string
  default     = null
}

variable "config_ref_override" {
  description = "Emergency only: download deploy files from a specific commit SHA instead of app_version"
  type        = string
  default     = null
}

locals {
  # coalesce picks the first value that isn't null: the override if set, otherwise app_version
  image_tag  = coalesce(var.image_tag_override, var.app_version)
  config_ref = coalesce(var.config_ref_override, var.app_version)
}