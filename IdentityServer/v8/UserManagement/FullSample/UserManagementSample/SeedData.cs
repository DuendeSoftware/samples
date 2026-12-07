// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.DataExtensions;
using Duende.IdentityServer.Models;
using Duende.UserManagement.Authentication;
using Duende.UserManagement.Authentication.Otp;
using Duende.UserManagement.Authentication.Passwords;
using Duende.UserManagement.Import;
using Duende.UserManagement.Profiles;
using Duende.UserManagement;

namespace UserManagementSample;

internal static class SeedData
{
    private const string BobEmail = "bob@duendesoftware.com";
    private const string AliceEmail = "alice@duendesoftware.com";
    private const string AlicePassword = "BadPassword123!#";

    private static readonly AttributeCode EmailCode = OidcStandardAttributes.Email.Code;
    private static readonly AttributeCode NameCode = OidcStandardAttributes.Name.Code;
    private static readonly AttributeCode WebsiteCode = OidcStandardAttributes.Website.Code;
    private static readonly AttributeCode LocationCode = AttributeCode.Create("location");

    private static readonly AttributeDefinition LocationAttribute = new()
    {
        Code = LocationCode,
        AttributeType = new ScalarAttributeType(ScalarDataType.String),
        Description = AttributeDescription.Create("The user's location.")
    };

    public static void EnsureSeedData(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();
    }

    private static async Task SeedAsync(IServiceProvider services)
    {


        var profileAdmin = services.GetRequiredService<IUserProfileAdmin>();
        var schemaAdmin = services.GetRequiredService<ISchemaAdmin>();
        var authenticatorsAdmin = services.GetRequiredService<IUserAuthenticatorsAdmin>();
        var importer = services.GetRequiredService<IUserImporter>();

        // Get the built-in passowrd algorighm.
        // todo: replace with PasswordHashAlgorithms.Preferred
        var passwordHashAlgorithm = services.GetServices<IPasswordHashAlgorithm>().First();

        // Ensure required attribute definitions exist in the schema
        await EnsureAttributeAsync(schemaAdmin, OidcStandardAttributes.Email with
        {
            IsUnique = true
        });
        await EnsureAttributeAsync(schemaAdmin, OidcStandardAttributes.Name);
        await EnsureAttributeAsync(schemaAdmin, OidcStandardAttributes.Website);
        await EnsureAttributeAsync(schemaAdmin, LocationAttribute);

        await SeedBobAsync(profileAdmin, authenticatorsAdmin);
        await SeedAliceAsync(profileAdmin, importer, passwordHashAlgorithm);

        var allProfiles = await profileAdmin.QueryAsync(new QueryRequest<UserProfileFilter, UserProfileSortField>(), default);
        var allAuthenticators = await authenticatorsAdmin.QueryAsync(QueryRequest.Empty, default);
        Console.WriteLine($"Seeded {allProfiles.Results.Count} user profiles and {allAuthenticators.Results.Count} authenticators.");

    }

    private static async Task SeedBobAsync(
        IUserProfileAdmin profileAdmin,
        IUserAuthenticatorsAdmin authenticatorsAdmin)
    {
        // Idempotency check — skip if Bob already exists
        var existing = await profileAdmin.GetByAttributeAsync(EmailCode, BobEmail, default);
        if (existing.Found)
        {
            return;
        }

        var schema = await profileAdmin.GetSchemaAsync(default);
        var attributes = new AttributeValueCollection(schema);

        attributes.Set(EmailCode, BobEmail);
        attributes.Set(NameCode, "Bob Smith");
        attributes.Set(LocationCode, "somewhere");

        var profile = await profileAdmin.CreateAsync(UserSubjectId.New(), attributes, default);
        if (!profile.IsSuccess)
        {
            throw new InvalidOperationException("Failed to create Bob's user profile.");
        }

        var otpAddress = new OtpAddress(OtpChannel.Email, EmailAddress.Create(BobEmail));
        await authenticatorsAdmin.TryAddAsync(profile.Id, [otpAddress], [], default);
    }

    private static async Task SeedAliceAsync(
        IUserProfileAdmin profileAdmin,
        IUserImporter importer,
        IPasswordHashAlgorithm passwordHashAlgorithm)
    {

        // Idempotency check — skip if Alice already exists
        var existing = await profileAdmin.GetByAttributeAsync(EmailCode, AliceEmail, default);
        if (existing.Found)
        {
            return;
        }

        var schema = await profileAdmin.GetSchemaAsync(default);
        var attributes = new AttributeValueCollection(schema);

        attributes.Set(EmailCode, AliceEmail);
        attributes.Set(NameCode, "Alice Smith");
        attributes.Set(WebsiteCode, "http://alice.example");

        var hashedPassword = passwordHashAlgorithm.Hash(AlicePassword);
        var record = new UserImportRecord
        {
            SubjectId = UserSubjectId.New(),
            ProfileAttributes = attributes.Validate(),
            Authenticators = new AuthenticatorImport
            {
                Password = new PasswordImport(hashedPassword)
            }
        };

        var result = await importer.ImportAsync([record], default);
        if (result.FailedCount > 0)
        {
            throw new InvalidOperationException("Failed to create Alice's user profile.");
        }
    }

    private static async Task EnsureAttributeAsync(ISchemaAdmin schemaAdmin, AttributeDefinition definition)
    {
        var schemaId = SchemaId.UserProfile;
        var existing = await schemaAdmin.GetAsync(schemaId, default);
        if (!existing.Found)
        {
            await schemaAdmin.CreateAsync(new SchemaConfiguration { SchemaId = schemaId, AttributeDefinitions = [definition] }, default);
            return;
        }

        if (existing.Item.AttributeDefinitions.All(candidate => candidate.Code != definition.Code))
        {
            existing.Item.AttributeDefinitions.Add(definition);
            await schemaAdmin.UpdateAsync(schemaId, existing.Item, existing.Version, default);
        }
    }
}
