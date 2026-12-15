// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var api1 = builder.AddDotnetProject(Services.Api1.ToString(), "../OpenApi.Api1/OpenApi.Api1.csproj");

var api2 = builder.AddDotnetProject(Services.Api2.ToString(), "../OpenApi.Api2/OpenApi.Api2.csproj");
var bff = builder.AddDotnetProject(Services.Bff.ToString(), "../OpenApi.Bff/OpenApi.Bff.csproj");

bff.WithReference(api1)
    .WithReference(api2)
    .WithReference(bff)
    ;

builder.Build().Run();
