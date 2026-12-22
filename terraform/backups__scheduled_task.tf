// Nightly backups of the database and the File Storage S3 bucket
//
// EventBridge Scheduler starts an ECS Fargate task every night
// The task runs the container in /backups (built and pushed to ECR by the GitHub Actions Terraform workflow)
// The container uploads the backups to the locked backups S3 bucket (see s3_bucket__backups.tf)
// If no backup succeeds for 26 hours, a CloudWatch alarm goes off and notifies the SNS topic
//
// See Documentation/Backups.md for how to run a backup manually and how to restore from one

locals {
  backups_name = "${var.service_name_hyphens}--${var.environment_hyphens}--Backups"
  backups_metric_namespace = "${var.service_name}/${var.environment}/Backups"
}


// ---- Container image ----
resource "aws_ecr_repository" "backups" {
  name = lower("${var.service_name_hyphens}-${var.environment_hyphens}-backups")
  image_tag_mutability = "MUTABLE"  // The task always runs the "latest" tag

  image_scanning_configuration {
    scan_on_push = true
  }
}

resource "aws_ecr_lifecycle_policy" "backups" {
  repository = aws_ecr_repository.backups.name

  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the 10 most recent images"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 10
      }
      action = { type = "expire" }
    }]
  })
}


// ---- Database password ----
// ECS reads this when it starts the task, so the password isn't visible in the task definition
resource "aws_ssm_parameter" "backups__postgres_password" {
  name  = "/${var.service_name}/${var.environment}/backups/postgres-password"
  type  = "SecureString"
  value = var.POSTGRES_PASSWORD
}


// ---- Logs ----
resource "aws_cloudwatch_log_group" "backups" {
  name = "/ecs/${local.backups_name}"
  retention_in_days = 90
}


// ---- Networking ----
resource "aws_security_group" "security_group_backups" {
  name = "${var.service_name}__${var.environment}__Security_Group__Backups"
  description = "Backups ECS task security group (${var.service_name}/${var.environment})"
  vpc_id = aws_vpc.vpc_main.id

  tags = {
    Name = "${var.service_name}__${var.environment}__Security_Group__Backups"
  }
}

resource "aws_security_group_rule" "security_group_backups__egress_all" {
  security_group_id = aws_security_group.security_group_backups.id
  type              = "egress"
  description       = "Allow egress: all (database, S3, ECR, CloudWatch)"
  protocol          = "-1"
  from_port         = 0
  to_port           = 0
  cidr_blocks       = ["0.0.0.0/0"]
}

resource "aws_security_group_rule" "security_group_database__ingress_port5432_backups" {
  security_group_id = aws_security_group.security_group_database.id
  type              = "ingress"
  description       = "Allow ingress: Port 5432 from the Backups ECS task"
  protocol          = "tcp"
  from_port         = 5432
  to_port           = 5432
  source_security_group_id = aws_security_group.security_group_backups.id
}


// ---- IAM: the role ECS uses to start the task (pull the image, read the password, write logs) ----
data "aws_iam_policy_document" "backups__assume_role__ecs_tasks" {
  statement {
    effect  = "Allow"
    actions = ["sts:AssumeRole"]

    principals {
      type        = "Service"
      identifiers = ["ecs-tasks.amazonaws.com"]
    }
  }
}

resource "aws_iam_role" "backups__task_execution_role" {
  name = "${local.backups_name}--Task-Execution-Role"
  assume_role_policy = data.aws_iam_policy_document.backups__assume_role__ecs_tasks.json
}

resource "aws_iam_role_policy_attachment" "backups__task_execution_role__ecs" {
  role       = aws_iam_role.backups__task_execution_role.name
  policy_arn = "arn:aws:iam::aws:policy/service-role/AmazonECSTaskExecutionRolePolicy"
}

data "aws_iam_policy_document" "backups__task_execution_role__read_password" {
  statement {
    effect    = "Allow"
    actions   = ["ssm:GetParameters"]
    resources = [aws_ssm_parameter.backups__postgres_password.arn]
  }
}

