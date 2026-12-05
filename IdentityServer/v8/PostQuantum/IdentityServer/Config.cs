// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.Models;

namespace PostQuantum.IdentityServer;

public static class Config
{
    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new("pqc.api"),
        new("classic.api")
    ];

    /// <param name="postQuantumAlgorithm">
    /// The ML-DSA algorithm to sign access tokens for "pqc-api" with, or null when the platform doesn't support it.
    /// </param>
    public static IEnumerable<ApiResource> GetApiResources(string? postQuantumAlgorithm)
    {
        // An API that opts in to ML-DSA signed access tokens.
        var pqcApi = new ApiResource("pqc-api") { Scopes = { "pqc.api" } };
        if (postQuantumAlgorithm is not null)
        {
            pqcApi.AllowedAccessTokenSigningAlgorithms.Add(postQuantumAlgorithm);
        }

        // An API that keeps receiving classical (RS256) access tokens.
        var classicApi = new ApiResource("classic-api")
        {
            Scopes = { "classic.api" },
            AllowedAccessTokenSigningAlgorithms = { "RS256" }
        };

        return [pqcApi, classicApi];
    }

    public static IEnumerable<Client> Clients =>
    [
        new()
        {
            ClientId = "pqc.client",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "pqc.api", "classic.api" }
        }
    ];
}
