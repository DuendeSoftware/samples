# Spaces + Account Lockout Sample

This sample combines two other samples in this repository:

- **[Spaces](../Spaces)**: runs multiple isolated IdentityServer spaces (tenants) in one ASP.NET Core host.
- **[UserManagement/AccountLockout](../UserManagement/AccountLockout)**: locks whole accounts using custom user profile attributes. The lock is checked after authentication.

The result is a multi-tenant IdentityServer where **each space has its own administrator**. That admin can lock and unlock users in their own space only.

Profile data, including lockout state, is isolated per space. Locking `example-user` in `space1` does nothing to the separate `example-user` account in `space2`.

## What This Sample Shows

| Scenario | How It's Demonstrated |
|----------|----------------------|
| **Lockout isolation per space** | Each space seeds its own `admin` user and lockout attributes. A lock in one space never reaches another. |
| **Shared schema extension** | The profile schema (username, lockout attributes, admin flag) is registered once. It applies to every space, including Default. |
| **Lockout checked after authentication** | `Login.cshtml.cs` verifies the password first, then checks lockout. Checking earlier would let an attacker find out which usernames exist or are locked. |
| **Admin-only user management UI** | `/Admin/Users` lists the users in the *current* space. The admin can lock a user (15 min, 1 hour, custom UTC time, or indefinitely) or unlock them. Admins can't lock themselves. |
| **Path-based space support** | Admin pages use the Razor `asp-page` and `asp-page-handler` helpers. Links and forms keep the right `PathBase` under path-based spaces like `/space3`. |
| **Host-based and path-based space resolution** | Same as Spaces: `space1.dev.localhost:5001`, `space2.dev.localhost:5001`, and `/space3`. |

## Design Choices

### Admin model

The original AccountLockout sample uses one global admin, set in `Sample:AdminSubjectId`. That doesn't work across spaces, because each space has its own users and its own `UserSubjectId` values.

Here, admin status is a per-space profile attribute called `is_admin`. Each space seeds a user named `admin` with `is_admin = true`.

`Login.cshtml.cs` already copies every profile attribute into the session cookie as a claim, so `is_admin` comes along for free. The `Policies.Admin` authorization policy in `Policies.cs` then requires `is_admin == true`.

### Lockout attributes

`account_locked_until` (DateTime) and `account_locked_indefinitely` (Boolean) come straight from the AccountLockout sample. So do `AccountLockoutProfileAttributes`, `AccountLockoutService`, and `AccountLockoutModels`.

Storage is space-scoped, and so are `IUserProfileAdmin` and `IUserProfileSelfService`. `AccountLockoutService` therefore always works on the space resolved for the current request. No extra per-space plumbing was needed.

### Schema registration

The Spaces sample extends the built-in user profile schema in `Program.cs` with `BuiltInSchemas.UserProfile.Extend(...)`. This sample adds the lockout and admin attributes to that same call, next to `UserName`.

Every space created with `ISpaceAdmin.CreateAsync`, including Default, gets the extended schema. The SQLite-based AccountLockout sample needs a `SchemaBootstrapper` step for this. Here it isn't needed, because schema templates apply to all spaces.

### Tests

The Playwright tests from Spaces (`ClientCredentialsTests` and `LoginTests`) now live in `tests/SpacesAccountLockout.PlaywrightTests`, adapted to this sample's names.

A new `LockoutTests.cs` checks lockout isolation end to end:

- Locking `example-user` in space1 blocks sign-in there and shows the lockout message.
- `example-user` in space2 and Default can still sign in.
- Unlocking restores sign-in in space1.
- A non-admin can't open `/Admin/Users`.
- Each admin page lists only its own space's users.