resource "aws_iam_role_policy" "backups__task_execution_role__read_password" {
  name   = "Read-Postgres-Password"
  role   = aws_iam_role.backups__task_execution_role.id
  policy = data.aws_iam_policy_document.backups__task_execution_role__read_password.json
}


// ---- IAM: the role the backup script runs as ----
// It can read the File Storage bucket and add new backups, but it can't delete anything
data "aws_iam_policy_document" "backups__task_role" {
  statement {
    sid       = "ReadFileStorageBucket"
    effect    = "Allow"
    actions   = ["s3:ListBucket", "s3:GetObject"]
    resources = [
      aws_s3_bucket.s3_bucket__file_storage.arn,
      "${aws_s3_bucket.s3_bucket__file_storage.arn}/*",
    ]
  }

  statement {
    sid       = "WriteBackups"
    effect    = "Allow"
    actions   = ["s3:PutObject", "s3:AbortMultipartUpload"]
    resources = ["${aws_s3_bucket.s3_bucket__backups.arn}/*"]
  }

  statement {
    sid       = "ReportSuccess"
    effect    = "Allow"
    actions   = ["cloudwatch:PutMetricData"]
    resources = ["*"]

    condition {
      test     = "StringEquals"
      variable = "cloudwatch:namespace"
      values   = [local.backups_metric_namespace]
    }
  }
}

resource "aws_iam_role" "backups__task_role" {
  name = "${local.backups_name}--Task-Role"
  assume_role_policy = data.aws_iam_policy_document.backups__assume_role__ecs_tasks.json
}

resource "aws_iam_role_policy" "backups__task_role" {
  name   = "Take-Backups"
  role   = aws_iam_role.backups__task_role.id
  policy = data.aws_iam_policy_document.backups__task_role.json
}


// ---- ECS ----
resource "aws_ecs_cluster" "backups" {
  name = local.backups_name
}

resource "aws_ecs_task_definition" "backups" {
  family                   = local.backups_name
  requires_compatibilities = ["FARGATE"]
  network_mode             = "awsvpc"
  cpu                      = 1024  // 1 vCPU
  memory                   = 2048  // 2 GB
  execution_role_arn       = aws_iam_role.backups__task_execution_role.arn
  task_role_arn            = aws_iam_role.backups__task_role.arn

  // Disk space for the database dump and the zip of the File Storage bucket (they're written to disk before uploading)
  // Increase this if the database grows
  ephemeral_storage {
    size_in_gib = 50
  }

  runtime_platform {
    operating_system_family = "LINUX"
    cpu_architecture        = "X86_64"
  }

  container_definitions = jsonencode([{
    name      = "backups"
    image     = "${aws_ecr_repository.backups.repository_url}:latest"
    essential = true

    environment = [
      { name = "ENVIRONMENT_NAME",    value = var.environment },
      { name = "DB_HOST",             value = aws_rds_cluster.aurora_cluster.endpoint },
      { name = "DB_PORT",             value = tostring(aws_rds_cluster.aurora_cluster.port) },
      { name = "DB_NAME",             value = aws_rds_cluster.aurora_cluster.database_name },
      { name = "DB_USER",             value = aws_rds_cluster.aurora_cluster.master_username },
      { name = "FILE_STORAGE_BUCKET", value = aws_s3_bucket.s3_bucket__file_storage.id },
      { name = "BACKUPS_BUCKET",      value = aws_s3_bucket.s3_bucket__backups.id },
      { name = "METRIC_NAMESPACE",    value = local.backups_metric_namespace },
      { name = "AWS_DEFAULT_REGION",  value = "eu-west-2" },
    ]

    secrets = [
      { name = "DB_PASSWORD", valueFrom = aws_ssm_parameter.backups__postgres_password.arn },
    ]

    logConfiguration = {
      logDriver = "awslogs"
      options = {
        awslogs-group         = aws_cloudwatch_log_group.backups.name
        awslogs-region        = "eu-west-2"
        awslogs-stream-prefix = "backups"
      }
    }
  }])
}


// ---- Schedule ----
data "aws_iam_policy_document" "backups__assume_role__scheduler" {
  statement {
    effect  = "Allow"
    actions = ["sts:AssumeRole"]

    principals {
      type        = "Service"
      identifiers = ["scheduler.amazonaws.com"]
    }
  }
}

