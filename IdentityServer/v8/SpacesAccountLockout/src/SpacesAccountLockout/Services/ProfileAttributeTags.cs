// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace SpacesAccountLockout.Services;

/// <summary>
/// Tags that can be put on a profile <see cref="Duende.IdentityServer.DataExtensions.AttributeDefinition"/>
/// to describe how the application treats that attribute.
/// </summary>
public static class ProfileAttributeTags
{
    /// <summary>
    /// The attribute is internal state and must not be copied into the user's claims at sign-in.
    /// </summary>
    public const string NotAClaim = "not-a-claim";
}
