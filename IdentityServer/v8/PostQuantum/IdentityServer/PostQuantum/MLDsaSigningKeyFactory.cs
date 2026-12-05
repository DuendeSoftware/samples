// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

internal static class MLDsaSigningKeyFactory
{
    internal static MlDsaSecurityKey Create(IConfiguration configuration, string algorithm)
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
