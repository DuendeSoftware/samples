// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var clientResourceParameter = builder.AddParameter("resource", "help");

var idp = builder.AddDotnetProject("identityserver", "../IdentityServerHost/IdentityServerHost.csproj");

var client = builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WithArgs("--resource", clientResourceParameter);

builder.Build().Run();
