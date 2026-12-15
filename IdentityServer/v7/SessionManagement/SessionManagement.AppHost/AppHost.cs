var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../../Apis/SimpleApi/SimpleApi.csproj");

var idsrv = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idsrv);

builder.Build().Run();
