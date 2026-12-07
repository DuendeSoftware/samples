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
    /// Adds static ML-DSA signing and validation keys and publishes them in the JSON Web Key Set (JWKS).
    /// The first configured key signs new tokens, and every configured key is published for validation.
    /// Because this registers a signing credential store, IdentityServer uses the ML-DSA key by default for clients
    /// and APIs that don't restrict their signing algorithms. Restrict them with
    /// <c>AllowedIdentityTokenSigningAlgorithms</c> and <c>AllowedAccessTokenSigningAlgorithms</c>.
    /// </summary>
    public static IIdentityServerBuilder AddPostQuantumSigning(
        this IIdentityServerBuilder builder,
        IConfiguration configuration,
        string algorithm)
    {
        var keys = MLDsaSigningKeyFactory.CreateAll(configuration, algorithm);
        var signingKey = keys[0];
        builder.Services.AddSingleton<ISigningCredentialStore>(
            new InMemorySigningCredentialsStore(new SigningCredentials(signingKey, algorithm)));
        builder.Services.AddSingleton<IValidationKeysStore>(
            new InMemoryValidationKeysStore(keys.Select(key =>
                new SecurityKeyInfo
                {
                    Key = key,
                    SigningAlgorithm = algorithm
                })));

        builder.Services.Replace(
            ServiceDescriptor.Transient<IDiscoveryResponseGenerator, PostQuantumDiscoveryResponseGenerator>());
        builder.Services.Replace(
            ServiceDescriptor.Transient<IHttpResponseWriter<JsonWebKeysResult>, PostQuantumJsonWebKeysHttpWriter>());

        return builder;
    }
}
