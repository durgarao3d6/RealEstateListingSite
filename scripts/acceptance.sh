#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
bash scripts/api.sh & core=$!
python3 scripts/test-catalog.py
# Core must succeed without a running tracking service.
python3 scripts/test-enquiry.py
bash scripts/tracking.sh & tracking=$!
python3 scripts/test-tracking.py
(cd apps/web && exec node node_modules/next/dist/bin/next start -H 127.0.0.1 -p 3000) & web=$!
(cd apps/admin && exec node node_modules/vite/bin/vite.js preview) & staff=$!
trap 'kill "$core" "$tracking" "$web" "$staff" 2>/dev/null || true' EXIT
for url in http://127.0.0.1:3000 http://127.0.0.1:5173/staff/; do
  curl -fsS --retry 15 --retry-connrefused --retry-delay 1 "$url" >/dev/null
done
python3 scripts/demo.py
docker compose restart db
bash scripts/database.sh
docker compose exec -T db bash -se <<'SH'
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d LogiliCore -Q "IF NOT EXISTS(SELECT 1 FROM crm.Enquiries WHERE Stage='Reviewing' AND Note='Discuss preferred neighbourhood') THROW 50005,'Missing saved note after restart',1"
SH
