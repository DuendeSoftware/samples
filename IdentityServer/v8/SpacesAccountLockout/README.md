# Spaces + Account Lockout Sample

This sample combines two other samples in this repository:

- **[Spaces](../Spaces)** — running multiple isolated IdentityServer spaces (tenants) within a single ASP.NET Core host.
- **[UserManagement/AccountLockout](../UserManagement/AccountLockout)** — full-account lockout policy implemented via customer-owned user profile attributes, enforced after authentication.

The result is a multi-tenant IdentityServer where **each space has its own, independent administrator who can lock and unlock users in that space only**. Locking a user named `example-user` in `space1` has zero effect on the completely separate `example-user` profile in `space2` — because, as in the Spaces sample, all profile/account data (including lockout state) is isolated per space.

## What This Sample Shows

| Scenario | How It's Demonstrated |
|----------|----------------------|
| **Multi-tenant lockout isolation** | Each space seeds its own `admin` user and its own lockout attributes; locking a user in one space never affects another space |
| **Per-space schema extension** | The user profile schema (username, lockout attributes, admin flag) is registered once in-memory and applies to every space, including Default, because `AddInMemoryDataExtensionSchemas` is schema-template-level, not per-space |
| **Post-authentication lockout check** | `Login.cshtml.cs` verifies the password first, then checks lockout — avoiding a pre-auth signal that would let an attacker enumerate which usernames exist or are locked |
| **Admin-only user management UI** | `/Admin/Users` lists the users of the *current* space and lets the admin lock (15 min / 1 hour / custom UTC / indefinite) or unlock any user except themselves |
| **Path-based space compatibility** | Admin pages use Razor `asp-page`/`asp-page-handler` helpers, so all links/forms correctly respect `PathBase` under path-routed spaces like `/space3` |
| **Host-based & path-based space resolution** | Inherited from Spaces: `space1.dev.localhost:5001`, `space2.dev.localhost:5001`, and path-based `/space3` |

## Design Choices

- **Admin model**: Rather than a single fixed admin subject/username (as in the original AccountLockout sample, which uses one global `Sample:AdminSubjectId`), admin status here is a per-space boolean profile attribute, `is_admin`. Each space gets its own seeded `admin` user (username `admin`) with `is_admin = true`. This fits the Spaces model naturally, since every space has independently isolated user data anyway — a single global admin subject wouldn't make sense across spaces with disjoint `UserSubjectId` values. The `is_admin` claim is added to the session cookie the same way all other profile attributes are (`Login.cshtml.cs` already iterated `profile.Attributes` into claims), and an ASP.NET Core authorization policy (`Policies.Admin`, in `Policies.cs`) requires `is_admin == true`.
- **Lockout attributes**: `account_locked_until` (DateTime) and `account_locked_indefinitely` (Boolean) are ported verbatim from `AccountLockoutProfileAttributes` / `AccountLockoutService` / `AccountLockoutModels` in UserManagement/AccountLockout. Because storage (and therefore `IUserProfileAdmin` / `IUserProfileSelfService`) is space-scoped, `AccountLockoutService` automatically operates on whichever space's data the current request/scope is resolved for — no special per-space plumbing was needed beyond what Spaces already provides.
- **Schema registration**: Spaces extends the built-in user profile schema in-memory via `BuiltInSchemas.UserProfile.Extend(...)` in `Program.cs`. This sample extends that same call with the lockout and admin attributes alongside the existing `UserName` attribute, so every space created via `ISpaceAdmin.CreateAsync` (including Default) automatically gets the extended schema — no separate per-space schema bootstrap step (like `SchemaBootstrapper` in the SQLite-backed AccountLockout sample) is required because Spaces uses the in-memory SQLite storage with schema templates applied to all spaces uniformly.
- **Ports**: This sample uses `https://localhost:5001`, the same port as the original Spaces sample (they are not intended to run side-by-side).
- **Tests**: The Playwright end-to-end tests from Spaces (`ClientCredentialsTests`, `LoginTests`) were ported to `tests/SpacesAccountLockout.PlaywrightTests` and adapted for this sample's namespace/fixture/resource name. A new `LockoutTests.cs` was added to prove lockout is isolated per space end-to-end: locking `example-user` in space1 rejects sign-in there with the expected lockout message, while `example-user` in space2 and Default still sign in normally; unlocking restores sign-in in space1; a non-admin cannot reach `/Admin/Users`; and each space's admin page only lists that space's own users. See "Running the Tests" below.

