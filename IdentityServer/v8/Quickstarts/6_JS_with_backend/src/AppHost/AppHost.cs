// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("api", "../Api/Api.csproj");
var webClient = builder.AddDotnetProject("web-client", "../WebClient/WebClient.csproj");
var jsClient = builder.AddDotnetProject("javascript-client", "../JavaScriptClient/JavaScriptClient.csproj");
var idp = builder.AddDotnetProject("identityserver", "../IdentityServer/IdentityServer.csproj");

builder.AddDotnetProject("client", "../Client/Client.csproj")
    .WaitFor(api)
    .WaitFor(webClient)
    .WaitFor(jsClient)
    .WaitFor(idp);

builder.Build().Run();
