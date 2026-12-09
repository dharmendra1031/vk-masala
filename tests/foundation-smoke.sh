#!/usr/bin/env bash
set -euo pipefail
app=src/VKMasale.Web/bin/Release/net10.0/VKMasale.Web.dll
dotnet "$app" --urls http://127.0.0.1:5080 > /tmp/vk-foundation.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat /tmp/vk-foundation.log' EXIT
ready=0
for attempt in $(seq 1 30); do
  if curl --fail --silent http://127.0.0.1:5080/health | grep -q '"status":"ok"'; then ready=1; break; fi
  sleep 1
done
test "$ready" = 1
test "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5080/admin/settings)" = 404
ready=0
for attempt in $(seq 1 20); do
  if dotnet "$app" --check-db; then ready=1; break; fi
  sleep 3
done
test "$ready" = 1
if ConnectionStrings__VKMasaleDb='' dotnet "$app" --check-db; then
  echo "Missing connection unexpectedly succeeded"; exit 1
fi
if ConnectionStrings__VKMasaleDb='Server=127.0.0.1,1433;Database=master;User ID=sa;Password=wrong;Encrypt=True;TrustServerCertificate=True;Connect Timeout=3;' dotnet "$app" --check-db; then
  echo "Invalid credential unexpectedly succeeded"; exit 1
fi
echo 'F001 smoke checks passed.'
