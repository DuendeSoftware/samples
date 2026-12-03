// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.DataExtensions;

namespace SpacesAccountLockout.Services;

/// <summary>
/// Profile attributes used to implement account lockout, ported from the
/// UserManagement/AccountLockout sample. Lockout is modeled as application-owned
/// profile data (not built-in authenticator state), so it can be combined with any
/// authentication method.
///
/// Because storage is space-scoped, these attributes (like Seed.DemoUserAttributes.UserName)
/// must be registered on the user profile schema in every space, including Default.
/// See Program.cs's call to AddInMemoryDataExtensionSchemas.
/// </summary>
public static class AccountLockoutProfileAttributes
{
    public static readonly AttributeCode AccountLockedUntilCode = AttributeCode.Create("account_locked_until");
    public static readonly AttributeCode AccountLockedIndefinitelyCode = AttributeCode.Create("account_locked_indefinitely");

    public static readonly AttributeDefinition AccountLockedUntil = new()
    {
        Code = AccountLockedUntilCode,
        AttributeType = new ScalarAttributeType(ScalarDataType.DateTime),
        Description = AttributeDescription.Create("UTC expiry for a temporary full-account lockout."),
        DisplayName = AttributeDisplayName.Create("Account locked until"),
        IsQueryable = true,
        Tags = [ProfileAttributeTags.NotAClaim]
    };

    public static readonly AttributeDefinition AccountLockedIndefinitely = new()
    {
        Code = AccountLockedIndefinitelyCode,
        AttributeType = new ScalarAttributeType(ScalarDataType.Boolean),
        Description = AttributeDescription.Create("Whether the account is fully locked without an expiry."),
        DisplayName = AttributeDisplayName.Create("Account locked indefinitely"),
        IsQueryable = true,
        Tags = [ProfileAttributeTags.NotAClaim]
    };

    /// <summary>
    /// Admin flag. Kept as a simple per-space profile attribute (rather than a fixed
    /// username/subject check) so each space can have its own independent admin(s).
    /// </summary>
    public static readonly AttributeDefinition IsAdmin = new()
    {
        Code = AttributeCode.Create("is_admin"),
        AttributeType = new ScalarAttributeType(ScalarDataType.Boolean),
        Description = AttributeDescription.Create("Whether this user is an administrator in this space."),
        DisplayName = AttributeDisplayName.Create("Is admin"),
        IsQueryable = true
    };
}
