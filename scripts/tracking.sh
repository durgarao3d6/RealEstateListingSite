#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/.."
source .env
export ConnectionStrings__Tracking="Server=127.0.0.1,14339;Database=LogiliTracking;User Id=lg_track;Password=$TRACK_PASS;TrustServerCertificate=True;"
export BridgeKey="$BRIDGE_KEY" ASPNETCORE_URLS=http://127.0.0.1:5101
exec dotnet backend/src/Logili.Tracking.Api/bin/Release/net10.0/Logili.Tracking.Api.dll
