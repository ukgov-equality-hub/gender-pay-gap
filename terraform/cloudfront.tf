
data "aws_cloudfront_cache_policy" "cloudfront_cache_policy__managed_caching_disabled" {
  name = "Managed-CachingDisabled"
}

data "aws_cloudfront_origin_request_policy" "cloudfront_origin_request_policy__managed_all_viewer" {
  name = "Managed-AllViewer"
}

resource "aws_cloudfront_cache_policy" "cloudfront_cache_policy__cache_for_1_day" {
  name = "${var.service_name_hyphens}--${var.environment_hyphens}-Cache-Policy--Cache-For-1-Day"
  min_ttl = 300
  default_ttl = 86400
  max_ttl = 86400

  parameters_in_cache_key_and_forwarded_to_origin {
    cookies_config {
      cookie_behavior = "none"
    }
    headers_config {
      header_behavior = "none"
    }
    query_strings_config {
      query_string_behavior = "none"
    }
    
    enable_accept_encoding_brotli = true
    enable_accept_encoding_gzip = true
  }
}

locals {
  distribution__origin_id = "${var.service_name_hyphens}--${var.environment_hyphens}--origin"
}

// Secret header, so the app can tell that a request came through our CloudFront distribution
//
// The Load Balancer only accepts traffic from CloudFront's IP addresses (see load_balancer_security_group.tf)
// but those IP addresses are shared by every CloudFront distribution (including other people's!)
// So, CloudFront adds this secret header to every request, and the app rejects requests without it.
resource "random_password" "cloudfront_origin_verify_secret" {
  length  = 64
  special = false
}

resource "aws_cloudfront_distribution" "distribution" {
  // CloudFront distributions have to be created in the us-east-1 region (for some reason!)
  provider = aws.us-east-1

  comment = "${var.service_name_hyphens}--${var.environment_hyphens}"

  origin {
    // Connect to the Load Balancer over HTTPS, using its "origin" domain name (see "dns_record__load_balancer_origin" in route53.tf)
    domain_name = aws_route53_record.dns_record__load_balancer_origin.fqdn
    origin_id = local.distribution__origin_id

    custom_origin_config {
      http_port = 80
      https_port = 443
      origin_protocol_policy = "https-only"
      origin_ssl_protocols = ["TLSv1.2"]
    }

    // The app rejects requests that don't have this secret header (see CloudFrontOriginVerifyMiddleware)
    // Note: we no longer need to add an "X-Forwarded-Proto" header - the Load Balancer sets it to "https" itself
    custom_header {
      name  = "X-Origin-Verify"
      value = random_password.cloudfront_origin_verify_secret.result
    }
  }

  price_class = "PriceClass_100"

  aliases = ["${var.dns_record_subdomain_including_dot}${data.aws_route53_zone.route_53_zone_for_our_domain.name}"]

  viewer_certificate {
    acm_certificate_arn = aws_acm_certificate_validation.certificate_validation_waiter.certificate_arn
    cloudfront_default_certificate = false
    minimum_protocol_version = "TLSv1.2_2021"
    ssl_support_method = "sni-only"
  }

  enabled = true
  is_ipv6_enabled = true

  default_cache_behavior {
    allowed_methods = ["DELETE", "GET", "HEAD", "OPTIONS", "PATCH", "POST", "PUT"]
    cached_methods = ["GET", "HEAD", "OPTIONS"]
    target_origin_id = local.distribution__origin_id
    cache_policy_id = data.aws_cloudfront_cache_policy.cloudfront_cache_policy__managed_caching_disabled.id
    origin_request_policy_id = data.aws_cloudfront_origin_request_policy.cloudfront_origin_request_policy__managed_all_viewer.id
    viewer_protocol_policy = "redirect-to-https"
    compress = true
  }
  
  ordered_cache_behavior {
    path_pattern = "compiled/*"
    allowed_methods = ["GET", "HEAD", "OPTIONS"]
    cached_methods = ["GET", "HEAD", "OPTIONS"]
    target_origin_id = local.distribution__origin_id
    viewer_protocol_policy = "redirect-to-https"
    cache_policy_id = aws_cloudfront_cache_policy.cloudfront_cache_policy__cache_for_1_day.id
    compress = true
  }
  
  ordered_cache_behavior {
    path_pattern = "assets/*"
    allowed_methods = ["GET", "HEAD", "OPTIONS"]
    cached_methods = ["GET", "HEAD", "OPTIONS"]
    target_origin_id = local.distribution__origin_id
    viewer_protocol_policy = "redirect-to-https"
    cache_policy_id = aws_cloudfront_cache_policy.cloudfront_cache_policy__cache_for_1_day.id
    compress = true
  }

  restrictions {
    geo_restriction {
      restriction_type = "none"
      locations = []
    }
  }
}
