// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Duende.IdentityServer.Configuration;
using Duende.IdentityServer.Endpoints.Results;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Hosting;
using Duende.IdentityServer.ResponseHandling;
using Duende.IdentityServer.Services;
using Duende.IdentityServer.Stores;
using Duende.IdentityServer.Validation;
using Microsoft.IdentityModel.Tokens;
using JsonWebKey = Duende.IdentityServer.Models.JsonWebKey;

namespace PostQuantum.IdentityServer.PostQuantum;

/// <summary>
/// A JSON Web Key of type "AKP" (Algorithm Key Pair), which RFC 9964 uses for ML-DSA public keys.
/// IdentityServer's <see cref="JsonWebKey"/> model has no <c>pub</c> member, so this subclass adds it.
/// </summary>
public sealed class AkpJsonWebKey : JsonWebKey
{
    [JsonPropertyName("pub")]
    public string? pub { get; set; }
}

/// <summary>
/// IdentityServer's discovery response generator only publishes RSA and EC keys and skips other key types,
/// so this override adds the ML-DSA keys to the JWKS.
/// </summary>
public sealed class PostQuantumDiscoveryResponseGenerator(
    IdentityServerOptions options,
    IResourceStore resourceStore,
    IKeyMaterialService keys,
    ExtensionGrantValidator extensionGrants,
    ISecretsListParser secretParsers,
    IResourceOwnerPasswordValidator resourceOwnerValidator,
    ILogger<DiscoveryResponseGenerator> logger)
    : DiscoveryResponseGenerator(options, resourceStore, keys, extensionGrants, secretParsers, resourceOwnerValidator, logger)
{
    public override async Task<IReadOnlyCollection<JsonWebKey>> CreateJwkDocumentAsync(CancellationToken ct)
    {
        var webKeys = (await base.CreateJwkDocumentAsync(ct)).ToList();

        foreach (var info in await Keys.GetValidationKeysAsync(ct))
        {
            if (info.Key is MlDsaSecurityKey mlDsaKey)
            {
                webKeys.Add(new AkpJsonWebKey
                {
                    kty = JsonWebAlgorithmsKeyTypes.Akp, // "AKP"
                    use = "sig",
                    kid = mlDsaKey.KeyId,
                    alg = info.SigningAlgorithm,
                    pub = Base64UrlEncoder.Encode(mlDsaKey.MLDsa.ExportMLDsaPublicKey())
                });
            }
        }

        return webKeys;
    }
}

/// <summary>
/// Writes the JWKS using each key's runtime type, so the <c>pub</c> member of <see cref="AkpJsonWebKey"/> is kept.
/// IdentityServer's default writer serializes by declared type and would drop it.
/// </summary>
public sealed class PostQuantumJsonWebKeysHttpWriter : IHttpResponseWriter<JsonWebKeysResult>
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public Task WriteHttpResponse(JsonWebKeysResult result, HttpContext context)
    {
        if (result.MaxAge is >= 0)
        {
            context.Response.SetCache(result.MaxAge.Value, "Origin");
        }

        var json = JsonSerializer.Serialize(new { keys = result.WebKeys.Cast<object>().ToList() }, SerializerOptions);
        return context.Response.WriteJsonAsync(json, "application/json; charset=UTF-8");
    }
}
