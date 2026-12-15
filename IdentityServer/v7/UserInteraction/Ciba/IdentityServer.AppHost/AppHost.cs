// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idsvr = builder.AddDotnetProject("identityserverhost", "../IdentityServerHost/IdentityServerHost.csproj");

var api = builder.AddDotnetProject("simpleapi", "../../../Apis/SimpleApi/SimpleApi.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(idsvr)
    .WaitFor(api)
    .WithEnvironment("IS_IN_ASPIRE", true.ToString());

builder.Build().Run();
