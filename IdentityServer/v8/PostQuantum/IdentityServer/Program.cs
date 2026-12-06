// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using PostQuantum.IdentityServer;
using PostQuantum.IdentityServer.PostQuantum;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// ML-DSA needs OpenSSL 3.5+ on Linux, or Windows with ML-DSA support in CNG.
// It isn't available on macOS in .NET 10 or .NET 11.
if (!MLDsa.IsSupported)
{
    throw new PlatformNotSupportedException(
        "ML-DSA is unavailable on this platform. Run the sample on Linux with OpenSSL 3.5 or later, " +
        "such as with the included Dockerfile, or on Windows with ML-DSA support in CNG.");
}

const string postQuantumAlgorithm = PostQuantumAlgorithms.MLDsa65;
var identityServer = builder.Services.AddIdentityServer()
    .AddInMemoryApiScopes(Config.ApiScopes)
    .AddInMemoryApiResources(Config.GetApiResources(postQuantumAlgorithm))
    .AddInMemoryClients(Config.Clients);

identityServer.AddPostQuantumSigning(builder.Configuration, postQuantumAlgorithm);

var app = builder.Build();

app.UseIdentityServer();
app.MapDefaultEndpoints();

app.Run();
