using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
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

        // A section's pill stays current on the pages reached from it.
        var twoFactor = nav.GetByRole(AriaRole.Link, new() { Name = "Two-Factor Authentication" });
        await twoFactor.ClickAsync();
        await Expect(Ui.Heading(page, "Two-factor authentication (2FA)")).ToBeVisibleAsync();
        await Ui.LinkButton(page, "Add Authenticator App").ClickAsync();
        await Expect(Ui.Heading(page, "Configure authenticator app")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/enable-authenticator$"));
        await Expect(twoFactor).ToHaveClassAsync(new Regex(@"\bactive\b"));
        await Expect(twoFactor).ToHaveAttributeAsync("aria-current", "page");
        await Expect(nav.GetByRole(AriaRole.Link, new() { Name = "Password" })).Not.ToHaveClassAsync(new Regex(@"\bactive\b"));

        await nav.GetByRole(AriaRole.Link, new() { Name = "Support Ticket" }).ClickAsync();
        await Expect(Ui.Heading(page, "Support Ticket")).ToBeVisibleAsync();
        await nav.GetByRole(AriaRole.Link, new() { Name = "Delete Account" }).ClickAsync();
        await Expect(Ui.Heading(page, "Delete Personal Data")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/delete-account$"));
    }

    [Test]
    public async Task TheTopNavAndOldUrlsLeadHere()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/about");

        await page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Button, new() { Name = user.DisplayName }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Manage Account" }).ClickAsync();
        await Expect(Ui.Heading(page, "Profile")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account$"));

        await page.GotoAsync("/Account/Manage/Email");
        await Expect(Ui.Heading(page, "Manage Email")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/email$"));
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
        // The top nav's user menu is a button named for the user
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = newName, Exact = true })).ToBeVisibleAsync();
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
        await page.GetByRole(AriaRole.Button, new() { Name = "Change Email Settings" }).ClickAsync();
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
        var changeEmail = page.GetByRole(AriaRole.Button, new() { Name = "Change Email", Exact = true });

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
        await page.GetByRole(AriaRole.Button, new() { Name = "Update Password" }).ClickAsync();
        await Expect(page.GetByText("Incorrect password.")).ToBeVisibleAsync();

        await page.GetByLabel("Current password").FillAsync(user.Password);
        await page.GetByLabel("New password", new() { Exact = true }).FillAsync(newPassword);
        await page.GetByLabel("Confirm new password").FillAsync(newPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Update Password" }).ClickAsync();
        await Expect(page.GetByText("Your password has been changed.")).ToBeVisibleAsync();
        await Expect(page.GetByText("Incorrect password.")).ToHaveCountAsync(0);
        await Expect(page.GetByLabel("Current password")).ToHaveValueAsync("");
    }

    [Test]
    public async Task TurningOnTwoFactorShowsRecoveryCodesOnce()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/two-factor-authentication");
        await Ui.LinkButton(page, "Add Authenticator App").ClickAsync();
        var sharedKey = await page.Locator("kbd").InnerTextAsync();
        await Expect(page.Locator("svg.qr-code")).ToBeVisibleAsync();

        await page.GetByLabel("Verification Code").FillAsync("000000");
        await page.GetByRole(AriaRole.Button, new() { Name = "Verify" }).ClickAsync();
        await Expect(page.GetByText("Verification code is invalid.")).ToBeVisibleAsync();

        await page.GetByLabel("Verification Code").FillAsync(Totp.CurrentCode(sharedKey));
        await page.GetByRole(AriaRole.Button, new() { Name = "Verify" }).ClickAsync();
        await Expect(page.GetByText("Your authenticator app has been verified.")).ToBeVisibleAsync();
        await Expect(Ui.Heading(page, "Recovery codes")).ToBeVisibleAsync();
        await Expect(page.Locator("code")).ToHaveCountAsync(10);

        // Once 2FA is on, its page offers new codes and turning it off.
        await page.GotoAsync("/manage-account/two-factor-authentication");
        await Ui.LinkButton(page, "Reset Recovery Codes").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Generate Recovery Codes" }).ClickAsync();
        await Expect(page.GetByText("You have generated new recovery codes.")).ToBeVisibleAsync();
        await Expect(page.Locator("code")).ToHaveCountAsync(10);

        await page.GotoAsync("/manage-account/two-factor-authentication");
        await Ui.LinkButton(page, "Disable 2FA").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Disable 2FA" }).ClickAsync();
        await Expect(page.GetByText("2fa has been disabled. You can reenable 2fa when you setup an authenticator app")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/two-factor-authentication$"));
        await Expect(Ui.Heading(page, "Recovery codes")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task DisablingTwoFactorWhenItIsOffGoesToTwoFactor()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/disable-2fa");

        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/two-factor-authentication$"));
        await Expect(Ui.Heading(page, "Two-factor authentication (2FA)")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Disable 2FA" })).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ResettingTheAuthenticatorGoesOnToSettingItUp()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/enable-authenticator");
        var firstKey = await page.Locator("kbd").InnerTextAsync();

        await page.GotoAsync("/manage-account/reset-authenticator");
        await page.GetByRole(AriaRole.Button, new() { Name = "Reset Authenticator Key" }).ClickAsync();

        await Expect(page.GetByText("Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/enable-authenticator$"));
        await Expect(page.Locator("kbd")).Not.ToHaveTextAsync(firstKey);
    }

    [Test]
    public async Task ExternalLoginsShowsHowTheLinkWent()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/external-logins?outcome=not-added");
        await Expect(page.GetByText("The external login was not added. External logins can only be associated with one account.")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/manage-account/external-logins$"));

        await page.GotoAsync("/manage-account/external-logins?outcome=failed&provider=Discord");
        await Expect(page.GetByText("Error: Linking your Discord account was cancelled or could not be completed. Please try again.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ASupportTicketCanBeOpenedEditedAndClosed()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/support-ticket");
        var issue = page.GetByLabel("What do you need help with?");

        await issue.FillAsync("Too short");
        await page.GetByRole(AriaRole.Button, new() { Name = "Open Support Ticket" }).ClickAsync();
        await Expect(page.GetByText("Please enter at least 10 characters describing your issue.")).ToBeVisibleAsync();

        await issue.FillAsync("My league page will not load.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Open Support Ticket" }).ClickAsync();
        await Expect(page.GetByText("Your support ticket was created. Use the verification code below when you contact support.")).ToBeVisibleAsync();
        await Expect(page.GetByText("Support verification code:")).ToBeVisibleAsync();
        await Expect(issue).ToHaveValueAsync("My league page will not load.");

        await issue.FillAsync("My league page will not load on my phone.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Update Issue" }).ClickAsync();
        await Expect(page.GetByText("Your support ticket issue was updated.")).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Close Support Ticket" }).ClickAsync();
        await Expect(page.GetByText("Your support ticket has been closed.")).ToBeVisibleAsync();
        await Expect(Ui.Heading(page, "Resolved tickets")).ToBeVisibleAsync();
        await Expect(page.GetByText("My league page will not load on my phone.")).ToBeVisibleAsync();
        await Expect(page.GetByText("Closed by user.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Open Support Ticket" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task DeletingTheAccountNeedsThePasswordThenSignsOut()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/manage-account/delete-account");

        await page.GetByLabel("Password").FillAsync("NotTheRightPassword");
        await page.GetByRole(AriaRole.Button, new() { Name = "Delete My Account" }).ClickAsync();
        await Expect(page.GetByText("Incorrect password.")).ToBeVisibleAsync();

        await page.GetByLabel("Password").FillAsync(user.Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Delete My Account" }).ClickAsync();
        await Expect(Ui.LinkButton(page, "Log In")).ToBeVisibleAsync();
        await Expect(page).Not.ToHaveURLAsync(new Regex("manage-account"));
    }
}
