// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Duende.IdentityModel;
using Duende.IdentityModel.Client;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Override with the IDENTITYSERVER_URL and API_URL environment variables, for example when running in a container.
var authority = Environment.GetEnvironmentVariable("IDENTITYSERVER_URL") ?? "https://localhost:5001";
var apiUrl = Environment.GetEnvironmentVariable("API_URL") ?? "https://localhost:5003";

Console.Title = "Post-quantum token signing client";

// When not run with Aspire, wait for IdentityServer to be started first.
if (!string.Equals(Environment.GetEnvironmentVariable("IS_IN_ASPIRE"), true.ToString(), StringComparison.Ordinal))
{
    Console.WriteLine("Start IdentityServer, then press Enter.");
    Console.ReadLine();
}

using var http = new HttpClient();

var disco = await http.GetDiscoveryDocumentAsync(authority);
if (disco.IsError)
{
    throw new InvalidOperationException(disco.Error);
}

Console.WriteLine($"Signing algorithms in discovery: {string.Join(", ", disco.TryGetStringArray("id_token_signing_alg_values_supported"))}");

// The JWKS contains an "RSA" key and an "AKP" key (RFC 9964).
var jwks = new JsonWebKeySet(await http.GetStringAsync(disco.JwksUri));
foreach (var key in jwks.Keys)
{
    Console.WriteLine($"JWKS key: kty={key.Kty}, alg={key.Alg}, kid={key.Kid}");
}

// Sample-only ML-DSA-65 private seed for private_key_jwt authentication.
// Never reuse a sample key in production.
using var clientMldsa = MLDsa.ImportMLDsaPrivateSeed(
    MLDsaAlgorithm.MLDsa65,
    Convert.FromBase64String("AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA="));
var clientSigningCredentials = new SigningCredentials(
    new MlDsaSecurityKey(clientMldsa) { KeyId = "pqc-sample-client-key" },
    SecurityAlgorithms.MlDsa65);
var jwtHandler = new JsonWebTokenHandler();

// "pqc.api" belongs to an API that opted in to ML-DSA; "classic.api" to one that receives RS256 tokens.
foreach (var scope in new[] { "pqc.api", "classic.api" })
{
    var clientAssertion = CreateClientAssertion(jwtHandler, clientSigningCredentials, "pqc.client", disco.Issuer!);
    var response = await http.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
    {
        Address = disco.TokenEndpoint,
        ClientAssertion =
        {
            Type = OidcConstants.ClientAssertionTypes.JwtBearer,
            Value = clientAssertion
        },
        Scope = scope
    });
    if (response.IsError)
    {
        throw new InvalidOperationException($"{response.Error}: {response.ErrorDescription}");
    }

    var token = response.AccessToken!;
    var header = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(token.Split('.')[0]));
    var jwt = new JsonWebToken(token);

    Console.WriteLine();
    Console.WriteLine($"Access token for '{scope}'");
    Console.WriteLine($"  header: {header}");
    Console.WriteLine($"  length: {token.Length} characters");

    var alg = jwt.Alg;
    if (alg.StartsWith("ML-DSA", StringComparison.Ordinal) && !MLDsa.IsSupported)
    {
        Console.WriteLine("  signature: not verified, because this platform doesn't support ML-DSA");
        continue;
    }

    // Validate the signature the way an API would, using the keys published in the JWKS.
    var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
    {
        ValidIssuer = disco.Issuer,
        ValidAudience = scope == "pqc.api" ? "pqc-api" : "classic-api",
        ValidAlgorithms = scope == "pqc.api"
            ? [SecurityAlgorithms.MlDsa65]
            : [SecurityAlgorithms.RsaSha256],
        IssuerSigningKeys = jwks.GetSigningKeys()
    });

    Console.WriteLine(result.IsValid
        ? $"  signature: valid ({alg})"
        : $"  signature: INVALID ({result.Exception?.Message})");

    var identityUrl = $"{apiUrl.TrimEnd('/')}/identity";
    using var apiRequest = new HttpRequestMessage(HttpMethod.Get, identityUrl);
    apiRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    using var apiResponse = await http.SendAsync(apiRequest);
    Console.WriteLine($"  API GET {identityUrl}: {(int)apiResponse.StatusCode} {apiResponse.StatusCode}");
    var body = await apiResponse.Content.ReadAsStringAsync();
    if (!string.IsNullOrWhiteSpace(body))
    {
        Console.WriteLine($"  body: {body}");
    }
}

static string CreateClientAssertion(
    JsonWebTokenHandler handler,
    SigningCredentials credentials,
    string clientId,
    string issuer)
{
    var now = DateTime.UtcNow;
    return handler.CreateToken(new SecurityTokenDescriptor
    {
        Issuer = clientId,
        Audience = issuer,
        Subject = new ClaimsIdentity(
        [
            new Claim(JwtClaimTypes.Subject, clientId),
            new Claim(JwtClaimTypes.JwtId, Guid.NewGuid().ToString())
        ]),
        TokenType = "client-authentication+jwt",
        NotBefore = now,
        IssuedAt = now,
        Expires = now.AddMinutes(1),
        SigningCredentials = credentials
    });
}
