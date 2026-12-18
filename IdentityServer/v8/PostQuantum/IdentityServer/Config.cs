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

    // Sample-only ML-DSA-65 public JWK (RFC 9964 "AKP" key) used to validate private_key_jwt
    // client assertions from Client and WebClient. Never reuse a sample key in production.
    private const string ClientPublicJwk = """
        {
            "kty": "AKP",
            "alg": "ML-DSA-65",
            "kid": "pqc-sample-client-key",
            "pub": "sOrXgK8nt_l0UyzYW_P4YBC1cYJsn6uogYOuJ7l0YwkmnTWTxwAaN1W0HT60K3rrFyyze_0hnIfyP9frre7aemAjmskGTCjLgPPNlQgamgKejoizYjGTAXgiVBSJL_llQF91SY-yzBse6yHVLVBgLaHtLuw8Bg_wnzK4DQZ0LuT0mAtBlRTGaAXzcuAh5x_f_-dUptWdEdMuSVipsJ2UCz9yKZvGlIngPdc8uPYPMuT3Eq5GD-qC_pKKCqvSUYF7W3Q2JWq0hsxq0ong7bkXvx4FHzCjkVyHhxQPpW8m8iW-djxXzD9BpKn7tplXcw0I5VkY5lFrC8BAe9ji9ujHpaqcQbF-oBGM7_9_c65hASWaO8vwP97z0Fy73cLMcVg_dULLVpph4xFCinOzFh-q-88ZX0Tlxn3kgXUrBBhIyZtw_EEmF0BSVNGkzxc_Pfc4t2WCg1BZNz4-xetzaxBzRbqP2w_GgIcmuvmPm871LPRnP-_yTxU7wFFGb49CQglRPRQTWamuZTF0ZNKkG_c9nagbkLYLEYGroqKLC2ZZYKolHSTCI1iXr_QQILDx5-gpDYzmB3qt4h5eN2UO9s8nCgRP-E84KSz7JGaxhKyPa4czhKswOt26gMP0Lo2E7bAW-UhmSK29sA-yeRYYaXXM_6QKcRI9eYTpenDI00NjaIacgJvJb1nGwDaAm0BR0WPpeCbpT-NJ1cL2z1VEWdrQzkBNQFKIeJaJexlWIZBmHlFvTyg8ObqQMPV4WF0__cyaKOV2JbaCx4NRUZQL9xNmFHeds0IU6xeTuFRMgRK4bnzHuIOQnUDWJik2xi0AK7ZC0RY5J5XlC4oWA-ARDY0EbooFrx65DLbTCKLT_WueIn8K4vS97jHSfS8MYGms-iGqT6VsHdYEoQaRA_bMgG33KwwxMvzUohOzcuQ8Q2uPsUMrDWSCesq_7u4FzOEqJuFU1svD1--W1uVmJaEK-2UKMZOUufY6C0ZbzllL06rJeHOHO6Gnjyd8AApqCBGSndOX4HmgCtCtRRTR2cq4epCQbcsR9b5DQ2CVm7PNxmnhFE4hZS5GXHejBFp0IbJoc_vUiZHbTUtm-wW8LzD91zCHQMJqHyUlY6t9s04QIqhpwV3A8bUXCc_TTkwdiTJljKCs4OwmIkd2YaAV65REtvRmsfNiyREnEOZtBoHLr8_38XeODkFpBqddUYg_YtTA2xmQ5IezymvlJqWa1KmWoK4nXPlUPSmZ2qbOvDFT9ZZ2Qu-M1QKiJO_qUHrG9Ym4sEtCJjxUs8ch6_GxEsi5H5KGXI8e9pY2S0NTjWOJP1QCkYMoFt1oJ9c32C3dhbZjf1ERYlWUxTH90xbMQflUGzTFEWTSENPZii6ZMCRM66sSrDUuTew1OR_H6d9T3KTVoXO1tb68fyyRzqtgXWComBuVgANRJ51BnmS42xsqcwrGHpvWDaEVIRWrLr7ZGhnV-WXNIWd9ip-42WYHV1py-1THwdqbScasguL5Zgo0wVRUd589cTBGkx6dwNQsqgPvK0RhWsVIYOwV4GjzD3ChUPCekCZhxT3CuJvPSsv5RlKfRCe0MCVmHOoQug8dnAtV_my9migRjCxDViL_VQcOGU4cfX4iiJCFQCUnAwBtITzVGDsiaKOtVEzYpOuOGl3eruTY8oJu5dJtE8hiViMcmjllyI6iSU7yUY77hzkHvBIOpaWmwyN-jvxtGTeDOz7ZDv_VFH_Glc9H-5RJNEv3JcHrJInRw7CApiwSMB3gj94XRvR--4yq4-Sq3KuYyCtZnSP1TUkUOju7Nzbxv4A6PM8EbulaSMbR8I2otBW9HySEKhCv_oxQID8tT6jiKPsomqAbyx3HyvhiKE5iIALKDTBmvSrPn6_BJe0iuQ059_NMp3c5LK0TWHkLimF3OBujhC0soBAUTlijGkCHjmg2wMRGtx4eRTWYiVJdzlEd1Bdiw43p0Ms6Bd6_bcnMNWH4Kn4S_f8dS9AIKAl11kovd1m5WfEQkPAtHyay_Y-dHNGbAKgHeHz_PRBTnGs38eey-Xph5J4jR3OzzgyUm3BOFbs90RpDpQZnMamDcxmzG506TwP4EIw8k7PgwnX-r8URcqYRrs-QXLn44Q2WTQXOjZsQEBGyYcScQLViPyL4p5RbuAjrPPzrpwL5NKqebUgpGouGrQ-dlzYALQTUtslvOx25o50NgtnY-VaZ1DdEPzIl7GWRPy_CyVhbL2nawQL0GVnu7H__W28M1SOPhFgBNwo-F3t4z2s3QuApQQAL_Bmdxip57ZpB4ZzSddwqqQeaUScuxaEPtPM78aDDNbnf97Yxm4DMpTu5ydgNylCr3lp3wAEFFbXuEEL833yZUDLpReDN5XQbc_NZymBvOVQ3BOxtX8L6GBUynXWr1FRSr1Gy61H1EDttr2_qDvsM7Dzi-Gdfkqz9dqPREM3WgJUTs3aU9qaX3i7-8E0BEoqN1IvNkMHiHQoobtYSwhzmb28ohLcb0_iWNigFSx7YJsvMGVvnLRtq7xpTHqRVfdku4ndMPIpJArUyJMIgE6-6nh8frIO1ehw1GTXvVpyDYaTfNNZCOchlUvV18a102Qzei-KpPsE"
        }
        """;

    public static IEnumerable<Client> GetClients(string postQuantumAlgorithm) =>
    [
        new()
        {
            ClientId = "pqc.client",
            ClientSecrets =
            {
                new Secret
                {
                    Type = IdentityServerConstants.SecretTypes.JsonWebKey,
                    Value = ClientPublicJwk
                }
            },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "pqc.api", "classic.api" }
        },
        new()
        {
            ClientId = "pqc.web",
            ClientSecrets =
            {
                new Secret
                {
                    Type = IdentityServerConstants.SecretTypes.JsonWebKey,
                    Value = ClientPublicJwk
                }
            },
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
            AllowOfflineAccess = true,
            AllowedIdentityTokenSigningAlgorithms = { postQuantumAlgorithm }
        }
    ];
}