See [Running the Tests](#running-the-tests).

## Spaces

| Space | Resolution | URL |
|-------|-----------|-----|
| Default | Fallback (no explicit match) | `https://localhost:5001` |
| space1 | Host-based | `https://space1.dev.localhost:5001` |
| space2 | Host-based | `https://space2.dev.localhost:5001` |
| space3 | Path-based | `https://localhost:5001/space3` |

## Demo Credentials

All passwords are `Pa$$Word123456789`.

| Space | Admin (can lock/unlock) | Space-Specific User | Shared User |
|-------|--------------------------|----------------------|-------------|
| Default | `admin` | `default-user` | `example-user` |
| space1 | `admin` | `space1-user` | `example-user` |
| space2 | `admin` | `space2-user` | `example-user` |
| space3 | `admin` | _(none)_ | `example-user` |

Every user above is seeded **separately in each space**. The same username in two spaces means two separate accounts, each with its own lockout state.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Running the Sample

```bash
cd src/SpacesAccountLockout
dotnet run
```

The app starts at `https://localhost:5001`.

If you haven't trusted the ASP.NET Core development certificate yet, run:

```bash
dotnet dev-certs https --trust
```

## Walkthrough: Lockout Is Isolated Per Space

1. Go to `https://space1.dev.localhost:5001/Account/Login` and sign in as `admin` / `Pa$$Word123456789`.
2. Click **Admin: Users** in the top nav. It only shows up because this account has `is_admin = true` in space1.
3. Lock `example-user` for 15 minutes, or indefinitely.
4. Sign out and sign in as `example-user` in **space1**. The password is accepted, but you'll see *"This account is locked until ..."* and no session is created.
5. Go to `https://space2.dev.localhost:5001/Account/Login` and sign in as `example-user` / `Pa$$Word123456789`. This works, because space2's `example-user` is a separate account that isn't locked.
6. Back in space1, sign in as `admin`, open **Admin: Users**, and unlock `example-user`. That user can now sign in to space1 again.

## Running the Tests

The end-to-end tests are in `tests/SpacesAccountLockout.PlaywrightTests`. They use [Playwright for .NET](https://playwright.dev/dotnet/) and [Aspire Testing](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/testing).

The tests start the full app through the Aspire AppHost and drive it with a real browser. The suite includes `ClientCredentialsTests` and `LoginTests` from the Spaces sample, plus the new `LockoutTests`.

```bash
# Build first
dotnet build

# Install Playwright browsers (first time only)
pwsh tests/SpacesAccountLockout.PlaywrightTests/bin/Debug/net10.0/.playwright/package/bin/playwright.ps1 install chromium

# Run tests
dotnet test --project tests/SpacesAccountLockout.PlaywrightTests
```

> The root `global.json` sets `dotnet test` to use Microsoft.Testing.Platform (`"test": { "runner": "Microsoft.Testing.Platform" }`). The xUnit v3 test project needs this on the .NET 10 SDK.

## How It Works

### Space Resolution and Data Isolation

This works the same as in the Spaces sample. See [Spaces/Documentation.md](../Spaces/Documentation.md) for details on `ISpaceContextAccessor`, host vs. path resolution, and how data is isolated per space.

### Schema Extension (`Program.cs`)

```csharp
.AddInMemoryDataExtensionSchemas([BuiltInSchemas.UserProfile.Extend(
    DemoUserAttributes.UserName,
    AccountLockoutProfileAttributes.AccountLockedUntil,
    AccountLockoutProfileAttributes.AccountLockedIndefinitely,
    AccountLockoutProfileAttributes.IsAdmin)]);
```

This extends the schema *template* used whenever storage is set up for a space. Default, space1, space2, and space3 all end up with the same profile schema.

### Lockout Check After Authentication (`Pages/Account/Login.cshtml.cs`)

```csharp
var profile = await profileSelfService.TryGetAsync(subjectId, ct);

// Checked only *after* password verification succeeds, to avoid an
// account-enumeration signal (see UserManagement/AccountLockout's README).
if (profile is not null)
{
    var lockoutState = accountLockoutService.GetState(profile);
    if (lockoutState.IsLocked)
    {
        return Fail(accountLockoutService.Describe(lockoutState));
    }
}
```

### Admin Authorization (`Policies.cs` + `Program.cs`)

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Admin, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim(Policies.IsAdminClaimType, "True", "true");
    });
```

`/Admin/Users` has `[Authorize(Policy = Policies.Admin)]`.

`app.UseSpaceResolution()` runs before IdentityServer and authentication. `IUserProfileAdmin` and `AccountLockoutService` are resolved after that, inside the current space. Every query, lock, and unlock on the page stays within the admin's own space.

### Storage Providers

The sample uses an in-memory SQLite database (`AddSqliteInMemory()`). Spaces, users, and lockout state reset on every restart. `Program.cs` has commented-out alternatives:

| Provider | Package | Registration |
|---|---|---|
| SQLite (file) | `Duende.Storage.Sqlite` (already referenced) | `x.AddSqlite(o => o.ConnectionString = ...)` |
| SQL Server | `Duende.Storage.MsSql` | `x.AddMsSql(_ => () => new SqlConnection(...), o => o.SchemaName = "dbo")` |
| PostgreSQL | `Duende.Storage.PostgreSql` | `x.AddPostgreSql(_ => NpgsqlDataSource.Create(...), o => o.SchemaName = "public")` |
| Oracle | `Duende.Storage.Oracle` | `x.AddOracle(_ => () => new OracleConnection(...), o => o.SchemaName = "IDENTITYSERVER")` |

To switch:

1. Uncomment the provider's `PackageVersion` in `Directory.Packages.props`. Then uncomment its `PackageReference` in `src/SpacesAccountLockout/SpacesAccountLockout.csproj`.
2. In `Program.cs`, replace `.AddStorage(x => x.AddSqliteInMemory())` with the matching commented-out block. Add the `using` directives it lists.
3. Provide a `ConnectionStrings:Storage` connection string, in one of two ways:
   - **With Aspire** (SQL Server, PostgreSQL, Oracle): in `aspire/AppHost/Program.cs`, uncomment the database resource and its `.WithReference(storage)` and `.WaitFor(storage)` lines. Also uncomment its `Aspire.Hosting.*` package in `Directory.Packages.props` and `aspire/AppHost/AppHost.csproj`. Aspire then runs the database in a container (Docker or Podman required) and passes the connection string to the app. That's why the resource is named `Storage`.
   - **Without Aspire**: add `ConnectionStrings:Storage` to `appsettings.json`, user secrets, or environment variables. A SQLite file database doesn't need one. It defaults to `SpacesAccountLockout.db`.

`IStorageInstanceSchema.MigrateAsync` creates the database schema at startup. `SeedData` skips seeding if any space already exists. With a persistent database, your data and lockout state survive restarts. If seeding stops partway through, start over with an empty database.

## Further Reading

- [Duende IdentityServer Documentation](https://docs.duendesoftware.com/identityserver/)
- [IdentityServer Spaces](https://docs.duendesoftware.com/identityserver/spaces/)
- [Duende User Management](https://docs.duendesoftware.com/identityserver/identity/user-management/)
