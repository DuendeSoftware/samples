var builder = DistributedApplication.CreateBuilder(args);

var identityServer = builder.AddDotnetProject("identityserver", "../IdentityServer/IdentityServer.csproj")
    .WithExternalHttpEndpoints();

var apiService = builder.AddDotnetProject("apiservice", "../Aspire.ApiService/Aspire.ApiService.csproj")
    .WithReference(identityServer);

var webFrontend = builder.AddDotnetProject("webfrontend", "../Aspire.Web/Aspire.Web.csproj")
    .WithReference(apiService)
    .WithReference(identityServer)
    .WithExternalHttpEndpoints();

identityServer.WithReference(webFrontend);

builder.Build().Run();
