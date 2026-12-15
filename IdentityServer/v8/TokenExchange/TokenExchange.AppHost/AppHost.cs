var builder = DistributedApplication.CreateBuilder(args);

var idsrv = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");
builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idsrv);

builder.Build().Run();
