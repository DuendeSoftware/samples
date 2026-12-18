// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer;
using Duende.IdentityServer.Models;

namespace PostQuantum.IdentityServer;

public static class Config
{
    public static IEnumerable<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile()
    ];

    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new("pqc.api"),
        new("classic.api")
    ];

    /// <param name="postQuantumAlgorithm">
    /// The ML-DSA algorithm to sign access tokens for "pqc-api" with.
    /// </param>
    public static IEnumerable<ApiResource> GetApiResources(string postQuantumAlgorithm)
    {
        // An API that opts in to ML-DSA signed access tokens.
        var pqcApi = new ApiResource("pqc-api")
        {
            Scopes = { "pqc.api" },
            AllowedAccessTokenSigningAlgorithms = { postQuantumAlgorithm }
        };

        // An API that keeps receiving classical (RS256) access tokens.
        var classicApi = new ApiResource("classic-api")
        {
            Scopes = { "classic.api" },
            AllowedAccessTokenSigningAlgorithms = { "RS256" }
        };

        return [pqcApi, classicApi];
    }

    public static IEnumerable<Client> GetClients(string postQuantumAlgorithm) =>
    [
        new()
        {
            ClientId = "pqc.client",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "pqc.api", "classic.api" }
        },
        new()
        {
            ClientId = "pqc.web",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.Code,
            RedirectUris =
            {
                "https://localhost:5002/signin-oidc",
                "http://localhost:5002/signin-oidc"
            },
            PostLogoutRedirectUris =
            {
                "https://localhost:5002/signout-callback-oidc",
                "http://localhost:5002/signout-callback-oidc"
            },
            AllowedScopes =
            {
                IdentityServerConstants.StandardScopes.OpenId,
                IdentityServerConstants.StandardScopes.Profile,
                "pqc.api"
            },
            AllowedIdentityTokenSigningAlgorithms = { postQuantumAlgorithm }
        }
    ];
}
