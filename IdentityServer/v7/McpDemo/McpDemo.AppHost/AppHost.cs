// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("mcpdemo-identityserver", "../McpDemo.IdentityServer/McpDemo.IdentityServer.csproj");

var mcpServer = builder.AddDotnetProject("mcpdemo-mcpserver", "../McpDemo.McpServer/McpDemo.McpServer.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("mcpdemo-client", "../McpDemo.Client/McpDemo.Client.csproj")
    .WaitFor(idp)
    .WaitFor(mcpServer);

builder.Build().Run();
