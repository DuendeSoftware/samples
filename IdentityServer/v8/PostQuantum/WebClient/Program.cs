// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var authority = Environment.GetEnvironmentVariable("IDENTITYSERVER_URL") ?? "https://localhost:5001";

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
        options.ClientSecret = "secret";
        options.ResponseType = "code";

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("pqc.api");

        options.MapInboundClaims = false;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.SaveTokens = true;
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
