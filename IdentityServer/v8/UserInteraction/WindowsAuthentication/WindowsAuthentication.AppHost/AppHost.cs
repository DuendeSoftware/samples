var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idp);

builder.Build().Run();
