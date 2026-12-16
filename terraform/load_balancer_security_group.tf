
resource "aws_security_group" "security_group_main_app_load_balancer" {
  name = "${var.service_name}__${var.environment}__Security_Group__Application_Load_Balancer"
  description = "Load Balancer security group (${var.service_name}/${var.environment})"
  vpc_id = aws_vpc.vpc_main.id

  tags = {
    Name = "${var.service_name}__${var.environment}__Security_Group__Application_Load_Balancer"
  }
}

// AWS's list of the IP addresses CloudFront uses to connect to origins (e.g. our Load Balancer)
data "aws_ec2_managed_prefix_list" "cloudfront_origin_facing" {
  name = "com.amazonaws.global.cloudfront.origin-facing"
}

// Only allow HTTPS traffic from CloudFront, so people can't bypass CloudFront by going to the Load Balancer directly
// Note: the CloudFront prefix list counts as ~55 rules towards the security group's rules quota
resource "aws_security_group_rule" "security_group_main_app_load_balancer__ingress_port443_cloudfront" {
  security_group_id = aws_security_group.security_group_main_app_load_balancer.id
  type              = "ingress"
  description       = "Allow ingress: Port 443 from CloudFront"
  protocol          = "tcp"
  from_port         = 443
  to_port           = 443
  prefix_list_ids   = [data.aws_ec2_managed_prefix_list.cloudfront_origin_facing.id]
}

resource "aws_security_group_rule" "security_group_main_app_load_balancer__egress_all" {
  security_group_id = aws_security_group.security_group_main_app_load_balancer.id
  type              = "egress"
  description       = "Allow egress: all"
  protocol          = "-1"
  from_port         = 0
  to_port           = 0
  cidr_blocks       = ["0.0.0.0/0"]
}
