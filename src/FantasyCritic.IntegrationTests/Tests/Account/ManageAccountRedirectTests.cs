using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Account;

/// <summary>
/// The old Razor Manage Account URLs, still in old emails, Discord replies and bookmarks, redirect for good to the
/// client's pages, signed in or not.
/// </summary>
[TestFixture]
public class ManageAccountRedirectTests : IntegrationTestBase
{
    [TestCase("/Account/Manage", "/manage-account")]
    [TestCase("/Account/Manage/", "/manage-account")]
    [TestCase("/Account/Manage/Index", "/manage-account")]
    [TestCase("/Account/Manage/GeneralSettings", "/manage-account/general-settings")]
    [TestCase("/Account/Manage/Email", "/manage-account/email")]
    [TestCase("/account/manage/email", "/manage-account/email")]
    [TestCase("/Account/Manage/ChangePassword", "/manage-account/password")]
    [TestCase("/Account/Manage/SetPassword", "/manage-account/password")]
    [TestCase("/Account/Manage/ExternalLogins", "/manage-account/external-logins")]
    [TestCase("/Account/Manage/TwoFactorAuthentication", "/manage-account/two-factor-authentication")]
    [TestCase("/Account/Manage/EnableAuthenticator", "/manage-account/enable-authenticator")]
    [TestCase("/Account/Manage/Disable2fa", "/manage-account/disable-2fa")]
    [TestCase("/Account/Manage/ResetAuthenticator", "/manage-account/reset-authenticator")]
    [TestCase("/Account/Manage/GenerateRecoveryCodes", "/manage-account/generate-recovery-codes")]
    [TestCase("/Account/Manage/ShowRecoveryCodes", "/manage-account/two-factor-authentication")]
    [TestCase("/Account/Manage/SupportTicket", "/manage-account/support-ticket")]
    [TestCase("/Account/Manage/DeletePersonalData", "/manage-account/delete-account")]
    [TestCase("/Account/Manage/NoSuchPage", "/manage-account")]
    [TestCase("/Account/Manage/Email?returnUrl=//evil.example.com", "/manage-account/email")]
    public async Task OldUrl_RedirectsPermanentlyToTheClientPage(string oldUrl, string expectedLocation)
    {
        using var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(oldUrl);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.MovedPermanently));
            Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo(expectedLocation));
        }
    }

    [Test]
    public async Task OtherAccountPages_AreStillTheServers()
    {
        using var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/Account/Login");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