## Spaces

| Space | Resolution | URL |
|-------|-----------|-----|
| Default | Fallback (no explicit match) | `https://localhost:5001` |
| space1 | Host-based | `https://space1.dev.localhost:5001` |
| space2 | Host-based | `https://space2.dev.localhost:5001` |
| space3 | Path-based | `https://localhost:5001/t/space3` |

## Demo Credentials

All passwords are `Pa$$Word123456789`.

| Space | Admin (can lock/unlock) | Space-Specific User | Shared User |
|-------|--------------------------|----------------------|-------------|
| Default | `admin` | `default-user` | `example-user` |
| space1 | `admin` | `space1-user` | `example-user` |
| space2 | `admin` | `space2-user` | `example-user` |
| space3 | `admin` | _(none)_ | `example-user` |

Every username above (including `admin` and `example-user`) is seeded **independently per space** — the same username in two different spaces is two completely separate accounts with separate lockout state.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Running the Sample

```bash
cd src/SpacesAccountLockout
dotnet run
```

The app launches at `https://localhost:5001`.

Trust the ASP.NET Core development certificate if you haven't already:

```bash
dotnet dev-certs https --trust
```

## Walkthrough: Lockout Is Isolated Per Space

1. Navigate to `https://space1.dev.localhost:5001/Account/Login` and sign in as `admin` / `Pa$$Word123456789`.
2. Click **Admin: Users** in the top nav (only visible because this account has `is_admin = true` in space1).
3. Lock `example-user` for 15 minutes (or indefinitely).
4. Sign out, then try to sign in as `example-user` in **space1** — authentication succeeds, but you'll see *"This account is locked until ..."* and no session is issued.
5. Now navigate to `https://space2.dev.localhost:5001/Account/Login` and sign in as **the same username**, `example-user` / `Pa$$Word123456789`. Sign-in succeeds normally — space2's `example-user` is a completely independent profile with its own (unlocked) lockout state.
6. Back in space1, sign in as `admin` again, open **Admin: Users**, and unlock `example-user`. Signing in as `example-user` in space1 now succeeds again.

This was manually verified while building this sample (password auth → lock → blocked sign-in → unlock → successful sign-in), including via direct HTTP requests against the running app, and is additionally covered end-to-end by the automated `LockoutTests` described below.

## Running the Tests

