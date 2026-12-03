#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
mkdir -p /opt/backups
file="/opt/backups/bugtracker-$(date +%F-%H%M%S).dump"
docker compose exec -T postgres pg_dump -U bugtracker -d bugtracker -Fc > "$file"
ls -lh "$file"
