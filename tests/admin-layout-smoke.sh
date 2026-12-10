#!/usr/bin/env bash
set -euo pipefail
root="$PWD/src/VKMasale.Web"
app="$root/bin/Release/net10.0/VKMasale.Web.dll"
pid=''
trap 'if [ -n "$pid" ]; then kill "$pid" 2>/dev/null || true; fi; cat /tmp/vk-layout.log' EXIT
for environment in Development Production; do
  ASPNETCORE_ENVIRONMENT="$environment" DOTNET_ENVIRONMENT="$environment" dotnet "$app" --contentRoot "$root" --urls http://127.0.0.1:5081 > /tmp/vk-layout.log 2>&1 &
  pid=$!
  ready=0
  for attempt in $(seq 1 30); do
    if curl --fail --silent http://127.0.0.1:5081/health >/dev/null; then ready=1; break; fi
    sleep 1
  done
  test "$ready" = 1
  curl --fail --silent http://127.0.0.1:5081/admin/login | grep 'Admin login' >/dev/null
  curl --fail --silent http://127.0.0.1:5081/css/admin.css | grep 'admin-shell' >/dev/null
  for route in preview settings; do
    test "$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:5081/admin/$route")" = 302
  done
  kill "$pid"; wait "$pid" || true; pid=''
done
echo 'Admin layout and anonymous route access checks passed.'
