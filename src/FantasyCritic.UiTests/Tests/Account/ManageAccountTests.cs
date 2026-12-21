using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.Account;

/// <summary>
/// The Manage Account pages in the client: each saves through the Manage Account API, antiforgery header included, and
/// shows the server's answer.
/// </summary>
public sealed class ManageAccountTests : UiTestBase
{
    [Test]
    public async Task NavPillsLeadToEachPage()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account");
        var nav = page.GetByRole(AriaRole.Navigation, new() { Name = "Manage your account" });
        await Expect(Ui.Heading(page, "Profile")).ToBeVisibleAsync();

        await nav.GetByRole(AriaRole.Link, new() { Name = "General Settings" }).ClickAsync();
        await Expect(Ui.Heading(page, "Change General Settings")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/general-settings$"));

        await nav.GetByRole(AriaRole.Link, new() { Name = "Email" }).ClickAsync();
        await Expect(Ui.Heading(page, "Manage Email")).ToBeVisibleAsync();

        await nav.GetByRole(AriaRole.Link, new() { Name = "Password" }).ClickAsync();
        await Expect(Ui.Heading(page, "Change password")).ToBeVisibleAsync();
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "Password" })).ToHaveClassAsync(new Regex(@"\bactive\b"));

        // The sections that haven't moved yet still go to the Razor pages.
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "Two-factor authentication" })).ToHaveAttributeAsync("href", "/Account/Manage/TwoFactorAuthentication");
    }

    [Test]
    public async Task ChangingTheDisplayNameUpdatesTheTopNav()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account");
        var newName = $"N-{Guid.NewGuid():N}"[..14];
        await Expect(page.GetByLabel("Display Name")).ToHaveValueAsync(user.DisplayName);

        await page.GetByLabel("Display Name").FillAsync(newName);
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Expect(page.GetByText("Your profile has been updated")).ToBeVisibleAsync();
        await Expect(page.Locator(".user-text")).ToHaveTextAsync(newName);
    }

    [Test]
    public async Task GeneralAndEmailSettingsSave()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/general-settings");

        await page.GetByText("Show Decimal Points on League Page").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Change Settings" }).ClickAsync();
        await Expect(page.GetByText("Settings Updated.")).ToBeVisibleAsync();

        await page.GotoAsync("/manage-account/email");
        await Expect(page.GetByText(user.Email)).ToBeVisibleAsync();
        await page.GetByText("Public Bids").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Change email settings" }).ClickAsync();
        await Expect(page.GetByText("Email Settings Updated.")).ToBeVisibleAsync();

        await page.ReloadAsync();
        await Expect(page.GetByRole(AriaRole.Switch, new() { Name = "Public Bids" })).ToBeCheckedAsync();
        await page.GotoAsync("/manage-account/general-settings");
        await Expect(page.GetByRole(AriaRole.Switch, new() { Name = "Show Decimal Points on League Page" })).ToBeCheckedAsync();
    }

    [Test]
    public async Task ChangingTheEmailSendsAConfirmation()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/email");
        var changeEmail = page.GetByRole(AriaRole.Button, new() { Name = "Change email", Exact = true });

        await changeEmail.ClickAsync();
        await Expect(page.GetByText("Your email is unchanged.")).ToBeVisibleAsync();

        await page.GetByLabel("New email").FillAsync($"new-{user.Email}");
        await changeEmail.ClickAsync();
        await Expect(page.GetByText("Confirmation link to change email sent. Please check your email.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ChangingThePasswordShowsTheServersAnswer()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/password");
        const string newPassword = "AnotherUiTestPassword";

        await page.GetByLabel("Current password").FillAsync("NotTheRightPassword");
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync(newPassword);
        await page.GetByLabel("Confirm new password").FillAsync(newPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Update password" }).ClickAsync();
        await Expect(page.GetByText("Incorrect password.")).ToBeVisibleAsync();

        await page.GetByLabel("Current password").FillAsync(user.Password);
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync(newPassword);
        await page.GetByLabel("Confirm new password").FillAsync(newPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Update password" }).ClickAsync();
        await Expect(page.GetByText("Your password has been changed.")).ToBeVisibleAsync();
        await Expect(page.GetByText("Incorrect password.")).ToHaveCountAsync(0);
        await Expect(page.GetByLabel("Current password")).ToHaveValueAsync("");
    }
}
