#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
docker compose up -d db
docker compose exec -T db bash -se <<'SH'
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
sql() { /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b "$@"; }
for n in {1..60}; do
  if sql -l 2 -Q 'SELECT 1' >/dev/null 2>&1; then break; fi
  sleep 2
done
sql -i /deploy/bootstrap.sql
for schema in catalog crm tracking; do
  db=LogiliCore
  if [ "$schema" = tracking ]; then db=LogiliTracking; fi
  for migration in /deploy/"$schema"/*.sql; do sql -d "$db" -i "$migration"; done
done
sql -i /deploy/check.sql
SH
