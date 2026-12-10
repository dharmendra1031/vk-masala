#!/usr/bin/env bash
set -euo pipefail
root="$PWD/src/VKMasale.Web"
app="$root/bin/Release/net10.0/VKMasale.Web.dll"
pid=""
: >/tmp/vk-settings.log
trap 'if [ -n "$pid" ]; then kill "$pid" 2>/dev/null || true; fi; cat /tmp/vk-settings.log' EXIT
start_app() {
  ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development dotnet "$app" --contentRoot "$root" --urls http://127.0.0.1:5082 >>/tmp/vk-settings.log 2>&1 &
  pid=$!
  local ready=0
  for attempt in $(seq 1 30); do
    if curl --fail --silent http://127.0.0.1:5082/health >/dev/null; then ready=1; break; fi
    sleep 1
  done
  test "$ready" = 1
}
start_app
python3 tests/design-system-smoke.py
python3 tests/admin-shell-smoke.py
python3 tests/form-feedback-smoke.py
python3 tests/dashboard-smoke.py
python3 tests/settings-smoke.py
python3 tests/users-smoke.py
python3 tests/roles-smoke.py
python3 tests/permissions-smoke.py
python3 tests/audit-smoke.py
if [ -n "${VK_BROWSER_PYTHON:-}" ]; then
  "$VK_BROWSER_PYTHON" tests/admin-browser-smoke.py
fi
# Isolate authentication acceptance from the shared IP rate-limit budget of previous suites.
# The database is unchanged; production rate limits and lockout remain enabled.
kill "$pid"
wait "$pid" || true
pid=""
start_app
python3 tests/auth-smoke.py
