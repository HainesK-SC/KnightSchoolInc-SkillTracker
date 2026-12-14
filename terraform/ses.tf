variable "ses_test_recipients" {
  description = "Sandbox only: addresses allowed to RECEIVE email until AWS grants production access. Remove once approved."
  type        = list(string)
  default     = []
}

locals {
  # The sending domain is whatever follows @ in the from-address: one less thing to fill in
  ses_domain = split("@", var.email_from_address)[1]
}

# Verifying the domain lets SES send as any address on it, signed with DKIM
resource "aws_sesv2_email_identity" "domain" {
  email_identity = local.ses_domain
}

# Sandbox recipients: each gets a verification email to click
resource "aws_sesv2_email_identity" "test_recipient" {
  for_each       = toset(var.ses_test_recipients)
  email_identity = each.value
}

output "ses_dkim_records" {
  description = "Add these 3 CNAME records at your DNS provider. SES verifies the domain once they're visible."
  value = [
    for token in aws_sesv2_email_identity.domain.dkim_signing_attributes[0].tokens : {
      type  = "CNAME"
      name  = "${token}._domainkey.${local.ses_domain}"
      value = "${token}.dkim.amazonses.com"
    }
  ]
}