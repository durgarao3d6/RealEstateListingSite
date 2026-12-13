#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
bash scripts/configure.sh
bash scripts/database.sh
dotnet build backend/Logili.sln -c Release
for app in web admin; do
  npm --prefix apps/$app ci
  NEXT_TELEMETRY_DISABLED=1 npm --prefix apps/$app run build
done
bash scripts/api.sh & core=$!
bash scripts/tracking.sh & tracking=$!
(cd apps/web && exec node node_modules/next/dist/bin/next start -H 127.0.0.1 -p 3000) & web=$!
(cd apps/admin && exec node node_modules/vite/bin/vite.js preview) & staff=$!
trap 'kill "$core" "$tracking" "$web" "$staff" 2>/dev/null || true' EXIT
echo 'Buyer http://127.0.0.1:3000  |  Staff http://127.0.0.1:5173/staff/  |  Password in .env'
wait -n
