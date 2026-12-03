// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer;
using Duende.IdentityServer.UserManagement;
using Duende.IdentityServer.Validation;
using Duende.Spaces;
using Duende.IdentityServer.DataExtensions;
using Duende.Storage.Schema;
using Duende.Storage.Sqlite;
using Duende.UserManagement;
using Duende.UserManagement.Profiles;
using SpacesAccountLockout;
using SpacesAccountLockout.Seed;
using SpacesAccountLockout.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Debug);

builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);

// Lockout is application policy over custom profile attributes, not built-in authenticator state.
builder.Services.AddScoped<AccountLockoutService>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Admin, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim(Policies.IsAdminClaimType, "True", "true");
    });

builder.Services.AddHttpClient("TokenRequest")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });

builder.Services
    .AddIdentityServer(options =>
    {
        options.UserInteraction.LoginUrl = "/Account/Login";
        options.UserInteraction.LogoutUrl = "/Account/Logout";
        options.Events.RaiseErrorEvents = true;
        options.Events.RaiseInformationEvents = true;
        options.Events.RaiseFailureEvents = true;
        options.Events.RaiseSuccessEvents = true;
    })
    .AddStorage(x => x.AddSqliteInMemory())
    .AddSpaces(spaces => spaces.FallbackToDefault = true)
    .AddConfigurationStorage()
    .AddOperationalStorage()
    .AddUserManagement(um =>
    {
        um.Authentication(x => {  });
    })
    .AddProfileService<SpaceClaimAugmentationProfileService>()
    // The built-in user profile schema already contains email, name, given_name and
    // family_name. Extend it with the unique username used for password login, plus
    // the account-lockout and admin attributes ported from UserManagement/AccountLockout.
    // Because storage is space-scoped, this schema extension applies to every space
    // (including Default) created via ISpaceAdmin.
    .AddInMemoryDataExtensionSchemas([BuiltInSchemas.UserProfile.Extend(
        DemoUserAttributes.UserName,
        AccountLockoutProfileAttributes.AccountLockedUntil,
        AccountLockoutProfileAttributes.AccountLockedIndefinitely,
        AccountLockoutProfileAttributes.IsAdmin)]);

builder.Services.AddTransient<ICustomTokenRequestValidator, AddSpaceNameToClaimsRequestValidator>();
builder.Services.AddTransient<UserManagementProfileService>();


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;

    await sp.GetRequiredService<IStorageInstanceSchema>().MigrateAsync(CancellationToken.None);

    await new SeedData(sp).Seed(CancellationToken.None);
}

app.UseHttpsRedirection();

// Space resolution must run before IdentityServer / auth so that the correct
// pool context is established before any IS middleware reads from storage.
app.UseSpaceResolution();
app.UseStaticFiles();
app.UseRouting();

app.UseIdentityServer();
app.UseAuthorization();

app.MapRazorPages();
app.MapUserManagement();

app.Run();

