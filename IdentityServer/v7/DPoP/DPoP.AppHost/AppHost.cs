// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../IdentityServerHost/src/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj");

builder.AddDotnetProject("webclient", "../WebClient/WebClient.csproj")
    .WaitFor(idp)
    .WaitFor(api);

builder.AddDotnetProject("clientcredentials", "../ClientCredentials/ClientCredentials.csproj")
    .WaitFor(idp)
    .WaitFor(api);

builder.Build().Run();
