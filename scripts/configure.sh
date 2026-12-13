#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
if [ -e .env ]; then echo "Keeping existing .env"; exit 0; fi
umask 077
for key in DB_ADMIN CORE_PASS TRACK_PASS STAFF_PASSWORD BRIDGE_KEY; do
  printf '%s=L!9z%s\n' "$key" "$(openssl rand -hex 22)"
done >.env
echo 'Local demo credentials generated. Read STAFF_PASSWORD from .env.'
