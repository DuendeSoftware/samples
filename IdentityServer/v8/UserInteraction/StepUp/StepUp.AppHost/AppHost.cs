var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idp)
    .WaitFor(api);

builder.Build().Run();