The E2E tests use [Playwright for .NET](https://playwright.dev/dotnet/) and [Aspire Testing](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/testing) and live in `tests/SpacesAccountLockout.PlaywrightTests`. They spin up the full app (via the Aspire AppHost) and drive it with a real browser, including `ClientCredentialsTests` and `LoginTests` (ported from the Spaces sample) plus `LockoutTests` (new in this sample), which prove space-isolated lockout end-to-end.

```bash
# Build first
dotnet build

# Install Playwright browsers (first time only)
pwsh tests/SpacesAccountLockout.PlaywrightTests/bin/Debug/net10.0/.playwright/package/bin/playwright.ps1 install chromium

# Run tests
dotnet test --project tests/SpacesAccountLockout.PlaywrightTests
```

> The repository's root `global.json` configures `dotnet test` to use Microsoft.Testing.Platform (`"test": { "runner": "Microsoft.Testing.Platform" }`), which the xUnit v3 test project requires on the .NET 10 SDK.

## How It Works

### Space Resolution & Data Isolation

Unchanged from Spaces — see [Spaces/Documentation.md](../Spaces/Documentation.md) for the full writeup of `ISpaceContextAccessor`, host vs. path resolution, and why all configuration/user data is isolated per space.

### Schema Extension (`Program.cs`)

```csharp
.AddInMemoryDataExtensionSchemas([BuiltInSchemas.UserProfile.Extend(
    DemoUserAttributes.UserName,
    AccountLockoutProfileAttributes.AccountLockedUntil,
    AccountLockoutProfileAttributes.AccountLockedIndefinitely,
    AccountLockoutProfileAttributes.IsAdmin)]);
```

Because this call extends the built-in schema *template* used whenever a space's storage is provisioned, every space — Default, space1, space2, space3 — ends up with the same extended user-profile schema automatically.

### Post-Authentication Lockout Check (`Pages/Account/Login.cshtml.cs`)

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

`/Admin/Users` is decorated with `[Authorize(Policy = Policies.Admin)]`. Because `IUserProfileAdmin` and `AccountLockoutService` are resolved from the current (space-scoped) request pipeline — the same pipeline Spaces already sets up via `app.UseSpaceResolution()` running before IdentityServer/auth — every query and lock/unlock mutation on that page is automatically confined to the admin's own space.

### Storage Providers

The sample stores everything in an in-memory SQLite database (`AddSqliteInMemory()`), so all spaces, users and lockout state are reset on restart. `Program.cs` contains commented-out alternatives:

| Provider | Package | Registration |
|---|---|---|
| SQLite (file) | `Duende.Storage.Sqlite` (already referenced) | `x.AddSqlite(o => o.ConnectionString = ...)` |
| SQL Server | `Duende.Storage.MsSql` | `x.AddMsSql(_ => () => new SqlConnection(...), o => o.SchemaName = "dbo")` |
| PostgreSQL | `Duende.Storage.PostgreSql` | `x.AddPostgreSql(_ => NpgsqlDataSource.Create(...), o => o.SchemaName = "public")` |
| Oracle | `Duende.Storage.Oracle` | `x.AddOracle(_ => () => new OracleConnection(...), o => o.SchemaName = "IDENTITYSERVER")` |

These are all the databases Duende Storage supports. Spaces relies on Duende Storage's storage pools, so the Entity Framework Core and in-memory IdentityServer stores aren't options here. Duende recommends SQLite for local development and automated tests only; see [Duende Storage databases](https://docs.duendesoftware.com/identityserver/data/providers/duende-storage/databases/) for connection strings and production schema migration.

To switch:

1. Uncomment the provider's `PackageVersion` in `Directory.Packages.props` and its `PackageReference` in `src/SpacesAccountLockout/SpacesAccountLockout.csproj`.
2. In `Program.cs`, replace `.AddStorage(x => x.AddSqliteInMemory())` with the matching commented-out block and add the listed `using` directives.
3. Provide the `ConnectionStrings:Storage` connection string, either:
   - **with Aspire** (SQL Server, PostgreSQL, Oracle): in `aspire/AppHost/Program.cs`, uncomment the matching database resource and the `.WithReference(storage)` / `.WaitFor(storage)` lines, and uncomment its `Aspire.Hosting.*` package in `Directory.Packages.props` and `aspire/AppHost/AppHost.csproj`. Aspire then starts the database in a container (Docker or Podman required) and passes the connection string to the app. The resource is named `Storage` for that reason.
   - **without Aspire**: add a `ConnectionStrings:Storage` entry to `appsettings.json` (or user secrets / environment variables). A SQLite file database works without a connection string; it defaults to `SpacesAccountLockout.db`.

The database schema is created at startup by `IStorageInstanceSchema.MigrateAsync`. `SeedData` skips seeding when any space already exists, so restarting against a persistent database keeps existing data, including lockout state. If a seed run is interrupted partway, start again from an empty database.

## Further Reading

- [Spaces Documentation](../Spaces/Documentation.md) — full feature documentation for space resolution, configuration, and management APIs
- [Spaces sample](../Spaces/README.md) — the unmodified source sample this one is based on
- [UserManagement/AccountLockout sample](../UserManagement/AccountLockout/README.md) — the unmodified source sample for lockout attributes, service, and admin page
- [Duende IdentityServer Documentation](https://docs.duendesoftware.com/identityserver/)
- [Duende User Management](https://docs.duendesoftware.com/user-management/)

## Credits

This sample is a combination of two existing samples in this repository and does not modify either of them:

- `IdentityServer/v8/Spaces` — multi-tenancy via Duende Spaces
- `IdentityServer/v8/UserManagement/AccountLockout` — account lockout policy via Duende User Management
