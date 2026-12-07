// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.ComponentModel.DataAnnotations;
using Duende.UserManagement;
using Duende.UserManagement.Authentication;
using Duende.UserManagement.Authentication.Otp;
using Duende.UserManagement.Profiles;
using Duende.UserManagement.Scim;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ScimProvisioning.IdentityServer.Pages.Account;

public sealed class LoginModel(
    IUserProfileAdmin profiles,
    IUserAuthenticatorsAdmin authenticators,
    IOtpSender sender,
    OtpCookie cookie) : PageModel
{
    [BindProperty, Required, EmailAddress]
    public string Email { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        cookie.Clear();
        var ct = HttpContext.RequestAborted;
        var profile = await FindProvisionedProfileAsync(Email, ct);
        if (profile is null)
        {
            ModelState.AddModelError("", "Provision this userName from the Directory before signing in.");
            return Page();
        }

        var address = new OtpAddress(OtpChannel.Email, EmailAddress.Create(Email));
        var registered = await authenticators.TryGetAsync(profile.SubjectId, ct)
            ?? await authenticators.TryAddAsync(profile.SubjectId, [address], [], ct);
        if (registered is null || !registered.OtpAddresses.Contains(address))
        {
            ModelState.AddModelError("", "The OTP address could not be attached to this provisioned subject. Check for conflicting authenticator registrations.");
            return Page();
        }

        var result = await sender.TrySendOtpAsync(address, ct);
        if (result is not SendOtpResult.Sent sent)
        {
            ModelState.AddModelError("", result is SendOtpResult.Blocked
                ? "OTP requests are temporarily throttled. Try again later."
                : "The code could not be sent. Check Mailpit and the SMTP configuration.");
            return Page();
        }

        cookie.Write(new OtpCookie.State(sent.Token.ToString(), Email, profile.SubjectId.ToString()), sent.ExpiresAtUtc);
        return RedirectToPage("VerifyOtp");
    }

    private async Task<UserProfile?> FindProvisionedProfileAsync(string userName, CancellationToken ct) =>
        (await profiles.GetByAttributeAsync(DefaultScimUserSchema.UserName.Code, userName, ct)).Item;
}
