#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
source .env
export StaffPassword="$STAFF_PASSWORD" BridgeKey="$BRIDGE_KEY"
export ConnectionStrings__Core="Server=127.0.0.1,14339;Database=LogiliCore;User Id=lg_core;Password=$CORE_PASS;TrustServerCertificate=True;"
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5100
exec dotnet backend/src/Logili.Api/bin/Release/net10.0/Logili.Api.dll
