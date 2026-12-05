// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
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
        var key = CreateStaticSigningKey(configuration, algorithm);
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

    private static MlDsaSecurityKey CreateStaticSigningKey(IConfiguration configuration, string algorithm)
    {
        var seed = ReadPrivateSeed(configuration);
        try
        {
            var key = new MlDsaSecurityKey(MLDsa.ImportMLDsaPrivateSeed(ToMLDsaAlgorithm(algorithm), seed));
            key.KeyId = Base64UrlEncoder.Encode(key.ComputeJwkThumbprint());
            return key;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(seed);
        }
    }

    private static byte[] ReadPrivateSeed(IConfiguration configuration)
    {
        const string configurationKey = "PostQuantum:MLDsaPrivateSeed";
        var configuredSeed = configuration[configurationKey]
            ?? throw new InvalidOperationException(
                $"Configure '{configurationKey}' with a Base64-encoded 32-byte ML-DSA private seed. " +
                "Run 'dotnet run --file SeedGenerator.cs' from the sample directory to generate one.");

        byte[] seed;
        try
        {
            seed = Convert.FromBase64String(configuredSeed);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                $"The configured '{configurationKey}' value is not valid Base64.", ex);
        }

        if (seed.Length != 32)
        {
            throw new InvalidOperationException(
                $"The configured '{configurationKey}' value must decode to exactly 32 bytes.");
        }

        return seed;
    }

    private static MLDsaAlgorithm ToMLDsaAlgorithm(string algorithm) => algorithm switch
    {
        PostQuantumAlgorithms.MLDsa44 => MLDsaAlgorithm.MLDsa44,
        PostQuantumAlgorithms.MLDsa65 => MLDsaAlgorithm.MLDsa65,
        PostQuantumAlgorithms.MLDsa87 => MLDsaAlgorithm.MLDsa87,
        _ => throw new ArgumentException($"'{algorithm}' is not an ML-DSA algorithm.", nameof(algorithm))
    };
}
