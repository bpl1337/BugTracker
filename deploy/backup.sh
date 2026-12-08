#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
mkdir -p /opt/backups
stamp="$(date +%F-%H%M%S)"
file="/opt/backups/bugtracker-$stamp.dump"
files="/opt/backups/bugtracker-files-$stamp.tar.gz"
docker compose exec -T postgres pg_dump -U bugtracker -d bugtracker -Fc > "$file"
docker compose exec -T app tar -C /app/files -czf - . > "$files"
ls -lh "$file" "$files"
