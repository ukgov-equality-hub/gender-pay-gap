# Backups

As well as Aurora's own automated snapshots (kept for 35 days), every night we take:
* a backup of the **database**: a single `pg_dump` file (custom format)
* a backup of the **File Storage S3 bucket**: a single zip file

Both go into a separate, locked backups S3 bucket (`gpg--<env>--backups-...`).

## The locked bucket

The bucket uses [S3 Object Lock](https://docs.aws.amazon.com/AmazonS3/latest/userguide/object-lock.html):
* Each backup is **locked for 60 days**. Nobody can delete or overwrite it in that time.
  * **Prod** uses `COMPLIANCE` mode. Nobody can delete a backup early, not even the AWS account root user.
  * **Dev** uses `GOVERNANCE` mode. Users with the `s3:BypassGovernanceRetention` permission can delete backups early.
* A lifecycle rule **deletes each backup after 65 days**.

The mode is set by `backups_object_lock_mode` in `terraform/dev.tfvars` and `terraform/prod.tfvars`.
The number of days is set in `terraform/s3_bucket__backups.tf`.

> **Warning:** Object Lock can't be turned off once a bucket has it.
> In `COMPLIANCE` mode, a backup's lock can't be shortened, so we have to pay to store it until the lock expires.

Files are stored as `<env>/<database|file-storage>/<timestamp>.<dump|zip>`, for example:
* `prod/database/2026-12-22T010000Z.dump`
* `prod/file-storage/2026-12-22T010000Z.zip`

## How it works

* [EventBridge Scheduler](https://docs.aws.amazon.com/scheduler/latest/UserGuide/what-is-scheduler.html) starts an ECS Fargate task at **01:00 UTC** every night.
* The task runs the container in [`/backups`](../backups) ([`backup.sh`](../backups/backup.sh)). It:
  1. dumps the database to disk, checks the dump can be read, and uploads it
  2. downloads the File Storage bucket, zips it, checks the zip, and uploads it
  3. sends a `BackupSucceeded` metric to CloudWatch
* The task can add files to the backups bucket, but it has no permission to delete anything.
* The GitHub Actions Terraform workflow builds the container image and pushes it to ECR (`gpg-<env>-backups`) after each `terraform apply`.

The Terraform is in `terraform/s3_bucket__backups.tf` and `terraform/backups__scheduled_task.tf`.

## Alerts

If no backup has succeeded for 26 hours, the CloudWatch alarm `gpg--<Env>--Backups--No-Successful-Backup-In-26-Hours` goes off.
It notifies the SNS topic `gpg--<Env>--Backups--Alerts`.

To get emails, open the SNS topic in the AWS console and add an email subscription. You'll need to confirm the email you get.

The logs are in the CloudWatch log group `/ecs/gpg--<Env>--Backups`.

## Taking a backup now

Get the command from Terraform's output `backups_run_task_command`, or build it from the AWS console:
```
aws ecs run-task --region eu-west-2 --cluster gpg--<Env>--Backups --task-definition gpg--<Env>--Backups --launch-type FARGATE --network-configuration "awsvpcConfiguration={subnets=[<public subnet id>],securityGroups=[<Backups security group id>],assignPublicIp=ENABLED}"
```

## Restoring

### Database

1. Download the dump:
   ```
   aws s3 cp s3://<backups bucket>/<env>/database/<timestamp>.dump .
   ```
2. Restore it into an **empty** database (a new database, or a new Aurora cluster), using `pg_restore` version 16 or later:
   ```
   pg_restore --host=<host> --username=<user> --dbname=<empty database> --no-owner --no-privileges --jobs=4 <timestamp>.dump
   ```
   * To see what's in the dump: `pg_restore --list <timestamp>.dump`
   * To restore just one table: add `--table=<table name>`

### File Storage bucket

1. Download and unzip the zip:
   ```
   aws s3 cp s3://<backups bucket>/<env>/file-storage/<timestamp>.zip .
   unzip <timestamp>.zip -d files
   ```
2. Upload the files back to the bucket (add `--dryrun` first to check what will happen):
   ```
   aws s3 sync files s3://<file storage bucket>
   ```

### Test the restore

Every few months, restore a recent backup into a scratch database and check it works.
A backup we've never restored isn't a backup we can rely on.
