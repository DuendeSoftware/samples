// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Internal;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using Duende.IdentityServer.Services.KeyManagement;
using Duende.IdentityServer.Stores;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;

namespace PostQuantum.IdentityServer.PostQuantum;

/// <summary>
/// The slot approach relies on how IdentityServer's key manager behaves internally. Before the server accepts
/// requests, this check runs a throw-away key manager against an in-memory store. If an IdentityServer update
/// changes that behavior, startup fails with a clear message instead of signing incorrectly.
/// </summary>
internal sealed class PostQuantumCompatibilityCheck(PostQuantumKeySlot slot) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var options = new IdentityServerOptions();
        options.KeyManagement.InitializationDuration = TimeSpan.Zero;
        options.KeyManagement.SigningAlgorithms = [new SigningAlgorithmOptions("RS256")];
        var probeSlot = PostQuantumKeySlot.Add(options.KeyManagement, slot.Algorithm);

        var dataProtection = new EphemeralDataProtectionProvider();
        var protector = new PostQuantumKeyProtector(
            new DataProtectionKeyProtector(options.KeyManagement, dataProtection), probeSlot, options.KeyManagement, dataProtection);
        var store = new InMemoryKeyStore();

        IKeyManager NewKeyManager() => new PostQuantumKeyProjection(
            new KeyManager(options, store, new InMemoryKeyCache(), protector, TimeProvider.System,
                new DefaultConcurrencyLock<KeyManager>(), NullLogger<KeyManager>.Instance, new FixedIssuerName()),
            probeSlot);

        try
        {
            var manager = NewKeyManager();
            var created = await manager.GetCurrentKeysAsync(ct);         // creates the keys
            var cached = await manager.GetCurrentKeysAsync(ct);          // served from the key manager's cache
            var reloaded = await NewKeyManager().GetCurrentKeysAsync(ct); // loaded back from the store

            var ids = new[] { created, cached, reloaded }
                .Select(keys => keys.OfType<MLDsaKeyContainer>().Single().Id)
                .Distinct()
                .ToArray();
            var stored = store.Keys.Where(k => k.Algorithm == slot.Algorithm).Select(k => k.Id).ToArray();
            if (ids.Length != 1 || stored.Length != 1 || stored[0] != ids[0])
            {
                throw new InvalidOperationException("The key manager didn't keep one ML-DSA key across create, cache and reload.");
            }

            var key = reloaded.OfType<MLDsaKeyContainer>().Single().ToSecurityKey();
            var data = Encoding.UTF8.GetBytes("probe");
            var signature = key.CryptoProviderFactory.CreateForSigning(key, slot.Algorithm).Sign(data);
            if (!key.CryptoProviderFactory.CreateForVerifying(key, slot.Algorithm).Verify(data, signature))
            {
                throw new InvalidOperationException("The ML-DSA test signature didn't verify.");
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "This post-quantum sample isn't compatible with this version of Duende IdentityServer's automatic key " +
                $"management ({typeof(KeyManager).Assembly.GetName().Version}).", ex);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private sealed class InMemoryKeyStore : ISigningKeyStore
    {
        public List<SerializedKey> Keys { get; } = [];

        public Task<IReadOnlyCollection<SerializedKey>> LoadKeysAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyCollection<SerializedKey>>(Keys.ToArray());

        public Task StoreKeyAsync(SerializedKey key, CancellationToken ct)
        {
            Keys.Add(key);
            return Task.CompletedTask;
        }

        public Task DeleteKeyAsync(string id, CancellationToken ct)
        {
            Keys.RemoveAll(k => k.Id == id);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryKeyCache : ISigningKeyStoreCache
    {
        private IReadOnlyCollection<KeyContainer>? _keys;

        public Task<IReadOnlyCollection<KeyContainer>?> GetKeysAsync(CancellationToken ct) => Task.FromResult(_keys);

        public Task StoreKeysAsync(IReadOnlyCollection<KeyContainer> keys, TimeSpan duration, CancellationToken ct)
        {
            _keys = keys;
            return Task.CompletedTask;
        }
    }

    private sealed class FixedIssuerName : IIssuerNameService
    {
        public Task<string> GetCurrentAsync(CancellationToken ct) => Task.FromResult("urn:post-quantum-compatibility-check");
    }
}
