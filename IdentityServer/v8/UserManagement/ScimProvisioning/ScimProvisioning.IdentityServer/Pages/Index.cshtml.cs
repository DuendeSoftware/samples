// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Duende.IdentityServer.DataExtensions;
using Duende.IdentityServer.Models;
using Duende.UserManagement;
using Duende.UserManagement.Membership;
using Duende.UserManagement.Profiles;
using Duende.UserManagement.Scim;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ScimProvisioning.IdentityServer.Pages;

public sealed class IndexModel(IUserProfileAdmin profiles, IGroupAdmin groups, IMembershipAdmin membership, IUserAdmin userAdmin) : PageModel
{
    public List<UserRow> Users { get; } = [];
    public List<GroupRow> Groups { get; } = [];

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        var users = await profiles.QueryAsync(new QueryRequest<UserProfileFilter, UserProfileSortField>(), ct);
        // In 8.1, whether a user is active belongs to the user, not to the profile, so QueryAsync
        // doesn't return it. This sample reads it per user; a real admin page with many users
        // should filter with UserProfileFilter.Active instead of looking each one up.
        foreach (var profile in users.Results)
        {
            Users.Add(new UserRow(profile.SubjectId.ToString(),
                Read(profile, DefaultScimUserSchema.UserName.Code),
                Read(profile, DefaultScimUserSchema.DisplayName.Code),
                (await userAdmin.TryGetIsActiveAsync(profile.SubjectId, ct) ?? false).ToString().ToLowerInvariant()));
        }

        var result = await groups.QueryAsync(new QueryRequest<GroupFilter, GroupSortField>(), ct);
        foreach (var group in result.Results)
        {
            var members = await membership.GetMembersInGroupAsync(group.Id, null, ct);
            Groups.Add(new GroupRow(group.Id.ToString(), group.Name.ToString(),
                string.Join(", ", members.Results.Select(member => member.SubjectId))));
        }
    }

    private static string Read(UserProfile profile, AttributeCode code) =>
        profile.Attributes.TryGetValue(code, out var value) ? value.UntypedValue?.ToString() ?? "" : "";

    public sealed record UserRow(string Id, string UserName, string DisplayName, string Active);
    public sealed record GroupRow(string Id, string Name, string Members);
}
