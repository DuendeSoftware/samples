// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text.Json;
using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services.KeyManagement;
using Microsoft.AspNetCore.DataProtection;

namespace PostQuantum.IdentityServer.PostQuantum;

/// <summary>
/// Decorates IdentityServer's signing key protector. When the key manager stores a newly created slot key,
/// an ML-DSA key is generated and stored instead, under its real algorithm name and key ID. When the key manager
/// loads that record, it gets back a lifecycle handle under the slot name. Classical keys pass through untouched.
/// </summary>
internal sealed class PostQuantumKeyProtector(
    ISigningKeyProtector inner,
    PostQuantumKeySlot slot,
    KeyManagementOptions options,
    IDataProtectionProvider dataProtectionProvider) : ISigningKeyProtector
{
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("PostQuantum.MLDsaKeys");

    public SerializedKey Protect(KeyContainer key)
    {
        if (key.Algorithm != slot.Name)
        {
            return inner.Protect(key);
        }

        // Generate an ML-DSA key and store it in place of the key manager's placeholder key.
        var mlDsaKey = MLDsaKeyContainer.Generate(slot.Algorithm, key.Created);
        key.Id = mlDsaKey.Id;
        slot.Remember(mlDsaKey);

        var json = JsonSerializer.Serialize(mlDsaKey);
        return new SerializedKey
        {
            Version = 1,
            Id = mlDsaKey.Id,
            Created = mlDsaKey.Created,
            Algorithm = mlDsaKey.Algorithm, // "ML-DSA-65", not the slot name
            DataProtected = options.DataProtectKeys,
            Data = options.DataProtectKeys ? _protector.Protect(json) : json
        };
    }

    public KeyContainer Unprotect(SerializedKey record)
    {
        if (record.Algorithm == slot.Name)
        {
            // A real key stored under a name that is now the slot. The key manager ignores unknown algorithms.
            return new LifecycleHandle(record.Id, "unconfigured:" + record.Algorithm, record.Created);
        }

        if (record.Algorithm != slot.Algorithm)
        {
            return inner.Unprotect(record);
        }

        var json = record.DataProtected ? _protector.Unprotect(record.Data) : record.Data;
        var key = JsonSerializer.Deserialize<MLDsaKeyContainer>(json);
        if (key is null || key.Id != record.Id)
        {
            throw new CryptographicException($"Invalid ML-DSA signing key record '{record.Id}'.");
        }

        slot.Remember(key);
        return new LifecycleHandle(key.Id, slot.Name, key.Created);
    }
}
