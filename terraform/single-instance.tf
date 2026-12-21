terraform {
  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
	random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }
  }
}

provider "aws" {
  region  = var.aws_region
  profile = var.aws_region
}

# --- Network ---------------------------------------------------------------

resource "aws_vpc" "production_vpc" {
  cidr_block           = "10.0.0.0/24"
  enable_dns_support   = true
  enable_dns_hostnames = true       # off by default in new VPCs; SSM and AWS services expect it

  tags = { Name = "knightschool-vpc" }
}

resource "aws_subnet" "public" {
  vpc_id            = aws_vpc.production_vpc.id     # a reference, no quotes
  cidr_block        = "10.0.0.0/25"
  availability_zone = "ca-central-1a"

  tags = { Name = "knightschool-public" }
}

# The VPC's door to the internet
resource "aws_internet_gateway" "igw" {
  vpc_id = aws_vpc.production_vpc.id
  tags   = { Name = "knightschool-igw" }
}

# "Anything not inside the VPC goes out through the gateway"
resource "aws_route_table" "public" {
  vpc_id = aws_vpc.production_vpc.id

  route {
    cidr_block = "0.0.0.0/0"
    gateway_id = aws_internet_gateway.igw.id
  }

  tags = { Name = "knightschool-public-rt" }
}

# Attaching the route table is what makes the subnet "public"
resource "aws_route_table_association" "public" {
  subnet_id      = aws_subnet.public.id
  route_table_id = aws_route_table.public.id
}

# --- Security group --------------------------------------------------------

resource "aws_security_group" "app" {
  name        = "knightschool-app"
  description = "HTTP and HTTPS in, everything out. No SSH."
  vpc_id      = aws_vpc.production_vpc.id
}

resource "aws_vpc_security_group_ingress_rule" "http" {
  security_group_id = aws_security_group.app.id
  cidr_ipv4         = "0.0.0.0/0"
  from_port         = 80
  to_port           = 80
  ip_protocol       = "tcp"
}

resource "aws_vpc_security_group_ingress_rule" "https" {
  security_group_id = aws_security_group.app.id
  cidr_ipv4         = "0.0.0.0/0"
  from_port         = 443
  to_port           = 443
  ip_protocol       = "tcp"
}

# Outbound: SSM agent, image pulls, Let's Encrypt, package installs
resource "aws_vpc_security_group_egress_rule" "all_out" {
  security_group_id = aws_security_group.app.id
  cidr_ipv4         = "0.0.0.0/0"
  ip_protocol       = "-1"          # -1 = all protocols, all ports
}

# --- AMI --------------------------------------------------------------
data "aws_ami" "ubuntu" {
  most_recent = true
  owners      = ["099720109477"]   # Canonical's AWS account: only official Ubuntu images

  filter {
    name   = "name"
    values = ["ubuntu/images/hvm-ssd*/ubuntu-*-26.04-amd64-server-*"]
  }

  filter {
    name   = "virtualization-type"
    values = ["hvm"]
  }
}

# --- Instance --------------------------------------------------------------

resource "aws_instance" "knightschool_app" {
  ami                    = data.aws_ami.ubuntu.id
  instance_type          = "t3.medium"
  subnet_id              = aws_subnet.public.id
  vpc_security_group_ids = [aws_security_group.app.id]
  iam_instance_profile   = "LabInstanceProfile"     # Learner Lab's; your account will create its own

  root_block_device {
    volume_size = 30
    volume_type = "gp3"
    encrypted   = true
  }

  tags = { 
    Name = "knightschool-app" 
  }

  lifecycle {
    ignore_changes = [ami, user_data]
  }
  
  metadata_options {
    http_tokens                 = "required"
    http_put_response_hop_limit = 2
  }

  user_data = join("\n", [
    templatefile("${path.module}/user-data-header.sh.tftpl", {
      auto_reboot     = "true"
      aws_region      = var.aws_region
      ssm_prefix      = var.ssm_prefix
      config_base_url = "https://raw.githubusercontent.com/${var.github_repo}/${local.config_ref}/deploy"
    }),
    file("${path.module}/bootstrap.sh")
  ])

  user_data_replace_on_change = false

  # The script reads these on first boot, so they must exist before the instance does
  depends_on = [aws_ssm_parameter.secure, aws_ssm_parameter.plain]
}

# A fixed public address that survives stop/start
resource "aws_eip" "app" {
  instance = aws_instance.knightschool_app.id
  domain   = "vpc"

  depends_on = [aws_internet_gateway.igw]          # an EIP needs the gateway to exist first
}

# CloudWatch to reboot server in the event of server unresponsiveness
resource "aws_cloudwatch_metric_alarm" "auto_reboot" {
  alarm_name          = "knightschool-auto-reboot"
  alarm_description   = "Reboots the server if the operating system stops responding for 3 minutes"
  namespace           = "AWS/EC2"
  metric_name         = "StatusCheckFailed_Instance"
  statistic           = "Maximum"
  period              = 60
  evaluation_periods  = 3
  threshold           = 1
  comparison_operator = "GreaterThanOrEqualToThreshold"

  dimensions = {
    InstanceId = aws_instance.knightschool_app.id
  }

  # A built-in AWS action, so no IAM role or SNS topic is needed
  alarm_actions = ["arn:aws:automate:${var.aws_region}:ec2:reboot"]
}

output "public_ip" {
  value = aws_eip.app.public_ip
}

output "site_dns_record" {
  description = "Add this record at your DNS provider so the site's address points at the server"
  value = {
    type  = "A"
    name  = var.domain
    value = aws_eip.app.public_ip
  }
}

