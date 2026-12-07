// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

internal static class MLDsaSigningKeyFactory
{
    internal static IReadOnlyList<MlDsaSecurityKey> CreateAll(IConfiguration configuration, string algorithm)
    {
        var mlDsaAlgorithm = ToMLDsaAlgorithm(algorithm);
        return ReadPrivateSeeds(configuration)
            .Select(seed => Create(seed, mlDsaAlgorithm))
            .ToArray();
    }

    private static MlDsaSecurityKey Create(byte[] seed, MLDsaAlgorithm algorithm)
    {
        try
        {
            var key = new MlDsaSecurityKey(MLDsa.ImportMLDsaPrivateSeed(algorithm, seed));
            key.KeyId = Base64UrlEncoder.Encode(key.ComputeJwkThumbprint());
            return key;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(seed);
        }
    }

    private static IEnumerable<byte[]> ReadPrivateSeeds(IConfiguration configuration)
    {
        const string configurationKey = "PostQuantum:MLDsaPrivateSeeds";
        var configuredSeeds = configuration.GetSection(configurationKey).GetChildren().ToArray();
        if (configuredSeeds.Length == 0)
        {
            throw new InvalidOperationException(
                $"Configure '{configurationKey}' with one or more Base64-encoded 32-byte ML-DSA private seeds. " +
                "Run 'dotnet run --file SeedGenerator.cs' from the sample directory to generate one.");
        }

        foreach (var configuredSeed in configuredSeeds)
        {
            byte[] seed;
            try
            {
                seed = Convert.FromBase64String(configuredSeed.Value ?? "");
            }
            catch (FormatException ex)
            {
                throw new InvalidOperationException(
                    $"The configured '{configuredSeed.Path}' value is not valid Base64.", ex);
            }

            if (seed.Length != 32)
            {
                throw new InvalidOperationException(
                    $"The configured '{configuredSeed.Path}' value must decode to exactly 32 bytes.");
            }

            yield return seed;
        }
    }

    private static MLDsaAlgorithm ToMLDsaAlgorithm(string algorithm) => algorithm switch
    {
        PostQuantumAlgorithms.MLDsa44 => MLDsaAlgorithm.MLDsa44,
        PostQuantumAlgorithms.MLDsa65 => MLDsaAlgorithm.MLDsa65,
        PostQuantumAlgorithms.MLDsa87 => MLDsaAlgorithm.MLDsa87,
        _ => throw new ArgumentException($"'{algorithm}' is not an ML-DSA algorithm.", nameof(algorithm))
    };
}
