var builder = DistributedApplication.CreateBuilder(args);

// By default the sample uses an in-memory SQLite database, so no database resource is
// needed. When switching storage providers in src/SpacesAccountLockout/Program.cs,
// uncomment the matching database resource below, uncomment its Aspire.Hosting.*
// package in Directory.Packages.props and AppHost.csproj, and uncomment the
// .WithReference/.WaitFor lines on the project.
//
// The database resource is named "Storage", so Aspire passes its connection string to
// the app as ConnectionStrings__Storage, which is what the provider code reads.
// A SQLite file database needs no AppHost changes.

// SQL Server (package: Aspire.Hosting.SqlServer):
// var storage = builder.AddSqlServer("sqlserver")
//     .WithDataVolume()
//     .AddDatabase("Storage", "SpacesAccountLockout");

// PostgreSQL (package: Aspire.Hosting.PostgreSQL):
// var storage = builder.AddPostgres("postgres")
//     .WithDataVolume()
//     .AddDatabase("Storage", "spacesaccountlockout");

// Oracle (package: Aspire.Hosting.Oracle). FREEPDB1 is the pluggable database of the
// Oracle Database Free container image:
// var storage = builder.AddOracle("oracle")
//     .WithDataVolume()
//     .AddDatabase("Storage", "FREEPDB1");

builder.AddDotnetProject("SpacesAccountLockout", "../../src/SpacesAccountLockout/SpacesAccountLockout.csproj")
    // .WithReference(storage)
    // .WaitFor(storage)
    .WithEndpoint("https", e =>
    {
        e.Port = 5001;
        e.TargetPort = 5001;
        e.IsProxied = false;
    });

builder.Build().Run();
