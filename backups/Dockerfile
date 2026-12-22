# The container that takes the nightly backups (run by ECS Fargate - see terraform/backups__scheduled_task.tf)
#
# The pg_dump version must be at least the database's major version (see engine_version in terraform/database.tf)
# If you upgrade the database to a new major version, update this too
FROM postgres:16-alpine

RUN apk add --no-cache aws-cli bash zip coreutils

COPY backup.sh /usr/local/bin/backup.sh
# Strip any Windows line endings (in case the file was checked out on Windows) and make the script executable
RUN sed -i 's/\r$//' /usr/local/bin/backup.sh && chmod +x /usr/local/bin/backup.sh

# Run as the (non-root) postgres user that comes with the base image
USER postgres
WORKDIR /tmp

ENTRYPOINT ["/usr/local/bin/backup.sh"]
