#!/bin/sh

set -eu

ASPNETCORE_URLS=http://+:5001 dotnet identityserver/IdentityServer.dll &
server_pid=$!
web_pid=""

cleanup() {
  if [ -n "$web_pid" ]; then
    kill "$web_pid" 2>/dev/null || true
    wait "$web_pid" 2>/dev/null || true
  fi
  kill "$server_pid" 2>/dev/null || true
  wait "$server_pid" 2>/dev/null || true
}
trap cleanup EXIT INT TERM

until wget -q -O /dev/null http://localhost:5001/.well-known/openid-configuration; do
  if ! kill -0 "$server_pid" 2>/dev/null; then
    wait "$server_pid"
    exit $?
  fi

  sleep 1
done

IS_IN_ASPIRE=True \
IDENTITYSERVER_URL=http://localhost:5001 \
dotnet client/Client.dll

if [ "${1:-}" = "--web" ]; then
  echo ""
  echo "Starting WebClient at http://localhost:5002 (IdentityServer at http://localhost:5001)..."
  ASPNETCORE_URLS=http://+:5002 \
  IDENTITYSERVER_URL=http://localhost:5001 \
  dotnet webclient/WebClient.dll &
  web_pid=$!
  wait "$web_pid"
fi
