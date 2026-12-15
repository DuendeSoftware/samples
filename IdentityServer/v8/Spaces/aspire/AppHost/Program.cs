var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("Spaces", "../../src/Spaces/Spaces.csproj")
    .WithEndpoint("https", e =>
    {
        e.Port = 5001;
        e.TargetPort = 5001;
        e.IsProxied = false;
    });

builder.Build().Run();
