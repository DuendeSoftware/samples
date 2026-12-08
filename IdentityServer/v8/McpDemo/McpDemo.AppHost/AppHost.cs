var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("mcpdemo-identityserver", "../McpDemo.IdentityServer/McpDemo.IdentityServer.csproj");

var mcpServer = builder.AddDotnetProject("mcpdemo-mcpserver", "../McpDemo.McpServer/McpDemo.McpServer.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("mcpdemo-client", "../McpDemo.Client/McpDemo.Client.csproj")
    .WaitFor(idp)
    .WaitFor(mcpServer);

builder.Build().Run();
