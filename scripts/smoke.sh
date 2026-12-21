#!/usr/bin/env bash
set -euo pipefail

expect() {
  local path=$1 expected=$2 actual
  actual=$(curl -sS --max-time 8 -o /dev/null -w '%{http_code}' "http://127.0.0.1:5080$path")
  echo "$path $actual (expected $expected)"
  [[ "$actual" == "$expected" ]]
}

curl --retry 20 --retry-delay 1 --retry-connrefused --max-time 8 -fsS http://127.0.0.1:5080/health/ready
expect /health/live 200
expect /health/ready 200
expect /swagger 404
expect /swagger/index.html 404
expect /openapi/v1.json 404
docker compose stop db
trap 'docker compose start db' EXIT
expect /health/ready 503
expect /health/live 200
