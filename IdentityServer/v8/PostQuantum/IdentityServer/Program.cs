// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using PostQuantum.IdentityServer;
using PostQuantum.IdentityServer.PostQuantum;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// ML-DSA needs OpenSSL 3.5+ on Linux, or Windows with ML-DSA support in CNG.
// It isn't available on macOS in .NET 10 or .NET 11.
var postQuantumAlgorithm = MLDsa.IsSupported ? PostQuantumAlgorithms.MLDsa65 : null;
if (postQuantumAlgorithm is null)
{
    Console.WriteLine("WARNING: ML-DSA is not supported on this platform. All tokens will be signed with RS256.");
}

var identityServer = builder.Services.AddIdentityServer()
    .AddInMemoryApiScopes(Config.ApiScopes)
    .AddInMemoryApiResources(Config.GetApiResources(postQuantumAlgorithm))
    .AddInMemoryClients(Config.Clients);

if (postQuantumAlgorithm is not null)
{
    identityServer.AddPostQuantumSigning(builder.Configuration, postQuantumAlgorithm);
}

var app = builder.Build();

app.UseIdentityServer();
app.MapDefaultEndpoints();

app.Run();
