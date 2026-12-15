var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../../IdentityServerHost/src/IdentityServerHost.csproj");

builder.AddDotnetProject("simple-api", "../../../Apis/SimpleApi/SimpleApi.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("client", "../src/Client.csproj")
    .WaitFor(idp);

builder.Build().Run();
