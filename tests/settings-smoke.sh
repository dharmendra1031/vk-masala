#!/usr/bin/env bash
set -euo pipefail
root="$PWD/src/VKMasale.Web"
app="$root/bin/Release/net10.0/VKMasale.Web.dll"
ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development dotnet "$app" --contentRoot "$root" --urls http://127.0.0.1:5082 >/tmp/vk-settings.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat /tmp/vk-settings.log' EXIT
for attempt in $(seq 1 30); do
  if curl --fail --silent http://127.0.0.1:5082/health >/dev/null; then break; fi
  sleep 1
done
python3 tests/settings-smoke.py
