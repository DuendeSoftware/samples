# Post-quantum (ML-DSA) token signing sample

> **Unsupported proof of concept.** This sample shows how ML-DSA token signing can be added to Duende IdentityServer through its extension points. It is not a feature of IdentityServer, Duende doesn't support it, and it isn't intended for production use.

This sample signs access tokens for `pqc.api` with ML-DSA-65 ([FIPS 204](https://csrc.nist.gov/pubs/fips/204/final), [RFC 9964](https://www.rfc-editor.org/info/rfc9964)), while the same IdentityServer keeps signing tokens for `classic.api` with RS256. The client validates both signatures using the public keys in IdentityServer's JWKS. The signing code is in [`IdentityServer/PostQuantum`](IdentityServer/PostQuantum).

Please take a look [here](https://docs.duendesoftware.com/identityserver/samples) to learn about the structure of our samples and how to run them.

## Platform requirements

ML-DSA in .NET needs Linux with OpenSSL 3.5 or later, or Windows with ML-DSA support in CNG. macOS isn't supported in .NET 10 or .NET 11. On macOS, the sample still runs, but IdentityServer logs a warning and signs both tokens with RS256. To try ML-DSA on a Mac, use the Docker command below.

## How to Run

1. Run the Aspire project:

   ```bash
   dotnet run --project PostQuantum.AppHost
   ```

1. Notice the `client` application is not running. It has already run and completed.
1. View the console output of the `client` application. On a supported platform, it shows `signature: valid (ML-DSA-65)` for `pqc.api` and `signature: valid (RS256)` for `classic.api`. Run it again if you would like.

### Running on macOS with Docker

From the root of the samples repository, run IdentityServer and the client in a .NET 10 Alpine container, which ships OpenSSL 3.5. IdentityServer uses plain HTTP inside the container, so use this for local testing only.

```bash
docker run --rm -v "$PWD":/src:ro mcr.microsoft.com/dotnet/sdk:10.0-alpine sh -c '
  cp -r /src /work && cd /work/IdentityServer/v8/PostQuantum &&
  dotnet build IdentityServer && dotnet build Client &&
  (cd IdentityServer && ASPNETCORE_URLS=http://localhost:5001 dotnet run --no-build --no-launch-profile > /tmp/identityserver.log 2>&1 &) &&
  sleep 10 &&
  IS_IN_ASPIRE=True IDENTITYSERVER_URL=http://localhost:5001 dotnet run --no-build --project Client'
```

## Caveats

- The .NET `MLDsa` API is marked `[Experimental]` (`SYSLIB5006`) and may change.
- Key rotation relies on undocumented behavior of the key manager in IdentityServer 8.0.11. A startup compatibility check catches some incompatible changes, not all of them.
- Only client credentials access tokens are covered. ML-DSA signed ID tokens need more work, because IdentityServer's `at_hash` and `c_hash` calculation fails for `ML-DSA-65` and OpenID Connect hasn't defined those hashes for ML-DSA.
- The ML-DSA-65 access token is about seven times the size of the RS256 one, which affects HTTP header limits and IdentityServer's input length limits, such as `InputLengthRestrictions.IdTokenHint`.
- Every client downloads the same JWKS, including the `AKP` key. Some JWT libraries fail on key types they don't recognize instead of ignoring them, so test existing clients before publishing one.
