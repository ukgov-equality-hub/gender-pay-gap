#!/usr/bin/env bash
#
# Takes a backup of the database and of the File Storage S3 bucket, and uploads both to the (locked) backups S3 bucket
#
# Runs nightly in ECS Fargate (see terraform/backups__scheduled_task.tf)
# On success, it sends a "BackupSucceeded" metric to CloudWatch. An alarm goes off if that metric is missing for 26 hours.
#
# Environment variables (set in the ECS task definition):
#   ENVIRONMENT_NAME       e.g. Dev / Prod
#   DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD
#   FILE_STORAGE_BUCKET    the bucket to back up
#   BACKUPS_BUCKET         the bucket to store the backups in
#   METRIC_NAMESPACE       the CloudWatch namespace for the "BackupSucceeded" metric

set -euo pipefail

: "${ENVIRONMENT_NAME:?}" "${DB_HOST:?}" "${DB_PORT:?}" "${DB_NAME:?}" "${DB_USER:?}" "${DB_PASSWORD:?}"
: "${FILE_STORAGE_BUCKET:?}" "${BACKUPS_BUCKET:?}" "${METRIC_NAMESPACE:?}"

log() {
  echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) $*"
}

trap 'log "BACKUP FAILED (line ${LINENO})"' ERR

# Backups are stored as {env}/{database|file-storage}/{timestamp}.{dump|zip}  e.g. prod/database/2026-12-22T010000Z.dump
TIMESTAMP="$(date -u +%Y-%m-%dT%H%M%SZ)"
ENV_FOLDER="$(echo "${ENVIRONMENT_NAME}" | tr '[:upper:]' '[:lower:]')"
WORK_DIR="$(mktemp -d)"

upload() {
  # A checksum is required when uploading to a bucket with Object Lock
  # STANDARD_IA is cheaper than STANDARD, and its 30-day minimum is less than how long we keep backups
  local local_file="$1"
  local s3_key="$2"
  log "Uploading $(du -h "${local_file}" | cut -f1) to s3://${BACKUPS_BUCKET}/${s3_key}"
  aws s3 cp "${local_file}" "s3://${BACKUPS_BUCKET}/${s3_key}" \
    --storage-class STANDARD_IA \
    --checksum-algorithm SHA256 \
    --only-show-errors
}


# ---- Database ----
# Custom format (-Fc): a single compressed file, restored with pg_restore (which can also restore individual tables)
# We dump to local disk first (rather than streaming straight to S3), so a failed dump never gets uploaded
DB_FILE="${WORK_DIR}/${TIMESTAMP}.dump"

log "Dumping database ${DB_NAME} from ${DB_HOST}"
PGPASSWORD="${DB_PASSWORD}" pg_dump \
  --host="${DB_HOST}" \
  --port="${DB_PORT}" \
  --username="${DB_USER}" \
  --dbname="${DB_NAME}" \
  --format=custom \
  --compress=6 \
  --no-password \
  --file="${DB_FILE}"

log "Checking the dump can be read"
pg_restore --list "${DB_FILE}" > /dev/null

upload "${DB_FILE}" "${ENV_FOLDER}/database/${TIMESTAMP}.dump"
rm -f "${DB_FILE}"


# ---- File Storage S3 bucket ----
FILES_DIR="${WORK_DIR}/files"
FILES_ZIP="${WORK_DIR}/${TIMESTAMP}.zip"
mkdir -p "${FILES_DIR}"

log "Downloading files from s3://${FILE_STORAGE_BUCKET}"
aws s3 sync "s3://${FILE_STORAGE_BUCKET}" "${FILES_DIR}" --only-show-errors

if [ -z "$(ls -A "${FILES_DIR}")" ]; then
  # zip refuses to create an empty archive
  echo "The File Storage bucket was empty at ${TIMESTAMP}" > "${FILES_DIR}/_EMPTY_BUCKET.txt"
fi

FILE_COUNT="$(find "${FILES_DIR}" -type f | wc -l)"
log "Zipping ${FILE_COUNT} files"
(cd "${FILES_DIR}" && zip -rq "${FILES_ZIP}" .)
unzip -tq "${FILES_ZIP}" > /dev/null

upload "${FILES_ZIP}" "${ENV_FOLDER}/file-storage/${TIMESTAMP}.zip"
rm -rf "${FILES_DIR}" "${FILES_ZIP}"


# ---- Report success ----
aws cloudwatch put-metric-data \
  --namespace "${METRIC_NAMESPACE}" \
  --metric-name BackupSucceeded \
  --value 1

log "Backup complete"
