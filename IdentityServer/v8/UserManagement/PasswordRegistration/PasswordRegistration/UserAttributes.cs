// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.DataExtensions;
using Duende.UserManagement.Profiles;

namespace PasswordRegistration;

internal static class UserAttributes
{
    /// <summary>
    /// The attribute to track a unique email for a user
    /// Only one entry of the email is allowed in the system (IsUnique = true)
    /// This also allows tying the sign-in to the email, to allow email/password sign-in
    /// </summary>
    internal static readonly AttributeDefinition Email = new()
    {
        IsUnique = true,
        Code = AttributeCode.Create("email"),
        AttributeType = new ScalarAttributeType(ScalarDataType.String),
        Description = AttributeDescription.Create("End-User primary e-mail address.")
    };

    internal static readonly AttributeDefinition Name = new()
    {
        Code = "name",
        AttributeType = new ScalarAttributeType(ScalarDataType.String),
        Description = "Your full name in displayable form including all name parts, titles and suffixes, ordered according to your locale and preferences."
    };

    internal static readonly AttributeDefinition FavoriteDinosaur = new()
    {
        Code = "favorite_dinosaur",
        AttributeType = new ScalarAttributeType(ScalarDataType.String),
        Description = "Your favorite dinosaur. This is used for fun and personalization purposes."
    };

    internal static async Task BootstrapAsync(this ISchemaAdmin admin, CancellationToken ct)
    {
        var schemaId = SchemaId.UserProfile;
        var existing = await admin.GetAsync(schemaId, ct);
        if (!existing.Found)
        {
            var created = await admin.CreateAsync(
                new SchemaConfiguration { SchemaId = schemaId, AttributeDefinitions = [Name, FavoriteDinosaur, Email] }, ct);
            if (!created.IsSuccess)
            {
                throw new InvalidOperationException("Could not create the user profile schema.");
            }

            return;
        }

        var configuration = existing.Item;
        var missing = new[] { Name, FavoriteDinosaur, Email }
            .Where(definition => configuration.AttributeDefinitions.All(candidate => candidate.Code != definition.Code))
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        foreach (var definition in missing)
        {
            configuration.AttributeDefinitions.Add(definition);
        }

        var updated = await admin.UpdateAsync(schemaId, configuration, existing.Version, ct);
        if (!updated.IsSuccess)
        {
            throw new InvalidOperationException("Could not add user schema attributes.");
        }
    }
}
