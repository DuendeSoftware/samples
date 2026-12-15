var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../../IdentityServerHost/src/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("simple-api", "../../../Apis/SimpleApi/SimpleApi.csproj");

builder.AddDotnetProject("client", "../src/Client.csproj")
    .WaitFor(idp)
    .WaitFor(api);

builder.Build().Run();
