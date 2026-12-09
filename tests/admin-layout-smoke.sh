#!/usr/bin/env bash
set -euo pipefail
root="$PWD/src/VKMasale.Web"
app="$root/bin/Release/net10.0/VKMasale.Web.dll"
pid=''
trap 'if [ -n "$pid" ]; then kill "$pid" 2>/dev/null || true; fi; cat /tmp/vk-layout.log' EXIT
start() {
  ASPNETCORE_ENVIRONMENT="$1" DOTNET_ENVIRONMENT="$1" dotnet "$app" --contentRoot "$root" --urls http://127.0.0.1:5081 > /tmp/vk-layout.log 2>&1 &
  pid=$!
  for attempt in $(seq 1 30); do
    if curl --fail --silent http://127.0.0.1:5081/health >/dev/null; then return; fi
    sleep 1
  done
  return 1
}
stop() { kill "$pid"; wait "$pid" || true; pid=''; }
start Development
curl --fail --silent http://127.0.0.1:5081/admin/preview > /tmp/vk-layout.html
grep -q 'Development preview' /tmp/vk-layout.html
grep -q 'aria-label="Admin navigation"' /tmp/vk-layout.html
grep -q 'id="main-content"' /tmp/vk-layout.html
curl --fail --silent http://127.0.0.1:5081/css/admin.css | grep -q 'admin-shell'
test "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5081/admin/settings)" = 404
stop
start Production
test "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5081/admin/preview)" = 404
test "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5081/admin/settings)" = 404
stop
echo 'F002 admin layout smoke checks passed.'
