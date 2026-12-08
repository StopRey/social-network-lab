#!/usr/bin/env bash
# Builds and starts all microservices locally (no Docker):
#   UsersService :5301, GroupsService :5302, MembershipsService :5303, ApiGateway :5300.
# Logs go to logs/<service>.log; stop everything with ./stop-all.sh.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p logs

dotnet build SocialNetwork.Microservices.slnx -nologo -v q

: > .pids
for service in UsersService GroupsService MembershipsService ApiGateway; do
  (cd "$service" && exec dotnet run --no-build --launch-profile http > "../logs/$service.log" 2>&1) &
  echo $! >> .pids
  echo "started $service (pid $!)"
done

echo -n "waiting for the gateway"
for _ in $(seq 1 60); do
  if curl -sf http://localhost:5300/api/aggregates/health > /dev/null; then
    echo
    curl -s http://localhost:5300/api/aggregates/health
    echo
    echo "Swagger UI: http://localhost:5300/swagger"
    exit 0
  fi
  echo -n "."
  sleep 1
done
echo
echo "The gateway did not start: see logs/"
exit 1
