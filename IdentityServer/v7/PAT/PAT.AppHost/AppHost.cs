// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj");

var patParameter = builder.AddParameter("generated-pat");

var client = builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WithArgs("--pat", patParameter);

builder.Build().Run();
