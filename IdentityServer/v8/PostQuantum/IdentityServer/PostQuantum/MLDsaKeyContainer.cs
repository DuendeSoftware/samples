// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Duende.IdentityServer.Services.KeyManagement;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

/// <summary>
/// An ML-DSA signing key as IdentityServer's key management stores it.
/// Only the 32-byte seed is persisted (the private key format RFC 9964 uses); the full key is derived from it.
/// The key ID is the RFC 7638 thumbprint of the public key.
/// </summary>
public sealed class MLDsaKeyContainer : KeyContainer
{
    private readonly MlDsaSecurityKey _key;

    [JsonConstructor]
    public MLDsaKeyContainer(string algorithm, DateTime created, byte[] seed)
        : this(algorithm, created, MLDsa.ImportMLDsaPrivateSeed(ToMLDsaAlgorithm(algorithm), seed), seed)
    {
    }

    private MLDsaKeyContainer(string algorithm, DateTime created, MLDsa mlDsa, byte[]? seed)
    {
        _key = new MlDsaSecurityKey(mlDsa);
        Id = _key.KeyId = Base64UrlEncoder.Encode(_key.ComputeJwkThumbprint());
        Algorithm = algorithm;
        Created = created;
        Seed = seed ?? mlDsa.ExportMLDsaPrivateSeed();
    }

    public byte[] Seed { get; }

    public static MLDsaKeyContainer Generate(string algorithm, DateTime created) =>
        new(algorithm, created, MLDsa.GenerateKey(ToMLDsaAlgorithm(algorithm)), null);

    public override AsymmetricSecurityKey ToSecurityKey() => _key;

    public static MLDsaAlgorithm ToMLDsaAlgorithm(string algorithm) => algorithm switch
    {
        PostQuantumAlgorithms.MLDsa44 => MLDsaAlgorithm.MLDsa44,
        PostQuantumAlgorithms.MLDsa65 => MLDsaAlgorithm.MLDsa65,
        PostQuantumAlgorithms.MLDsa87 => MLDsaAlgorithm.MLDsa87,
        _ => throw new ArgumentException($"'{algorithm}' is not an ML-DSA algorithm.", nameof(algorithm))
    };
}
