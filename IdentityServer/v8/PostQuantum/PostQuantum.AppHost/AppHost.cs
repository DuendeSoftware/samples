// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserver", "../IdentityServer/IdentityServer.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idp)
    .WithEnvironment("IS_IN_ASPIRE", true.ToString());

builder.AddDotnetProject("webclient", "../WebClient/WebClient.csproj")
    .WaitFor(idp);

builder.Build().Run();
