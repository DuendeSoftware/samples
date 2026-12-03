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
    // Storage provider. The sample uses an in-memory SQLite database, so all data
    // (spaces, users, lockout state) is reset on every restart.
    //
    // To use a persistent database instead, replace the line below with one of the
    // alternatives and add the matching package to Directory.Packages.props and
    // SpacesAccountLockout.csproj. SeedData skips seeding when the database already
    // contains spaces, so existing data is kept across restarts.
    .AddStorage(x => x.AddSqliteInMemory())

    // SQLite file database (package: Duende.Storage.Sqlite, already referenced):
    // .AddStorage(x => x.AddSqlite(options =>
    //     options.ConnectionString = builder.Configuration.GetConnectionString("Storage")
    //         ?? "Data Source=SpacesAccountLockout.db"))

    // SQL Server (package: Duende.Storage.MsSql; add `using Duende.Storage.MsSql;`
    // and `using Microsoft.Data.SqlClient;`):
    // .AddStorage(x => x.AddMsSql(
    //     _ => () => new SqlConnection(builder.Configuration.GetConnectionString("Storage")!),
    //     options => options.SchemaName = "dbo"))

    // PostgreSQL (package: Duende.Storage.PostgreSql; add `using Duende.Storage.PostgreSql;`
    // and `using Npgsql;`):
    // .AddStorage(x => x.AddPostgreSql(
    //     _ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Storage")!),
    //     options => options.SchemaName = "public"))

    // Oracle (package: Duende.Storage.Oracle; add `using Duende.Storage.Oracle;`
    // and `using Oracle.ManagedDataAccess.Client;`). SchemaName is optional and defaults
    // to the connecting user's schema:
    // .AddStorage(x => x.AddOracle(
    //     _ => () => new OracleConnection(builder.Configuration.GetConnectionString("Storage")!),
    //     options => options.SchemaName = "IDENTITYSERVER"))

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

