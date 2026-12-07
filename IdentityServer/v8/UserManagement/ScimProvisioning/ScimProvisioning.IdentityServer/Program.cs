// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.UserManagement;
using Duende.IdentityServer.DataExtensions;
using Duende.Storage.Schema;
using Duende.Storage.Sqlite;
using Duende.UserManagement;
using Duende.UserManagement.Authentication;
using Duende.UserManagement.Profiles;
using Duende.UserManagement.Scim;
using Microsoft.AspNetCore.DataProtection;
using ScimProvisioning.IdentityServer;
using Secret = Duende.IdentityServer.Models.Secret;

var builder = WebApplication.CreateBuilder(args);
var issuer = builder.Configuration["Sample:IssuerUri"];
if (!Uri.TryCreate(issuer, UriKind.Absolute, out var issuerUri) || issuerUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException("Sample:IssuerUri must be an absolute HTTPS URL.");
}

builder.AddServiceDefaults();
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<OtpCookie>();
builder.Services.AddDataProtection().SetApplicationName("ScimProvisioning");

builder.Services.AddIdentityServer(options =>
    {
        options.IssuerUri = issuerUri.AbsoluteUri.TrimEnd('/');
        options.UserInteraction.LoginUrl = "/Account/Login";
        options.UserInteraction.LogoutUrl = "/Account/Logout";
        options.KeyManagement.Enabled = false;
    })
    .AddDeveloperSigningCredential(persistKey: false)
    .AddStorage(storage => storage.AddSqliteInMemory())
    .AddInMemoryDataExtensionSchemas([
        new SchemaConfiguration
        {
            SchemaId = SchemaId.UserProfile,
            DisplayName = "SCIM User Profile",
            Groups = [.. DefaultScimUserSchema.Groups],
            AttributeDefinitions = [.. DefaultScimUserSchema.AttributeDefinitions]
        }
    ])
    .AddUserManagement(users =>
    {
        users.EnableScim(options => options.ChangePassword = false);
        users.Authentication(authentication =>
            authentication.UseSmtpOtpDispatcher(options => builder.Configuration.GetSection("Smtp").Bind(options)));
    })
    .AddInMemoryApiResources([ScimResources.ApiResource])
    .AddInMemoryApiScopes([ScimResources.FullAccessScope, ScimResources.ReadOnlyScope])
    .AddInMemoryClients([
        new Client
        {
            ClientId = "scim-provisioner",
            ClientSecrets = { new Secret("sample-secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "scim" }
        },
        new Client
        {
            ClientId = "scim-reader",
            ClientSecrets = { new Secret("sample-reader-secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "scim.read" }
        }
    ]);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IStorageInstanceSchema>()
        .MigrateAsync(app.Lifetime.ApplicationStopping);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseIdentityServer();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();
app.MapUserManagement();
app.MapScim();
app.MapDefaultEndpoints();

app.Run();
