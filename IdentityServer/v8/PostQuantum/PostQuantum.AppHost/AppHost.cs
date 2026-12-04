// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddProject<Projects.IdentityServer>("identityserver");

builder.AddProject<Projects.Client>("client")
    .WaitFor(idp)
    .WithEnvironment("IS_IN_ASPIRE", true.ToString());

builder.Build().Run();
