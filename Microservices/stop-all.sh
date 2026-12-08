#!/usr/bin/env bash
# Stops the services started by ./run-all.sh.
cd "$(dirname "$0")"
for port in 5300 5301 5302 5303; do
  pid=$(lsof -ti tcp:$port -sTCP:LISTEN 2>/dev/null || true)
  [ -n "$pid" ] && kill $pid && echo "stopped :$port (pid $pid)"
done
[ -f .pids ] && xargs kill 2>/dev/null < .pids
rm -f .pids
