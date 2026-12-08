var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../../Apis/SimpleApi/SimpleApi.csproj");

var idsvr = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idsvr);

builder.Build().Run();
