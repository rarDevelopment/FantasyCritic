using System.Text;
using System.Text.Encodings.Web;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Services;
using FantasyCritic.Web.Models.Requests.AccountManage;
using FantasyCritic.Web.Models.Responses.AccountManage;
using FantasyCritic.Web.Utilities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FantasyCritic.Web.Controllers.API;

/// <summary>
/// The Manage Account pages' actions, for the signed-in user only: no action takes a user's id.
/// </summary>
/// <remarks>
/// <para>
/// Besides the cookie and the JSON bodies the rest of the API relies on, every action but a GET needs an antiforgery
/// token in the <c>X-XSRF-TOKEN</c> header, from <see cref="AntiforgeryToken"/>: these are the account's most sensitive
/// actions, and the Razor forms they replace each carried one.
/// </para>
/// <para>
/// Nothing is cached: the answers hold the authenticator key and recovery codes, and the rest is the user's own.
/// The base controller keeps the current user in the session, so each change clears that copy.
/// </para>
/// </remarks>
[Route("api/[controller]/[action]")]
[Authorize]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountManageController : FantasyCriticController
{
    private const string AuthenticatorUriFormat = "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6";
    private const int RecoveryCodeCount = 10;
    private const int ClosedSupportTicketsDisplayLimit = 20;

    private readonly FantasyCriticSignInManager _signInManager;
    private readonly EmailSendingService _emailSendingService;
    private readonly IAntiforgery _antiforgery;
    private readonly UrlEncoder _urlEncoder;
    private readonly ILogger<AccountManageController> _logger;

    public AccountManageController(FantasyCriticUserManager userManager, FantasyCriticSignInManager signInManager,
        EmailSendingService emailSendingService, IAntiforgery antiforgery, UrlEncoder urlEncoder,
        ILogger<AccountManageController> logger)
        : base(userManager)
    {
        _signInManager = signInManager;
        _emailSendingService = emailSendingService;
        _antiforgery = antiforgery;
        _urlEncoder = urlEncoder;
        _logger = logger;
    }

    /// <summary>
    /// Sets the antiforgery cookie and answers the token to send back in the <c>X-XSRF-TOKEN</c> header. The token
    /// belongs to the signed-in user, so fetch it again after signing in as someone else.
    /// </summary>
    [HttpGet]
    public ActionResult<AntiforgeryTokenViewModel> AntiforgeryToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return new AntiforgeryTokenViewModel(tokens.RequestToken!);
    }

    [HttpGet]
    public async Task<ActionResult<AccountSettingsViewModel>> Settings()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var emailSettings = await _userManager.GetEmailSettings(user);
        return new AccountSettingsViewModel(
            user.UserName!,
            user.DisplayNumber,
            user.Email!,
            await _userManager.IsEmailConfirmedAsync(user),
            await _userManager.HasPasswordAsync(user),
            user.GeneralUserSettings.ShowDecimalPoints,
            emailSettings.Contains(EmailType.PublicBids));
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (request.DisplayName != user.UserName)
        {
            var result = await _userManager.SetUserNameAsync(user, request.DisplayName);
            if (!result.Succeeded)
            {
                return BadRequest("Unexpected error when trying to change user name.");
            }
        }

        await _signInManager.RefreshSignInAsync(user);
        ClearCachedUser();
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateGeneralSettings([FromBody] UpdateGeneralSettingsRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        await _userManager.SetGeneralSettings(user, new GeneralUserSettings(request.ShowDecimalPoints));
        ClearCachedUser();
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateEmailSettings([FromBody] UpdateEmailSettingsRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        await _userManager.SetEmailSettings(user, request.SendPublicBidEmails);
        return Ok();
    }

    /// <summary>Sends a link to the new address that makes the change: the address isn't changed until it's followed.</summary>
    [HttpPost]
    public async Task<ActionResult<ChangeEmailResponse>> ChangeEmail([FromBody] ChangeEmailRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var email = await _userManager.GetEmailAsync(user);
        if (request.NewEmail == email)
        {
            return new ChangeEmailResponse(false);
        }

        var changeEmailLink = await LinkBuilder.GetChangeEmailLink(_userManager, user, request.NewEmail, Request);
        await _emailSendingService.SendChangeEmail(user, request.NewEmail, changeEmailLink);
        return new ChangeEmailResponse(true);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendVerificationEmail()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var confirmLink = await LinkBuilder.GetConfirmEmailLink(_userManager, user, Request);
        await _emailSendingService.SendConfirmationEmail(user, confirmLink);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (!await _userManager.HasPasswordAsync(user))
        {
            return BadRequest("Account has no password.");
        }

        var result = await _userManager.ChangePasswordAsync(user, request.OldPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return IdentityErrors(result);
        }

        await _signInManager.RefreshSignInAsync(user);
        _logger.LogInformation("User changed their password successfully.");
        return Ok();
    }

    /// <summary>Adds a password to an account that signs in only with external logins.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetPassword([FromBody] SetPasswordRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (await _userManager.HasPasswordAsync(user))
        {
            return BadRequest("Account has a password already.");
        }

        var result = await _userManager.AddPasswordAsync(user, request.NewPassword);
        if (!result.Succeeded)
        {
            return IdentityErrors(result);
        }

        await _signInManager.RefreshSignInAsync(user);
        return Ok();
    }

    [HttpGet]
    public async Task<ActionResult<TwoFactorStatusViewModel>> TwoFactorStatus()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        return new TwoFactorStatusViewModel(
            await _userManager.GetAuthenticatorKeyAsync(user) is not null,
            await _userManager.GetTwoFactorEnabledAsync(user),
            await _signInManager.IsTwoFactorClientRememberedAsync(user),
            await _userManager.CountRecoveryCodesAsync(user));
    }

    /// <summary>Stops this browser skipping the 2FA code at the next sign-in.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgetBrowser()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        await _signInManager.ForgetTwoFactorClientAsync();
        return Ok();
    }

    /// <summary>
    /// The authenticator key and its QR code's URI, making the key first if the user has none. A POST, not a GET, as
    /// it can change the account, so it needs the antiforgery token.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AuthenticatorSetupViewModel>> AuthenticatorSetup()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        if (string.IsNullOrEmpty(unformattedKey))
        {
            return BadRequest("Key was not provided.");
        }

        var email = await _userManager.GetEmailAsync(user);
        var uri = string.Format(AuthenticatorUriFormat, _urlEncoder.Encode("Fantasy Critic"), _urlEncoder.Encode(email!), unformattedKey);
        return new AuthenticatorSetupViewModel(FormatKey(unformattedKey), uri);
    }

    /// <summary>
    /// Turns 2FA on once the authenticator's code checks out. Answers new recovery codes if the user has none left,
    /// for the page to show once.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<RecoveryCodesViewModel>> VerifyAuthenticator([FromBody] VerifyAuthenticatorRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var verificationCode = request.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
        var isTokenValid = await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, verificationCode);
        if (!isTokenValid)
        {
            return BadRequest("Verification code is invalid.");
        }

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        _logger.LogInformation("User with ID '{UserId}' has enabled 2FA with an authenticator app.", user.Id);

        if (await _userManager.CountRecoveryCodesAsync(user) != 0)
        {
            return new RecoveryCodesViewModel(null);
        }

        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        return new RecoveryCodesViewModel(recoveryCodes?.ToList());
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DisableTwoFactor()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (!await _userManager.GetTwoFactorEnabledAsync(user))
        {
            return BadRequest("Two Factor Authentication is already disabled.");
        }

        var result = await _userManager.SetTwoFactorEnabledAsync(user, false);
        if (!result.Succeeded)
        {
            return IdentityErrors(result);
        }

        _logger.LogInformation("User with ID '{UserId}' has disabled 2fa.", user.Id);
        return Ok();
    }

    /// <summary>Turns 2FA off and replaces the authenticator key, so the app must be set up again.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetAuthenticator()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _userManager.ResetAuthenticatorKeyAsync(user);
        _logger.LogInformation("User with ID '{UserId}' has reset their authentication app key.", user.Id);
        await _signInManager.RefreshSignInAsync(user);
        return Ok();
    }

    /// <summary>Replaces the recovery codes with new ones, answered once for the page to show.</summary>
    [HttpPost]
    public async Task<ActionResult<RecoveryCodesViewModel>> GenerateRecoveryCodes()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (!await _userManager.GetTwoFactorEnabledAsync(user))
        {
            return BadRequest("Two Factor Authentication is disabled.");
        }

        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        _logger.LogInformation("User with ID '{UserId}' has generated new 2FA recovery codes.", user.Id);
        return new RecoveryCodesViewModel(recoveryCodes?.ToList());
    }

    [HttpGet]
    public async Task<ActionResult<ExternalLoginsViewModel>> ExternalLogins()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var currentLogins = await _userManager.GetLoginsAsync(user);
        var otherProviders = (await _signInManager.GetExternalAuthenticationSchemesAsync())
            .Where(scheme => currentLogins.All(login => login.LoginProvider != scheme.Name))
            .Select(scheme => new ExternalProviderViewModel(scheme.Name, scheme.DisplayName ?? scheme.Name))
            .ToList();

        return new ExternalLoginsViewModel(
            currentLogins.Select(login => new ExternalLoginViewModel(login.LoginProvider, login.ProviderDisplayName ?? login.LoginProvider)).ToList(),
            otherProviders,
            await CanRemoveALogin(user, currentLogins));
    }

    /// <summary>
    /// Removes one of the user's external logins, found by provider among their own. Refuses to remove the last way
    /// to sign in: an account with no password must keep at least one login.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveExternalLogin([FromBody] RemoveExternalLoginRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var currentLogins = await _userManager.GetLoginsAsync(user);
        var login = currentLogins.SingleOrDefault(x => x.LoginProvider == request.LoginProvider);
        if (login is null)
        {
            return BadRequest("The external login was not removed.");
        }

        if (!await CanRemoveALogin(user, currentLogins))
        {
            return BadRequest("The external login was not removed.");
        }

        var result = await _userManager.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
        if (!result.Succeeded)
        {
            return BadRequest("The external login was not removed.");
        }

        await _signInManager.RefreshSignInAsync(user);
        return Ok();
    }

    [HttpGet]
    public async Task<ActionResult<SupportTicketsViewModel>> SupportTickets()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var activeTicket = await _userManager.GetActiveSupportTicket(user.Id);
        var closedTickets = await _userManager.GetClosedSupportTickets(user.Id, ClosedSupportTicketsDisplayLimit);
        return new SupportTicketsViewModel(
            activeTicket is null ? null : new ActiveSupportTicketViewModel(activeTicket),
            closedTickets.Select(ticket => new ResolvedSupportTicketViewModel(ticket)).ToList());
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> OpenSupportTicket([FromBody] SupportTicketIssueRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var description = request.IssueDescription?.Trim() ?? string.Empty;
        var problem = CheckIssueDescription(description);
        if (problem is not null)
        {
            return BadRequest(problem);
        }

        try
        {
            await _userManager.OpenSupportTicket(user, description, openedByUser: true);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> EditSupportTicket([FromBody] SupportTicketIssueRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var supportTicket = await _userManager.GetActiveSupportTicket(user.Id);
        if (supportTicket is null)
        {
            return BadRequest("You do not have an active support ticket.");
        }

        if (!supportTicket.OpenedByUser)
        {
            return BadRequest("Only tickets that you opened yourself can be edited.");
        }

        var description = request.IssueDescription?.Trim() ?? string.Empty;
        var problem = CheckIssueDescription(description);
        if (problem is not null)
        {
            return BadRequest(problem);
        }

        await _userManager.UpdateSupportTicketIssue(supportTicket, description);
        return Ok();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CloseSupportTicket()
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        var supportTicket = await _userManager.GetActiveSupportTicket(user.Id);
        if (supportTicket is null)
        {
            return BadRequest("You do not have an active support ticket.");
        }

        if (!supportTicket.OpenedByUser)
        {
            return BadRequest("Only tickets that you opened yourself can be closed from this page.");
        }

        await _userManager.CloseSupportTicket(supportTicket, "Closed by user.");
        return Ok();
    }

    /// <summary>Deletes the account and signs out. Needs the password, if the account has one.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest request)
    {
        var user = await GetSignedInUser();
        if (user is null)
        {
            return Unauthorized();
        }

        if (await _userManager.HasPasswordAsync(user))
        {
            if (string.IsNullOrEmpty(request.Password) || !await _userManager.CheckPasswordAsync(user, request.Password))
            {
                return BadRequest("Incorrect password.");
            }
        }

        await _userManager.DeleteUserAccount(user);
        await _signInManager.SignOutAsync();
        ClearCachedUser();
        _logger.LogInformation("User with ID '{UserId}' deleted themselves.", user.Id);
        return Ok();
    }

    /// <summary>The signed-in user, read fresh rather than from the session's copy, as the Razor pages did.</summary>
    private Task<FantasyCriticUser?> GetSignedInUser() => _userManager.GetUserAsync(User);

    /// <summary>Drops the session's copy of the user and their roles, so the next request reads the change.</summary>
    private void ClearCachedUser() => CurrentUserSessionCache.Clear(HttpContext.Session);

    /// <summary>A login can go only if the account keeps another way to sign in: a password, or another login.</summary>
    private async Task<bool> CanRemoveALogin(FantasyCriticUser user, IList<UserLoginInfo> currentLogins) =>
        await _userManager.HasPasswordAsync(user) || currentLogins.Count > 1;

    private static string? CheckIssueDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return "Please describe your issue.";
        }

        if (description.Length < 10)
        {
            return "Please enter at least 10 characters describing your issue.";
        }

        if (description.Length > 4000)
        {
            return "Description is too long (max 4000 characters).";
        }

        return null;
    }

    private BadRequestObjectResult IdentityErrors(IdentityResult result) =>
        BadRequest(string.Join(" ", result.Errors.Select(error => error.Description)));

    /// <summary>The key in lower-case groups of four, as the Razor page showed it.</summary>
    private static string FormatKey(string unformattedKey)
    {
        var result = new StringBuilder();
        var currentPosition = 0;
        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }

        if (currentPosition < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition));
        }

        return result.ToString().ToLowerInvariant();
    }
}
