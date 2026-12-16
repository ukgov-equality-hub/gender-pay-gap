
data "aws_route53_zone" "route_53_zone_for_our_domain" {
  name = "gender-pay-gap.service.gov.uk."
}

resource "aws_route53_record" "dns_alias_record" {
  count = var.create_dns_record ? 1 : 0  // Only create this DNS record if "var.create_dns_record" is true

  zone_id = data.aws_route53_zone.route_53_zone_for_our_domain.zone_id
  name    = "${var.dns_record_subdomain_including_dot}${data.aws_route53_zone.route_53_zone_for_our_domain.name}"
  type    = "A"

  alias {
    evaluate_target_health = false
    name = aws_cloudfront_distribution.distribution.domain_name
    zone_id = aws_cloudfront_distribution.distribution.hosted_zone_id
  }
}


//////////////////////////////////////////////////////////////////////////////////
// The Load Balancer's "origin" domain name
//
// CloudFront connects to the Load Balancer using a dedicated "origin" domain name
// (e.g. origin.dev.gender-pay-gap.service.gov.uk), so that the Load Balancer can have
// a valid HTTPS certificate (see https_certificates.tf). We can't get a certificate for the "*.elasticbeanstalk.com" domain.

locals {
  load_balancer_origin_domain_name = "origin.${var.dns_record_subdomain_including_dot}${data.aws_route53_zone.route_53_zone_for_our_domain.name}"
}

resource "aws_route53_record" "dns_record__load_balancer_origin" {
  zone_id = data.aws_route53_zone.route_53_zone_for_our_domain.zone_id
  name    = local.load_balancer_origin_domain_name
  type    = "CNAME"
  ttl     = 300
  records = [aws_elastic_beanstalk_environment.main_app_elastic_beanstalk_environment.cname]
}
