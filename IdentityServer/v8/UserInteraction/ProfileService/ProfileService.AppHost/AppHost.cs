var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("simpleapi", "../../../Apis/SimpleApi/SimpleApi.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idp)
    .WaitFor(api);

builder.Build().Run();
