using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Account;

/// <summary>
/// The Manage Account API: its antiforgery check, that each action changes only the signed-in user's account, and the
/// rules the Razor pages it replaces enforced.
/// </summary>
[TestFixture]
public class AccountManageTests : IntegrationTestBase
{
    private const int BadRequest = 400;

    [Test]
    public async Task Post_WithoutAntiforgeryToken_IsRejectedAndChangesNothing()
    {
        using var session = await NewSignedInSession(withAntiforgery: false);

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.UpdateGeneralSettingsAsync(new UpdateGeneralSettingsRequest { ShowDecimalPoints = true }));
        Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));

        var settings = await session.AccountManage.SettingsAsync();
        Assert.That(settings.ShowDecimalPoints, Is.False, "A request without a token must not change the account.");
    }

    [Test]
    public async Task Post_WithAnotherUsersAntiforgeryToken_IsRejected()
    {
        using var victim = await NewSignedInSession(withAntiforgery: false);
        using var attacker = await NewSignedInSession(withAntiforgery: false);
        var attackersToken = await attacker.AccountManage.AntiforgeryTokenAsync();

        victim.SetAntiforgeryHeader(attackersToken.RequestToken);

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            victim.AccountManage.UpdateGeneralSettingsAsync(new UpdateGeneralSettingsRequest { ShowDecimalPoints = true }));
        Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));
    }

    [Test]
    public async Task Settings_DescribeTheSignedInUser()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        await session.LoginAsync(email, password);

        var settings = await session.AccountManage.SettingsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.DisplayName, Is.EqualTo(displayName));
            Assert.That(settings.Email, Is.EqualTo(email));
            Assert.That(settings.EmailConfirmed, Is.True);
            Assert.That(settings.HasPassword, Is.True);
            Assert.That(settings.ShowDecimalPoints, Is.False);
        }
    }

    [Test]
    public async Task UpdateProfile_ChangesTheDisplayName_ForTheRestOfTheApiToo()
    {
        using var session = await NewSignedInSession();
        // Read once first, so the session holds its cached copy of the user that the change must clear.
        await session.Account.CurrentUserAsync();
        var newName = NewUser().displayName;

        await session.AccountManage.UpdateProfileAsync(new UpdateProfileRequest { DisplayName = newName });

        var currentUser = await session.Account.CurrentUserAsync();
        Assert.That(currentUser.DisplayName, Is.EqualTo(newName));
    }

    [Test]
    public async Task UpdateGeneralSettings_ChangesShowDecimalPoints_ForTheRestOfTheApiToo()
    {
        using var session = await NewSignedInSession();
        await session.Account.CurrentUserAsync();

        await session.AccountManage.UpdateGeneralSettingsAsync(new UpdateGeneralSettingsRequest { ShowDecimalPoints = true });

        var currentUser = await session.Account.CurrentUserAsync();
        Assert.That(currentUser.ShowDecimalPoints, Is.True);
    }

    [Test]
    public async Task UpdateEmailSettings_ChangesPublicBidEmails()
    {
        using var session = await NewSignedInSession();

        await session.AccountManage.UpdateEmailSettingsAsync(new UpdateEmailSettingsRequest { SendPublicBidEmails = true });
        var turnedOn = await session.AccountManage.SettingsAsync();
        await session.AccountManage.UpdateEmailSettingsAsync(new UpdateEmailSettingsRequest { SendPublicBidEmails = false });
        var turnedOff = await session.AccountManage.SettingsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(turnedOn.SendPublicBidEmails, Is.True);
            Assert.That(turnedOff.SendPublicBidEmails, Is.False);
        }
    }

    [Test]
    public async Task ChangeEmail_SendsAConfirmationOnlyForANewAddress_AndLeavesTheAddressUntilItIsFollowed()
    {
        using var session = await NewSignedInSession();
        var settings = await session.AccountManage.SettingsAsync();

        var unchanged = await session.AccountManage.ChangeEmailAsync(new ChangeEmailRequest { NewEmail = settings.Email });
        var changed = await session.AccountManage.ChangeEmailAsync(new ChangeEmailRequest { NewEmail = NewUser().email });
        var after = await session.AccountManage.SettingsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unchanged.ConfirmationSent, Is.False);
            Assert.That(changed.ConfirmationSent, Is.True);
            Assert.That(after.Email, Is.EqualTo(settings.Email), "The address changes only when the emailed link is followed.");
        }
    }

    [Test]
    public async Task ChangeEmail_ToSomethingThatIsNotAnEmail_IsRejected()
    {
        using var session = await NewSignedInSession();

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.ChangeEmailAsync(new ChangeEmailRequest { NewEmail = "not an email" }));
        Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));
    }

    [Test]
    public async Task ChangePassword_NeedsTheCurrentPassword_AndAMatchingConfirmation()
    {
        var (email, password, displayName) = NewUser();
        using var session = await NewSignedInSession(email, password, displayName);
        const string newPassword = "ANewIntegrationPass";

        var wrongCurrent = Assert.ThrowsAsync<ApiException>(() => session.AccountManage.ChangePasswordAsync(new ChangePasswordRequest
        {
            OldPassword = "NotTheRightPassword",
            NewPassword = newPassword,
            ConfirmPassword = newPassword,
        }));
        var mismatched = Assert.ThrowsAsync<ApiException>(() => session.AccountManage.ChangePasswordAsync(new ChangePasswordRequest
        {
            OldPassword = password,
            NewPassword = newPassword,
            ConfirmPassword = "SomethingElseEntirely",
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrongCurrent!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(mismatched!.StatusCode, Is.EqualTo(BadRequest));
        }
    }

    [Test]
    public async Task ChangePassword_ReplacesThePasswordUsedToLogIn()
    {
        var (email, password, displayName) = NewUser();
        using var session = await NewSignedInSession(email, password, displayName);
        const string newPassword = "ANewIntegrationPass";

        await session.AccountManage.ChangePasswordAsync(new ChangePasswordRequest
        {
            OldPassword = password,
            NewPassword = newPassword,
            ConfirmPassword = newPassword,
        });

        using var withOld = new ApiSession(Factory);
        using var withNew = new ApiSession(Factory);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await withOld.LoginAsync(email, password), Is.False, "The old password must stop working.");
            Assert.That(await withNew.LoginAsync(email, newPassword), Is.True, "The new password must work.");
        }
    }

    [Test]
    public async Task SetPassword_WhenThereIsAlreadyAPassword_IsRejected()
    {
        using var session = await NewSignedInSession();

        var ex = Assert.ThrowsAsync<ApiException>(() => session.AccountManage.SetPasswordAsync(new SetPasswordRequest
        {
            NewPassword = "ANewIntegrationPass",
            ConfirmPassword = "ANewIntegrationPass",
        }));
        Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));
    }

    [Test]
    public async Task TwoFactor_EnableWithAnAuthenticator_ShowsRecoveryCodesOnce_ThenDisables()
    {
        using var session = await NewSignedInSession();

        var setup = await session.AccountManage.AuthenticatorSetupAsync();
        var wrongCode = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.VerifyAuthenticatorAsync(new VerifyAuthenticatorRequest { Code = "000000" }));
        var verified = await session.AccountManage.VerifyAuthenticatorAsync(new VerifyAuthenticatorRequest
        {
            Code = Totp.CurrentCode(setup.SharedKey),
        });
        var enabled = await session.AccountManage.TwoFactorStatusAsync();
        var regenerated = await session.AccountManage.GenerateRecoveryCodesAsync();

        await session.AccountManage.DisableTwoFactorAsync();
        var disabled = await session.AccountManage.TwoFactorStatusAsync();
        var disableAgain = Assert.ThrowsAsync<ApiException>(() => session.AccountManage.DisableTwoFactorAsync());
        var regenerateWhileOff = Assert.ThrowsAsync<ApiException>(() => session.AccountManage.GenerateRecoveryCodesAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(setup.AuthenticatorUri, Does.StartWith("otpauth://totp/"));
            Assert.That(wrongCode!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(verified.RecoveryCodes, Has.Count.EqualTo(10), "The first verification makes the recovery codes.");
            Assert.That(enabled.IsTwoFactorEnabled, Is.True);
            Assert.That(enabled.HasAuthenticator, Is.True);
            Assert.That(enabled.RecoveryCodesLeft, Is.EqualTo(10));
            Assert.That(regenerated.RecoveryCodes, Has.Count.EqualTo(10));
            Assert.That(regenerated.RecoveryCodes, Is.Not.EquivalentTo(verified.RecoveryCodes!), "New codes replace the old.");
            Assert.That(disabled.IsTwoFactorEnabled, Is.False);
            Assert.That(disableAgain!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(regenerateWhileOff!.StatusCode, Is.EqualTo(BadRequest));
        }
    }

    [Test]
    public async Task ResetAuthenticator_TurnsTwoFactorOff_AndReplacesTheKey()
    {
        using var session = await NewSignedInSession();
        var setup = await session.AccountManage.AuthenticatorSetupAsync();
        await session.AccountManage.VerifyAuthenticatorAsync(new VerifyAuthenticatorRequest { Code = Totp.CurrentCode(setup.SharedKey) });

        await session.AccountManage.ResetAuthenticatorAsync();
        // The reset reissues the sign-in cookie; the token still belongs to the same user.
        var status = await session.AccountManage.TwoFactorStatusAsync();
        var newSetup = await session.AccountManage.AuthenticatorSetupAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status.IsTwoFactorEnabled, Is.False);
            Assert.That(newSetup.SharedKey, Is.Not.EqualTo(setup.SharedKey));
        }
    }

    [Test]
    public async Task RemoveExternalLogin_RefusesToRemoveTheLastWayToSignIn()
    {
        var (email, password, displayName) = NewUser();
        using var session = await NewSignedInSession(email, password, displayName);
        await GiveExternalLoginsAndRemovePassword(email, "Discord");

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.RemoveExternalLoginAsync(new RemoveExternalLoginRequest { LoginProvider = "Discord" }));
        var logins = await GetLoginProviders(email);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(logins, Is.EquivalentTo(new[] { "Discord" }), "The only login must stay.");
        }
    }

    [Test]
    public async Task RemoveExternalLogin_RemovesOneOfSeveral()
    {
        var (email, password, displayName) = NewUser();
        using var session = await NewSignedInSession(email, password, displayName);
        await GiveExternalLoginsAndRemovePassword(email, "Discord", "Twitch");

        await session.AccountManage.RemoveExternalLoginAsync(new RemoveExternalLoginRequest { LoginProvider = "Discord" });
        var logins = await GetLoginProviders(email);

        Assert.That(logins, Is.EquivalentTo(new[] { "Twitch" }));
    }

    [Test]
    public async Task RemoveExternalLogin_ForALoginTheUserDoesNotHave_IsRejected()
    {
        using var session = await NewSignedInSession();

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.RemoveExternalLoginAsync(new RemoveExternalLoginRequest { LoginProvider = "Google" }));
        Assert.That(ex!.StatusCode, Is.EqualTo(BadRequest));
    }

    [Test]
    public async Task SupportTicket_OpenEditAndClose()
    {
        using var session = await NewSignedInSession();

        var tooShort = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.OpenSupportTicketAsync(new SupportTicketIssueRequest { IssueDescription = "Help" }));
        await session.AccountManage.OpenSupportTicketAsync(new SupportTicketIssueRequest { IssueDescription = "I can't see my league anymore." });
        var opened = await session.AccountManage.SupportTicketsAsync();
        await session.AccountManage.EditSupportTicketAsync(new SupportTicketIssueRequest { IssueDescription = "I can't see my league from last year anymore." });
        var edited = await session.AccountManage.SupportTicketsAsync();
        await session.AccountManage.CloseSupportTicketAsync();
        var closed = await session.AccountManage.SupportTicketsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tooShort!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(opened.ActiveTicket, Is.Not.Null);
            Assert.That(opened.ActiveTicket!.VerificationCode, Is.Not.Empty);
            Assert.That(opened.ActiveTicket.OpenedByUser, Is.True);
            Assert.That(edited.ActiveTicket!.IssueDescription, Is.EqualTo("I can't see my league from last year anymore."));
            Assert.That(closed.ActiveTicket, Is.Null);
            Assert.That(closed.ResolvedTickets.Select(x => x.IssueDescription), Does.Contain("I can't see my league from last year anymore."));
        }
    }

    [Test]
    public async Task DeleteAccount_NeedsThePassword_ThenSignsOut()
    {
        var (email, password, displayName) = NewUser();
        using var session = await NewSignedInSession(email, password, displayName);

        var wrongPassword = Assert.ThrowsAsync<ApiException>(() =>
            session.AccountManage.DeleteAccountAsync(new DeleteAccountRequest { Password = "NotTheRightPassword" }));
        var stillThere = await session.AccountManage.SettingsAsync();

        await session.AccountManage.DeleteAccountAsync(new DeleteAccountRequest { Password = password });
        using var loginAgain = new ApiSession(Factory);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrongPassword!.StatusCode, Is.EqualTo(BadRequest));
            Assert.That(stillThere.Email, Is.EqualTo(email), "A wrong password must not delete the account.");
            Assert.That(await loginAgain.LoginAsync(email, password), Is.False, "A deleted account can't log in.");
        }
    }

    private async Task<ApiSession> NewSignedInSession(bool withAntiforgery = true)
    {
        var (email, password, displayName) = NewUser();
        return await NewSignedInSession(email, password, displayName, withAntiforgery);
    }

    private async Task<ApiSession> NewSignedInSession(string email, string password, string displayName, bool withAntiforgery = true)
    {
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        Assert.That(await session.LoginAsync(email, password), Is.True, "The new user should be able to log in.");
        if (withAntiforgery)
        {
            await session.UseAccountManageAntiforgeryAsync();
        }

        return session;
    }

    /// <summary>
    /// Makes the user one who signs in only with external logins: there is no way to add one through the API without
    /// the provider, so this goes to the user manager directly.
    /// </summary>
    private async Task GiveExternalLoginsAndRemovePassword(string email, params string[] providers)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<FantasyCriticUserManager>();
        var user = await userManager.FindByEmailAsync(email) ?? throw new InvalidOperationException($"No user {email}.");
        foreach (var provider in providers)
        {
            var added = await userManager.AddLoginAsync(user, new UserLoginInfo(provider, Guid.NewGuid().ToString("N"), provider));
            Assert.That(added.Succeeded, Is.True, $"Adding the {provider} login should succeed.");
        }

        var removed = await userManager.RemovePasswordAsync(user);
        Assert.That(removed.Succeeded, Is.True, "Removing the password should succeed.");
    }

    private async Task<IReadOnlyList<string>> GetLoginProviders(string email)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<FantasyCriticUserManager>();
        var user = await userManager.FindByEmailAsync(email) ?? throw new InvalidOperationException($"No user {email}.");
        var logins = await userManager.GetLoginsAsync(user);
        return logins.Select(x => x.LoginProvider).ToList();
    }

    /// <summary>The six-digit code an authenticator app shows for a key (RFC 6238: HMAC-SHA1, 30-second steps).</summary>
    private static class Totp
    {
        public static string CurrentCode(string sharedKey)
        {
            var key = Base32Decode(sharedKey.Replace(" ", string.Empty).ToUpperInvariant());
            var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
            var counter = BitConverter.GetBytes(step);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(counter);
            }

            var hash = HMACSHA1.HashData(key, counter);
            var offset = hash[^1] & 0x0F;
            var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (binary % 1_000_000).ToString("D6");
        }

        private static byte[] Base32Decode(string input)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
            var bytes = new List<byte>();
            int buffer = 0, bitsLeft = 0;
            foreach (var character in input.TrimEnd('='))
            {
                buffer = (buffer << 5) | alphabet.IndexOf(character);
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    bytes.Add((byte)(buffer >> (bitsLeft - 8)));
                    bitsLeft -= 8;
                }
            }

            return bytes.ToArray();
        }
    }
}
