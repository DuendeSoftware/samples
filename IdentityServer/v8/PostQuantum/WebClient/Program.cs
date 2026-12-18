// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var authority = Environment.GetEnvironmentVariable("IDENTITYSERVER_URL") ?? "https://localhost:5001";

// Sample-only ML-DSA-65 private seed for private_key_jwt authentication.
// Never reuse a sample key in production.
using var clientMldsa = MLDsa.ImportMLDsaPrivateSeed(
    MLDsaAlgorithm.MLDsa65,
    Convert.FromBase64String("AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA="));
var clientSigningCredentials = new SigningCredentials(
    new MlDsaSecurityKey(clientMldsa) { KeyId = "pqc-sample-client-key" },
    SecurityAlgorithms.MlDsa65);
var jwtHandler = new JsonWebTokenHandler();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = authority;
        options.RequireHttpsMetadata = authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        options.ClientId = "pqc.web";
        options.ResponseType = "code";

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("pqc.api");

        options.MapInboundClaims = false;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.SaveTokens = true;

        options.Events.OnPushAuthorization = context =>
        {
            var issuer = context.Options.Configuration?.Issuer ?? authority;
            context.ProtocolMessage.SetParameter(
                "client_assertion_type",
                "urn:ietf:params:oauth:client-assertion-type:jwt-bearer");
            context.ProtocolMessage.SetParameter(
                "client_assertion",
                CreateClientAssertion(jwtHandler, clientSigningCredentials, options.ClientId, issuer));
            return Task.CompletedTask;
        };

        options.Events.OnAuthorizationCodeReceived = context =>
        {
            var issuer = context.Options.Configuration?.Issuer ?? authority;
            context.TokenEndpointRequest!.ClientAssertionType =
                "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";
            context.TokenEndpointRequest.ClientAssertion =
                CreateClientAssertion(jwtHandler, clientSigningCredentials, options.ClientId, issuer);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

app.MapGet("/", async (HttpContext context) =>
{
    var idToken = await context.GetTokenAsync("id_token");
    var accessToken = await context.GetTokenAsync("access_token");

    var sb = new StringBuilder();
    sb.AppendLine("Signed in via ASP.NET Core OpenIdConnect handler");
    sb.AppendLine();
    sb.AppendLine("Claims:");
    foreach (var claim in context.User.Claims)
    {
        sb.AppendLine($"  {claim.Type}: {claim.Value}");
    }

    AppendTokenSummary(sb, "id_token", idToken);
    AppendTokenSummary(sb, "access_token", accessToken);

    return Results.Text(sb.ToString(), "text/plain");
}).RequireAuthorization();

app.MapGet("/signout", () => Results.SignOut(
    authenticationSchemes:
    [
        CookieAuthenticationDefaults.AuthenticationScheme,
        OpenIdConnectDefaults.AuthenticationScheme
    ]));

app.Run();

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
            new Claim("sub", clientId),
            new Claim("jti", Guid.NewGuid().ToString())
        ]),
        TokenType = "client-authentication+jwt",
        NotBefore = now,
        IssuedAt = now,
        Expires = now.AddMinutes(1),
        SigningCredentials = credentials
    });
}

static void AppendTokenSummary(StringBuilder sb, string name, string? token)
{
    sb.AppendLine();
    sb.AppendLine($"{name}:");
    if (string.IsNullOrEmpty(token))
    {
        sb.AppendLine("  (missing)");
        return;
    }

    var header = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(token.Split('.')[0]));
    sb.AppendLine($"  header: {header}");
    sb.AppendLine($"  length: {token.Length} characters");
}
