// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../../IdentityServerHost/src/IdentityServerHost.csproj");

builder.AddDotnetProject("resource-based-api", "../../../Apis/ResourceBasedApi/ResourceBasedApi.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("client", "../src/Client.csproj")
    .WaitFor(idp)
    .WithEnvironment("IS_IN_ASPIRE", true.ToString());

builder.Build().Run();
