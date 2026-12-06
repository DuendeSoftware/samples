#!/bin/sh

set -eu

if [ -z "${PostQuantum__MLDsaPrivateSeeds__0:-}" ]; then
  PostQuantum__MLDsaPrivateSeeds__0="$(dotnet seed-generator/SeedGenerator.dll)"
  export PostQuantum__MLDsaPrivateSeeds__0
fi

dotnet identityserver/IdentityServer.dll &
server_pid=$!

cleanup() {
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
