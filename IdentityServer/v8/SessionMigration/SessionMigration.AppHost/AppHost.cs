var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("sessionmigration", "../SessionMigration.csproj");

builder.Build().Run();
