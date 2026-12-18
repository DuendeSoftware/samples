# Post-quantum (ML-DSA) token signing sample

This sample shows how Duende IdentityServer (`8.1.1-preview.1`) signs tokens using a post-quantum algorithm with automatic key management. It includes:

- Two APIs with different signing requirements: tokens for `pqc-api` use the post-quantum ML-DSA-65 algorithm ([FIPS 204](https://csrc.nist.gov/pubs/fips/204/final), [RFC 9964](https://www.rfc-editor.org/info/rfc9964)), while tokens for `classic-api` use the classical RS256 algorithm.
- An ASP.NET Core API (`Api`) using `Microsoft.AspNetCore.Authentication.JwtBearer` that exposes `GET /identity` and validates both ML-DSA-65 and RS256 Bearer access tokens.
- A console client (`Client`) that authenticates with ML-DSA-65 `private_key_jwt`, obtains client credentials access tokens for each API, validates them against IdentityServer's JSON Web Key Set (JWKS), and calls `Api` with each token.
- An ASP.NET Core web application (`WebClient`) that authenticates with ML-DSA-65 `private_key_jwt` on PAR, token, and revocation requests, signs in interactively with `Microsoft.AspNetCore.Authentication.OpenIdConnect` using the authorization code + PKCE flow, receives ML-DSA-65 signed ID and access tokens, and uses `Duende.AccessTokenManagement.OpenIdConnect` (with a custom `IClientAssertionService`) to call `Api`, refresh tokens on `/refresh`, and revoke refresh tokens on `/signout`.

In [`IdentityServer/Program.cs`](IdentityServer/Program.cs), `options.KeyManagement.SigningAlgorithms` is configured with both `SecurityAlgorithms.RsaSha256` and `SecurityAlgorithms.MlDsa65`. IdentityServer's automatic key management generates, stores, protects, rotates, and publishes both keys (`RSA` and `AKP`) automatically. Because `RS256` is listed first, it remains the default signing algorithm, while `pqc-api` and `pqc.web` opt into `ML-DSA-65` via `AllowedAccessTokenSigningAlgorithms` and `AllowedIdentityTokenSigningAlgorithms`. Client authentication uses `.AddJwtBearerClientAuthentication()` with `SecurityAlgorithms.MlDsa65` added to `options.SupportedClientAssertionSigningAlgorithms` and an `"AKP"` public JWK stored in each client's `ClientSecrets` (`SecretTypes.JsonWebKey`).

Please take a look [here](https://docs.duendesoftware.com/identityserver/samples) to learn about the structure of our samples and how to run them.

## Platform requirements

At startup, the sample checks whether ML-DSA is available. ML-DSA in .NET needs Linux with OpenSSL 3.5 or later, or Windows with ML-DSA support in CNG. If the check finds that ML-DSA is unavailable, the sample stops and directs you to the Dockerfile below, which runs it in a Linux container.

## How to Run

1. Run the Aspire project:

   ```bash
   dotnet run --project PostQuantum.AppHost
   ```

1. Notice the `client` application is not running. It has already run and completed.
1. View the console output of the `client` application. It shows `signature: valid (ML-DSA-65)` for `pqc.api` and `signature: valid (RS256)` for `classic.api`. Run it again if you would like.
1. Open the `webclient` URL (`https://localhost:5002`) in a browser to sign in with the ASP.NET Core OpenID Connect handler and inspect the ML-DSA-65 signed `id_token` and `access_token`.

### Running with Docker or Podman

From the `IdentityServer/v8` directory, build and run the sample with Docker:

```bash
docker build --file PostQuantum/Dockerfile --tag duende-post-quantum .
docker run --rm duende-post-quantum
```

Podman accepts the same arguments, so replace `docker` with `podman` in both commands. The image runs IdentityServer and the console client together and stops after the client completes. It is a self-contained test harness rather than a deployment image.

To also run `WebClient` and try the interactive OpenID Connect login flow in a browser, map ports `5001` and `5002` and pass `--web`:

```bash
docker run --rm -p 5001:5001 -p 5002:5002 duende-post-quantum --web
```

Then open `http://localhost:5002` in your browser and sign in.

## Caveats

- This sample uses `Duende.IdentityServer` `8.1.1-preview.1` for post-quantum support, and the .NET `MLDsa` API is marked `[Experimental]` (`SYSLIB5006`) and may change.
- ASP.NET Core's `Microsoft.AspNetCore.Authentication.OpenIdConnect` and `Microsoft.AspNetCore.Authentication.JwtBearer` handlers can validate ML-DSA signed tokens, provided the app explicitly references `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.23 or later (this sample uses `8.25.0`). Version `10.0.15` of those handlers transitively brings in `8.19.2`, which ignores `"AKP"` keys in the JWKS and fails with `IDX10503`.
- Hybrid flows that require `at_hash` or `c_hash` remain unsupported until OpenID Connect defines hash algorithms for ML-DSA (`OpenIdConnectProtocolValidator.HashAlgorithmMap` in `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.25.0 does not map `ML-DSA-*` algorithms). The authorization code flow (`response_type=code`) works because `at_hash` is optional in OIDC Core §3.1.3.6 and `Duende.IdentityServer` `8.1.1-preview.1` omits it for ML-DSA ID tokens.
- ML-DSA-65 tokens are around 5 KB each (about seven times the size of RS256 tokens). With `SaveTokens = true`, ASP.NET Core chunks the authentication cookie across multiple ~4 KB cookies, which affects HTTP header size limits. `Duende.IdentityServer` `8.1.1-preview.1` raises `InputLengthRestrictions.IdTokenHint` to 8,000 characters by default so RP-initiated sign-out with an ML-DSA-65 `id_token_hint` works out of the box.
- `private_key_jwt` with ML-DSA-65 works natively in `Duende.IdentityServer` `8.1.1-preview.1` with an `"AKP"` public JWK in `SecretTypes.JsonWebKey`, with three details to keep in mind:
  - Add `SecurityAlgorithms.MlDsa65` to `options.SupportedClientAssertionSigningAlgorithms` (the default list only includes RSA and ECDSA algorithms).
  - On the client side, construct an `MlDsaSecurityKey` from `MLDsa` rather than passing an `"AKP"` `JsonWebKey` directly to `SigningCredentials`, because `Microsoft.IdentityModel.Tokens` 8.25.0 throws `IDX10621` when signing directly with an `"AKP"` `JsonWebKey`.
  - ASP.NET Core 10's `OpenIdConnectHandler` uses Pushed Authorization Requests (PAR) automatically when discovery advertises a PAR endpoint, so attach the `client_assertion` in both `OnPushAuthorization` and `OnAuthorizationCodeReceived`.
- Every client downloads the same JWKS, including the `AKP` key. Some JWT libraries fail on key types they don't recognize instead of ignoring them, so test existing clients before publishing one.
