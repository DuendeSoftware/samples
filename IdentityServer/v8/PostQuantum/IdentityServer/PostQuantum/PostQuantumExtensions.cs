// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.Endpoints.Results;
using Duende.IdentityServer.Hosting;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.ResponseHandling;
using Duende.IdentityServer.Stores;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

public static class PostQuantumExtensions
{
    /// <summary>
    /// Adds a static ML-DSA signing key and publishes it in the JSON Web Key Set (JWKS).
    /// Classical keys stay the default. Clients and APIs opt in with <c>AllowedIdentityTokenSigningAlgorithms</c>
    /// and <c>AllowedAccessTokenSigningAlgorithms</c>.
    /// </summary>
    public static IIdentityServerBuilder AddPostQuantumSigning(
        this IIdentityServerBuilder builder,
        IConfiguration configuration,
        string algorithm)
    {
        var key = MLDsaSigningKeyFactory.Create(configuration, algorithm);
        builder.Services.AddSingleton<ISigningCredentialStore>(
            new InMemorySigningCredentialsStore(new SigningCredentials(key, algorithm)));
        builder.Services.AddSingleton<IValidationKeysStore>(
            new InMemoryValidationKeysStore(
            [
                new SecurityKeyInfo
                {
                    Key = key,
                    SigningAlgorithm = algorithm
                }
            ]));

        builder.Services.Replace(
            ServiceDescriptor.Transient<IDiscoveryResponseGenerator, PostQuantumDiscoveryResponseGenerator>());
        builder.Services.Replace(
            ServiceDescriptor.Transient<IHttpResponseWriter<JsonWebKeysResult>, PostQuantumJsonWebKeysHttpWriter>());

        return builder;
    }
}
