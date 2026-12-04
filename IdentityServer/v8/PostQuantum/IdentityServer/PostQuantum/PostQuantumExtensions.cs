// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using Duende.IdentityServer.Endpoints.Results;
using Duende.IdentityServer.Hosting;
using Duende.IdentityServer.ResponseHandling;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

public static class PostQuantumExtensions
{
    // This key is public sample data. Never use it outside local testing.
    private const string StaticKeySeed = "000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F";

    /// <summary>
    /// Adds a static ML-DSA signing key and publishes it in the JSON Web Key Set (JWKS).
    /// Classical keys stay the default. Clients and APIs opt in with <c>AllowedIdentityTokenSigningAlgorithms</c>
    /// and <c>AllowedAccessTokenSigningAlgorithms</c>.
    /// </summary>
    public static IIdentityServerBuilder AddPostQuantumSigning(this IIdentityServerBuilder builder, string algorithm)
    {
        var mlDsa = MLDsa.ImportMLDsaPrivateSeed(
            ToMLDsaAlgorithm(algorithm),
            Convert.FromHexString(StaticKeySeed));
        var key = new MlDsaSecurityKey(mlDsa);
        key.KeyId = Base64UrlEncoder.Encode(key.ComputeJwkThumbprint());

        builder.AddSigningCredential(key, algorithm);
        builder.Services.Replace(
            ServiceDescriptor.Transient<IDiscoveryResponseGenerator, PostQuantumDiscoveryResponseGenerator>());
        builder.Services.Replace(
            ServiceDescriptor.Transient<IHttpResponseWriter<JsonWebKeysResult>, PostQuantumJsonWebKeysHttpWriter>());

        return builder;
    }

    private static MLDsaAlgorithm ToMLDsaAlgorithm(string algorithm) => algorithm switch
    {
        PostQuantumAlgorithms.MLDsa44 => MLDsaAlgorithm.MLDsa44,
        PostQuantumAlgorithms.MLDsa65 => MLDsaAlgorithm.MLDsa65,
        PostQuantumAlgorithms.MLDsa87 => MLDsaAlgorithm.MLDsa87,
        _ => throw new ArgumentException($"'{algorithm}' is not an ML-DSA algorithm.", nameof(algorithm))
    };
}
