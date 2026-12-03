using System.Text.RegularExpressions;
using Microsoft.Playwright;
using SpacesAccountLockout.PlaywrightTests.Infrastructure;
using Xunit;

namespace SpacesAccountLockout.PlaywrightTests.Tests;

/// <summary>
/// End-to-end tests proving that account lockout, applied via the per-space admin
/// UI, is fully isolated per space: locking "example-user" in space1 has zero effect
/// on the independent "example-user" profile in space2 or Default.
/// </summary>
public class LockoutTests(SpacesAccountLockoutFixture fixture)
{
    private const string Password = "Pa$$Word123456789";
    private const string Space1Url = "https://space1.dev.localhost:5001";
    private const string Space2Url = "https://space2.dev.localhost:5001";

    [Fact]
    public async Task Locking_example_user_in_space1_does_not_affect_space2_or_default()
    {
        await using var traced = await BrowserContextFactory.CreateAsync();

        try
        {
            // (a) Admin in space1 locks example-user indefinitely.
            await using (var adminPage = await traced.Context.NewPageAsync())
            {
                await SignInAsync(adminPage, Space1Url, "admin", Password);
                await adminPage.ClickAsync("a:has-text('Admin: Users')");
                await ClickRowActionAsync(adminPage, "example-user", "Indefinite");
                await Assertions.Expect(adminPage.Locator(".admin-alert-success")).ToContainTextAsync("Locked indefinitely.");
                await SignOutAsync(adminPage);
            }

            // example-user sign-in in space1 is now rejected with a lockout message.
            await using (var lockedPage = await traced.Context.NewPageAsync())
            {
                await AttemptSignInAsync(lockedPage, Space1Url, "example-user", Password);
                await Assertions.Expect(lockedPage).ToHaveURLAsync(new Regex("/Account/Login"));
                await Assertions.Expect(lockedPage.Locator(".login-error")).ToContainTextAsync("This account is locked indefinitely.");
            }

            // (b) example-user in space2 is a completely separate profile and still signs in fine.
            await using (var space2Page = await traced.Context.NewPageAsync())
            {
                await SignInAsync(space2Page, Space2Url, "example-user", Password);
            }

            // (b) example-user in Default space also still signs in fine.
            await using (var defaultPage = await traced.Context.NewPageAsync())
            {
                await SignInAsync(defaultPage, fixture.BaseUrl, "example-user", Password);
            }

            // (c) Unlock in space1 restores sign-in.
            await using (var adminPage = await traced.Context.NewPageAsync())
            {
                await SignInAsync(adminPage, Space1Url, "admin", Password);
                await adminPage.ClickAsync("a:has-text('Admin: Users')");
                await ClickRowActionAsync(adminPage, "example-user", "Unlock");
                await Assertions.Expect(adminPage.Locator(".admin-alert-success")).ToContainTextAsync("Account unlocked.");
                await SignOutAsync(adminPage);
            }

            await using (var unlockedPage = await traced.Context.NewPageAsync())
            {
                await SignInAsync(unlockedPage, Space1Url, "example-user", Password);
            }
        }
        finally
        {
            // Ensure the test is order-independent even if an assertion above failed mid-way.
            await using var cleanupPage = await traced.Context.NewPageAsync();
            try
            {
                await SignInAsync(cleanupPage, Space1Url, "admin", Password);
                await cleanupPage.ClickAsync("a:has-text('Admin: Users')");
                await ClickRowActionAsync(cleanupPage, "example-user", "Unlock");
            }
            catch
            {
                // best-effort cleanup only
            }
        }
    }

    [Fact]
    public async Task Non_admin_cannot_access_admin_users_page()
    {
        await using var traced = await BrowserContextFactory.CreateAsync();
        var page = await traced.Context.NewPageAsync();

        // space1-user is a regular, non-admin user in space1.
        await SignInAsync(page, Space1Url, "space1-user", Password);

        // Use the context's API request (shares the signed-in cookie jar) rather
        // than page.GotoAsync, since headless Chromium's network stack surfaces
        // some non-2xx navigation responses as a generic net error instead of a
        // normal response we could inspect.
        var response = await traced.Context.APIRequest.GetAsync($"{Space1Url}/Admin/Users");

        // Either forbidden/redirected outright, or redirected to a page (e.g. login)
        // that does not render the admin users table - either way, the admin
        // content must never be returned to a non-admin user.
        var body = await response.TextAsync();
        Assert.DoesNotContain("admin-users-card", body);
    }

    [Fact]
    public async Task Admin_page_only_lists_users_of_its_own_space()
    {
        await using var traced = await BrowserContextFactory.CreateAsync();

        IReadOnlyList<string> space1Rows;
        IReadOnlyList<string> space2Rows;

        await using (var page = await traced.Context.NewPageAsync())
        {
            await SignInAsync(page, Space1Url, "admin", Password);
            await page.ClickAsync("a:has-text('Admin: Users')");
            await Assertions.Expect(page.Locator(".admin-users-card h2")).ToContainTextAsync("space1");
            space1Rows = await page.Locator(".users-table tbody tr td:nth-child(2)").AllTextContentsAsync();
            await SignOutAsync(page);
        }

        await using (var page = await traced.Context.NewPageAsync())
        {
            await SignInAsync(page, Space2Url, "admin", Password);
            await page.ClickAsync("a:has-text('Admin: Users')");
            await Assertions.Expect(page.Locator(".admin-users-card h2")).ToContainTextAsync("space2");
            space2Rows = await page.Locator(".users-table tbody tr td:nth-child(2)").AllTextContentsAsync();
            await SignOutAsync(page);
        }

        // space1's admin page lists space1-user (and example-user, admin) but never space2-user, and vice versa.
        Assert.Contains("space1-user", space1Rows);
        Assert.DoesNotContain("space2-user", space1Rows);

        Assert.Contains("space2-user", space2Rows);
        Assert.DoesNotContain("space1-user", space2Rows);
    }

    private static async Task SignInAsync(IPage page, string baseUrl, string username, string password)
    {
        await AttemptSignInAsync(page, baseUrl, username, password);
        await page.WaitForURLAsync(url => !url.Contains("/Account/Login"));
    }

    private static async Task AttemptSignInAsync(IPage page, string baseUrl, string username, string password)
    {
        await page.GotoAsync($"{baseUrl}/Account/Login");
        await page.FillAsync("[name=Username]", username);
        await page.FillAsync("[name=Password]", password);
        await page.ClickAsync("button[type=submit]");
        await page.WaitForLoadStateAsync();
    }

    private static async Task SignOutAsync(IPage page)
    {
        // The "Sign out" nav link is only rendered on the Index page, so navigate to
        // the logout confirmation page directly - this works from any page/space.
        var baseUrl = new Uri(page.Url).GetLeftPart(UriPartial.Authority);
        await page.GotoAsync($"{baseUrl}/Account/Logout");
        await page.ClickAsync("button:has-text('Yes, sign out')");
        await page.WaitForLoadStateAsync();
    }

    private static async Task ClickRowActionAsync(IPage page, string username, string actionButtonText)
    {
        var row = page.Locator("tr", new PageLocatorOptions { HasText = username });
        await row.Locator($"button:has-text('{actionButtonText}')").ClickAsync();
        await page.WaitForLoadStateAsync();
    }
}
