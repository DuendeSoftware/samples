// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace SpacesAccountLockout;

public static class Policies
{
    public const string Admin = "Admin";

    /// <summary>
    /// Claim type carrying the per-space "is_admin" profile attribute into the
    /// signed-in user's cookie session (see Login.cshtml.cs). This is checked by the
    /// Admin policy rather than a fixed subject/username, so each space can have its
    /// own independent admin(s).
    /// </summary>
    public const string IsAdminClaimType = "is_admin";
}
