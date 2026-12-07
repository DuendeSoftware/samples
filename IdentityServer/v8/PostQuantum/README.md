# Post-quantum (ML-DSA) token signing sample

This sample shows how Duende IdentityServer can sign tokens using a post-quantum algorithm. It configures two APIs with different signing requirements. Tokens for one API must use the post-quantum ML-DSA-65 algorithm ([FIPS 204](https://csrc.nist.gov/pubs/fips/204/final), [RFC 9964](https://www.rfc-editor.org/info/rfc9964)), while tokens for the other must use the classical RS256 algorithm. The client requests and validates a token for each API using the public keys in IdentityServer's JSON Web Key Set (JWKS). The signing code is in [`IdentityServer/PostQuantum`](IdentityServer/PostQuantum).

The ML-DSA keys come from standard .NET configuration. The first configured key signs new tokens, and every configured key is published for validation. This supports manual rotation, but IdentityServer's automatic key management does not rotate or protect these keys. Automatic key management support for post-quantum algorithms is planned for a future IdentityServer release. Until then, you can use static keys to evaluate post-quantum algorithms, or experiment with a custom `IKeyManager` implementation if you need to explore automatic rotation and storage.

Please take a look [here](https://docs.duendesoftware.com/identityserver/samples) to learn about the structure of our samples and how to run them.

## Platform requirements

At startup, the sample checks whether ML-DSA is available. ML-DSA in .NET needs Linux with OpenSSL 3.5 or later, or Windows with ML-DSA support in CNG. If the check finds that ML-DSA is unavailable, the sample stops and directs you to the Dockerfile below, which runs it in a Linux container.

## How to Run

1. Generate a 32-byte private seed and store it as the first entry in the .NET user-secrets array:

   ```bash
   seed="$(dotnet run --file SeedGenerator.cs)"
   dotnet user-secrets set \
     "PostQuantum:MLDsaPrivateSeeds:0" \
     "$seed" \
     --project IdentityServer
   ```

   The key at index `0` signs new tokens. To rotate it, move the previous seed to index `1` and put a newly generated seed at index `0`. Keep previous seeds configured until every token they signed has expired.

   The equivalent JSON configuration is:

   ```json
   {
     "PostQuantum": {
       "MLDsaPrivateSeeds": [
         "<current Base64 seed>",
         "<previous Base64 seed>"
       ]
     }
   }
   ```

   You can provide this structure through any .NET configuration source, but do not commit real private seeds to the repository.

1. Run the Aspire project:

   ```bash
   dotnet run --project PostQuantum.AppHost
   ```

1. Notice the `client` application is not running. It has already run and completed.
1. View the console output of the `client` application. It shows `signature: valid (ML-DSA-65)` for `pqc.api` and `signature: valid (RS256)` for `classic.api`. Run it again if you would like.

### Running with Docker or Podman

From the `IdentityServer/v8` directory, build and run the sample with Docker:

```bash
docker build --file PostQuantum/Dockerfile --tag duende-post-quantum .
docker run --rm duende-post-quantum
```

Podman accepts the same arguments, so replace `docker` with `podman` in both commands. The image generates a temporary private seed when the container starts, runs IdentityServer and the client together, and stops after the client completes. It is a self-contained test harness rather than a deployment image.

## Caveats

- The .NET `MLDsa` API is marked `[Experimental]` (`SYSLIB5006`) and may change.
- The configured ML-DSA key becomes IdentityServer's default signing key, because IdentityServer prefers configured signing credentials over automatically managed keys. Clients and APIs that don't set `AllowedIdentityTokenSigningAlgorithms` or `AllowedAccessTokenSigningAlgorithms` receive ML-DSA signed tokens. That's why `classic-api` explicitly allows only RS256.
- The configured ML-DSA private seeds are static. Protect them as secrets, and use different seeds in each environment.
- IdentityServer's automatic key management does not manage the ML-DSA key, so the sample does not demonstrate key rotation, protection, or storage.
- Only client credentials access tokens are covered. ML-DSA signed ID tokens need more work, because IdentityServer's `at_hash` and `c_hash` calculation fails for `ML-DSA-65` and OpenID Connect hasn't defined those hashes for ML-DSA.
- The ML-DSA-65 access token is about seven times the size of the RS256 one, which affects HTTP header limits and IdentityServer's input length limits, such as `InputLengthRestrictions.IdTokenHint`.
- Every client downloads the same JWKS, including the `AKP` key. Some JWT libraries fail on key types they don't recognize instead of ignoring them, so test existing clients before publishing one.
