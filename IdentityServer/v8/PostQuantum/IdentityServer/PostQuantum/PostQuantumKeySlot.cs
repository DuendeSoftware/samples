// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;
using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Services.KeyManagement;
using Microsoft.IdentityModel.Tokens;

namespace PostQuantum.IdentityServer.PostQuantum;

/// <summary>
/// IdentityServer's key manager can only create RSA and EC keys, but the rest of its lifecycle (rotation,
/// announcement, retention, caching, locking and storage) works for any algorithm. So the ML-DSA algorithm
/// borrows an algorithm name the key manager knows but that isn't configured: a "slot".
/// The key manager runs its normal schedule for the slot. <see cref="PostQuantumKeyProtector"/> stores an
/// ML-DSA key whenever the key manager creates a slot key, and <see cref="PostQuantumKeyProjection"/> hands out
/// that ML-DSA key wherever the slot key appears. The slot name is never stored, published or used to sign.
/// </summary>
public sealed class PostQuantumKeySlot : SigningAlgorithmOptions
{
    // Algorithm names the key manager can create keys for. EC keys are the cheapest to generate.
    private static readonly string[] Candidates = ["ES256", "ES384", "ES512", "PS256", "PS384", "PS512", "RS256", "RS384", "RS512"];

    private readonly ConcurrentDictionary<string, MLDsaKeyContainer> _keys = new();

    /// <summary>The ML-DSA algorithm this slot stands for, for example "ML-DSA-65".</summary>
    public required string Algorithm { get; init; }

    /// <summary>Age after which the key manager retires a key (rotation interval plus retention duration).</summary>
    public required TimeSpan RetirementAge { get; init; }

    /// <summary>Adds the slot after the configured classical algorithms, so those stay the default.</summary>
    public static PostQuantumKeySlot Add(KeyManagementOptions options, string algorithm)
    {
        var configured = options.SigningAlgorithms.Where(a => a is not PostQuantumKeySlot).ToList();
        if (configured.Count == 0)
        {
            configured.Add(new SigningAlgorithmOptions("RS256")); // IdentityServer's own default
        }

        var slot = new PostQuantumKeySlot
        {
            Name = Candidates.Except(configured.Select(a => a.Name)).First(),
            Algorithm = algorithm,
            RetirementAge = options.RotationInterval + options.RetentionDuration
        };
        options.SigningAlgorithms = [.. configured, slot];
        return slot;
    }

    public void Remember(MLDsaKeyContainer key)
    {
        _keys[key.Id] = key;

        // Forget keys the key manager has retired, so their private key material isn't kept in memory.
        // They aren't disposed here: a signing or validation operation may still hold a reference to one.
        var retired = DateTime.UtcNow - RetirementAge;
        foreach (var old in _keys.Values.Where(k => k.Created < retired))
        {
            _keys.TryRemove(old.Id, out _);
        }
    }

    /// <summary>Maps a key from the key manager to the ML-DSA key it stands for. Classical keys pass through.</summary>
    public KeyContainer Resolve(KeyContainer key)
    {
        if (key.Algorithm != Name)
        {
            return key;
        }

        return _keys.TryGetValue(key.Id, out var mlDsaKey)
            ? mlDsaKey
            : throw new InvalidOperationException($"The key manager returned unknown post-quantum key '{key.Id}'.");
    }
}

/// <summary>
/// What the key manager sees for a stored ML-DSA key: only its ID, algorithm (the slot name) and creation date.
/// </summary>
internal sealed class LifecycleHandle(string id, string algorithm, DateTime created) : KeyContainer(id, algorithm, created)
{
    public override AsymmetricSecurityKey ToSecurityKey() =>
        throw new InvalidOperationException("A post-quantum lifecycle handle can't be used for signing.");
}

/// <summary>
/// Decorates <see cref="IKeyManager"/> so IdentityServer's signing and validation services see the ML-DSA keys
/// instead of the slot keys.
/// </summary>
internal sealed class PostQuantumKeyProjection(IKeyManager inner, PostQuantumKeySlot slot) : IKeyManager
{
    public async Task<IReadOnlyCollection<KeyContainer>> GetAllKeysAsync(CancellationToken ct) =>
        (await inner.GetAllKeysAsync(ct)).Select(slot.Resolve).ToArray();

    public async Task<IReadOnlyCollection<KeyContainer>> GetCurrentKeysAsync(CancellationToken ct) =>
        (await inner.GetCurrentKeysAsync(ct)).Select(slot.Resolve).ToArray();
}
