// An S3 bucket for backups (of the database and the File Storage S3 bucket)
//
// This bucket uses S3 Object Lock, so backups can't be deleted or overwritten until they are a certain age
//   In COMPLIANCE mode, nobody can delete a backup early - not even the AWS account root user
//   In GOVERNANCE mode, users with the s3:BypassGovernanceRetention permission can delete a backup early
// After the lock has expired, a lifecycle rule automatically deletes the backup
//
// IMPORTANT: Object Lock can't be turned off once a bucket has it, and versioning can't be suspended.
// Think carefully before increasing backups_lock_days - in COMPLIANCE mode we'll pay to store every backup for that long.

locals {
  backups_lock_days = 60
  backups_delete_after_days = 65
}

resource "aws_s3_bucket" "s3_bucket__backups" {
  bucket_prefix = lower("${var.service_name_hyphens}--${var.environment_hyphens}--backups-")
  object_lock_enabled = true
}

resource "aws_s3_bucket_public_access_block" "s3_bucket__backups__public_access_block" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_ownership_controls" "s3_bucket__backups__ownership_controls" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  rule {
    object_ownership = "BucketOwnerEnforced"
  }
}

resource "aws_s3_bucket_versioning" "s3_bucket__backups__versioning" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  versioning_configuration {
    status = "Enabled"  // Object Lock requires versioning
  }
}

// Use S3-managed encryption keys (SSE-S3), not a customer-managed KMS key
// If a KMS key was deleted, all the backups encrypted with it would become unreadable, even though they are locked
resource "aws_s3_bucket_server_side_encryption_configuration" "s3_bucket__backups__encryption" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  rule {
    apply_server_side_encryption_by_default {
      sse_algorithm = "AES256"
    }
  }
}

resource "aws_s3_bucket_object_lock_configuration" "s3_bucket__backups__object_lock" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  rule {
    default_retention {
      mode = var.backups_object_lock_mode
      days = local.backups_lock_days
    }
  }

  depends_on = [aws_s3_bucket_versioning.s3_bucket__backups__versioning]
}

resource "aws_s3_bucket_lifecycle_configuration" "s3_bucket__backups__lifecycle" {
  bucket = aws_s3_bucket.s3_bucket__backups.id

  // On a versioned bucket, "expiring" a file just hides it (by adding a "delete marker")
  // The hidden (noncurrent) version is then permanently deleted the next day
  // If a version is still locked, S3 waits until the lock has expired before deleting it
  rule {
    id = "delete-backups-after-${local.backups_delete_after_days}-days"
    status = "Enabled"

    filter {
      prefix = ""
    }

    expiration {
      days = local.backups_delete_after_days
    }

    noncurrent_version_expiration {
      noncurrent_days = 1
    }

    abort_incomplete_multipart_upload {
      days_after_initiation = 2
    }
  }

  // Tidy up the delete markers left behind once their file's versions have all been deleted
  rule {
    id = "remove-expired-delete-markers"
    status = "Enabled"

    filter {
      prefix = ""
    }

    expiration {
      expired_object_delete_marker = true
    }
  }

  depends_on = [aws_s3_bucket_versioning.s3_bucket__backups__versioning]
}

data "aws_iam_policy_document" "s3_bucket__backups__policy_document" {
  statement {
    sid     = "DenyInsecureTransport"
    effect  = "Deny"
    actions = ["s3:*"]
    resources = [
      aws_s3_bucket.s3_bucket__backups.arn,
      "${aws_s3_bucket.s3_bucket__backups.arn}/*",
    ]

    principals {
      type        = "*"
      identifiers = ["*"]
    }

    condition {
      test     = "Bool"
      variable = "aws:SecureTransport"
      values   = ["false"]
    }
  }
}

resource "aws_s3_bucket_policy" "s3_bucket__backups__policy" {
  bucket = aws_s3_bucket.s3_bucket__backups.id
  policy = data.aws_iam_policy_document.s3_bucket__backups__policy_document.json

  depends_on = [aws_s3_bucket_public_access_block.s3_bucket__backups__public_access_block]
}
