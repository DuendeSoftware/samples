// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Endpoints.Results;
using Duende.IdentityServer.Hosting;
using Duende.IdentityServer.ResponseHandling;
using Duende.IdentityServer.Services.KeyManagement;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PostQuantum.IdentityServer.PostQuantum;

public static class PostQuantumExtensions
{
    /// <summary>
    /// Adds ML-DSA signing keys to IdentityServer's automatic key management and publishes them in the JWKS.
    /// Classical keys stay the default. Clients and APIs opt in with <c>AllowedIdentityTokenSigningAlgorithms</c>
    /// and <c>AllowedAccessTokenSigningAlgorithms</c>.
    /// </summary>
    public static IIdentityServerBuilder AddPostQuantumSigning(this IIdentityServerBuilder builder, string algorithm)
    {
        _ = MLDsaKeyContainer.ToMLDsaAlgorithm(algorithm); // fails fast on an unknown algorithm name

        var services = builder.Services;

        // Add the slot to the key management options, after any classical algorithms configured by the host.
        services.PostConfigure<IdentityServerOptions>(o => PostQuantumKeySlot.Add(o.KeyManagement, algorithm));
        services.AddSingleton(sp => sp.GetRequiredService<IdentityServerOptions>()
            .KeyManagement.SigningAlgorithms.OfType<PostQuantumKeySlot>().Single());

        services.Decorate<ISigningKeyProtector>((sp, inner) => new PostQuantumKeyProtector(
            inner,
            sp.GetRequiredService<PostQuantumKeySlot>(),
            sp.GetRequiredService<IdentityServerOptions>().KeyManagement,
            sp.GetRequiredService<IDataProtectionProvider>()));
        services.Decorate<IKeyManager>((sp, inner) =>
            new PostQuantumKeyProjection(inner, sp.GetRequiredService<PostQuantumKeySlot>()));

        services.Replace(ServiceDescriptor.Transient<IDiscoveryResponseGenerator, PostQuantumDiscoveryResponseGenerator>());
        services.Replace(ServiceDescriptor.Transient<IHttpResponseWriter<JsonWebKeysResult>, PostQuantumJsonWebKeysHttpWriter>());

        services.AddHostedService<PostQuantumCompatibilityCheck>();

        return builder;
    }

    /// <summary>Wraps the last registration of <typeparamref name="T"/> in a decorator, keeping its lifetime.</summary>
    private static void Decorate<T>(this IServiceCollection services, Func<IServiceProvider, T, T> decorator)
        where T : class
    {
        var original = services.Last(d => d.ServiceType == typeof(T));
        services.Remove(original);
        services.Add(new ServiceDescriptor(typeof(T), sp =>
        {
            var inner = original.ImplementationFactory?.Invoke(sp)
                ?? original.ImplementationInstance
                ?? ActivatorUtilities.CreateInstance(sp, original.ImplementationType!);
            return decorator(sp, (T)inner);
        }, original.Lifetime));
    }
}
