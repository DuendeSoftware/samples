var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../../IdentityServerHost/src/IdentityServerHost.csproj");

builder.AddDotnetProject("resource-based-api", "../../../Apis/ResourceBasedApi/ResourceBasedApi.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("client", "../src/Client.csproj")
    .WaitFor(idp)
    .WithEnvironment("IS_IN_ASPIRE", true.ToString());

builder.Build().Run();