resource "aws_iam_role" "backups__scheduler_role" {
  name = "${local.backups_name}--Scheduler-Role"
  assume_role_policy = data.aws_iam_policy_document.backups__assume_role__scheduler.json
}

data "aws_iam_policy_document" "backups__scheduler_role" {
  statement {
    effect    = "Allow"
    actions   = ["ecs:RunTask"]
    resources = ["${aws_ecs_task_definition.backups.arn_without_revision}:*"]
  }

  statement {
    effect    = "Allow"
    actions   = ["iam:PassRole"]
    resources = [
      aws_iam_role.backups__task_execution_role.arn,
      aws_iam_role.backups__task_role.arn,
    ]
  }
}

resource "aws_iam_role_policy" "backups__scheduler_role" {
  name   = "Run-Backups-Task"
  role   = aws_iam_role.backups__scheduler_role.id
  policy = data.aws_iam_policy_document.backups__scheduler_role.json
}

resource "aws_scheduler_schedule" "backups" {
  name = local.backups_name
  description = "Nightly backup of the database and the File Storage S3 bucket"

  // 01:00 UTC: before the database's own backup window (02:00-03:00) and maintenance window (Mon 04:00-05:00)
  schedule_expression = "cron(0 1 * * ? *)"
  schedule_expression_timezone = "UTC"

  flexible_time_window {
    mode = "OFF"
  }

  target {
    arn      = aws_ecs_cluster.backups.arn
    role_arn = aws_iam_role.backups__scheduler_role.arn

    ecs_parameters {
      task_definition_arn = aws_ecs_task_definition.backups.arn_without_revision  // Always run the latest revision
      launch_type         = "FARGATE"
      task_count          = 1

      network_configuration {
        subnets          = [aws_subnet.vpc_main__public_subnet_az1.id, aws_subnet.vpc_main__public_subnet_az2.id]
        security_groups  = [aws_security_group.security_group_backups.id]
        assign_public_ip = true  // The VPC has no NAT gateway, so the task needs a public IP to reach ECR, S3 and CloudWatch
      }
    }

    retry_policy {
      maximum_event_age_in_seconds = 3600
      maximum_retry_attempts       = 3
    }
  }
}


// ---- Alerting ----
// To get emails: in the AWS console, open this SNS topic and add an email subscription
resource "aws_sns_topic" "backups_alerts" {
  name = "${local.backups_name}--Alerts"
}

resource "aws_cloudwatch_metric_alarm" "backups__no_successful_backup" {
  alarm_name        = "${local.backups_name}--No-Successful-Backup-In-26-Hours"
  alarm_description = "No backup of the ${var.environment} database and File Storage bucket has succeeded in the last 26 hours. Check the ${aws_cloudwatch_log_group.backups.name} logs."

  namespace   = local.backups_metric_namespace
  metric_name = "BackupSucceeded"
  statistic   = "Sum"

  period              = 3600  // 1 hour
  evaluation_periods  = 26
  datapoints_to_alarm = 26
  comparison_operator = "LessThanThreshold"
  threshold           = 1
  treat_missing_data  = "breaching"  // No metric = no successful backup

  alarm_actions = [aws_sns_topic.backups_alerts.arn]
  ok_actions    = [aws_sns_topic.backups_alerts.arn]
}


// ---- Outputs (used by the GitHub Actions workflow, and handy for running a backup manually) ----
output "backups_ecr_repository_url" {
  value = aws_ecr_repository.backups.repository_url
}

output "backups_run_task_command" {
  description = "Run this to take a backup now"
  value = join(" ", [
    "aws ecs run-task",
    "--region eu-west-2",
    "--cluster ${aws_ecs_cluster.backups.name}",
    "--task-definition ${aws_ecs_task_definition.backups.family}",
    "--launch-type FARGATE",
    "--network-configuration \"awsvpcConfiguration={subnets=[${aws_subnet.vpc_main__public_subnet_az1.id}],securityGroups=[${aws_security_group.security_group_backups.id}],assignPublicIp=ENABLED}\"",
  ])
}
