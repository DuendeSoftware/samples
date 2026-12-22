// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Duende.IdentityServer;
using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.Tokens;
using PostQuantum.IdentityServer;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// ML-DSA needs OpenSSL 3.5+ on Linux, or Windows with ML-DSA support in CNG.
// It isn't available on macOS in .NET 10 or .NET 11.
if (!MLDsa.IsSupported)
{
    throw new PlatformNotSupportedException(
        "ML-DSA is unavailable on this platform. Run the sample on Linux with OpenSSL 3.5 or later, " +
        "such as with the included Dockerfile, or on Windows with ML-DSA support in CNG.");
}

const string postQuantumAlgorithm = SecurityAlgorithms.MlDsa65;
builder.Services.AddIdentityServer(options =>
    {
        // RS256 is first so it remains the default for clients and APIs that do not specify
        // allowed signing algorithms; ML-DSA-65 is managed alongside it for opt-in clients and APIs.
        options.KeyManagement.SigningAlgorithms =
        [
            new SigningAlgorithmOptions(SecurityAlgorithms.RsaSha256),
            new SigningAlgorithmOptions(postQuantumAlgorithm)
        ];

        // Allow ML-DSA-65 for private_key_jwt client assertions alongside the default algorithms.
        options.SupportedClientAssertionSigningAlgorithms.Add(postQuantumAlgorithm);
    })
    .AddJwtBearerClientAuthentication()
    .AddInMemoryIdentityResources(Config.IdentityResources)
    .AddInMemoryApiScopes(Config.ApiScopes)
    .AddInMemoryApiResources(Config.GetApiResources(postQuantumAlgorithm))
    .AddInMemoryClients(Config.GetClients(postQuantumAlgorithm));

var app = builder.Build();

app.UseIdentityServer();
app.MapDefaultEndpoints();

// Minimal login and logout endpoints so the interactive ASP.NET Core WebClient can complete
// an authorization code flow without adding a full Quickstart UI.
app.MapGet("/Account/Login", (string? returnUrl) =>
{
    var encodedReturnUrl = WebUtility.HtmlEncode(returnUrl ?? "/");
    var html = $$"""
        <!DOCTYPE html>
        <html>
        <head><title>Login</title></head>
        <body>
            <h1>Sign in</h1>
            <form method="post" action="/Account/Login">
                <input type="hidden" name="returnUrl" value="{{encodedReturnUrl}}" />
                <button type="submit">Sign in as Alice</button>
            </form>
        </body>
        </html>
        """;
    return Results.Content(html, "text/html");
});

app.MapPost("/Account/Login", async (HttpContext httpContext, IIdentityServerInteractionService interaction) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var returnUrl = form["returnUrl"].ToString();

    var user = new IdentityServerUser("alice")
    {
        DisplayName = "Alice Smith",
        AdditionalClaims = [new Claim("name", "Alice Smith")]
    };
    await httpContext.SignInAsync(user);

    if (interaction.IsValidReturnUrl(returnUrl))
    {
        return Results.Redirect(returnUrl);
    }

    return Results.Redirect("/");
});

app.MapGet("/Account/Logout", async (
    string? logoutId,
    HttpContext httpContext,
    IIdentityServerInteractionService interaction) =>
{
    var logout = await interaction.GetLogoutContextAsync(logoutId, httpContext.RequestAborted);
    await httpContext.SignOutAsync();

    if (!string.IsNullOrEmpty(logout?.PostLogoutRedirectUri))
    {
        return Results.Redirect(logout.PostLogoutRedirectUri);
    }

    return Results.Redirect("/");
});

app.Run();
