using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Patreon;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FantasyCritic.Web.Controllers.API;

/// <summary>
/// Links an external login (Google, Discord...) to the signed-in user's account. OAuth is a chain of full-page
/// redirects, so these are page navigations, not API calls: a form POST that sends the browser to the provider, and the
/// callback the provider's sign-in returns to. Both end on the Manage Account External Logins page, with the outcome in
/// the query string.
/// </summary>
/// <remarks>
/// <para>
/// The POST carries an antiforgery token in the form, as the Razor form it replaces did. The callback can't: the
/// provider makes it. It is safe because the challenge records the user's id as the XSRF key, and
/// <see cref="SignInManager{TUser}.GetExternalLoginInfoAsync"/> gives the login only to that user. So another person's
/// sign-in, finished in this browser, is never linked to this account.
/// </para>
/// <para>
/// A sign-in the provider cancels or fails never reaches the callback; <see cref="Utilities.ExternalLoginFailure"/>
/// sends it to the same page.
/// </para>
/// </remarks>
[Route("api/AccountManage")]
[Authorize]
[ApiExplorerSettings(IgnoreApi = true)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountLinkLoginController : Controller
{
    public const string CallbackPath = "/api/AccountManage/LinkLoginCallback";
    private const string ExternalLoginsPage = "/manage-account/external-logins";

    private readonly FantasyCriticUserManager _userManager;
    private readonly FantasyCriticSignInManager _signInManager;
    private readonly PatreonService _patreonService;
    private readonly ILogger<AccountLinkLoginController> _logger;

    public AccountLinkLoginController(FantasyCriticUserManager userManager, FantasyCriticSignInManager signInManager,
        PatreonService patreonService, ILogger<AccountLinkLoginController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _patreonService = patreonService;
        _logger = logger;
    }

    /// <summary>The outcomes the External Logins page reads from its query string.</summary>
    public static class Outcome
    {
        public const string Added = "added";
        public const string NotAdded = "not-added";
        public const string Failed = "failed";
    }

    /// <summary>
    /// Where a link ends. <paramref name="provider"/> is the scheme's name, which the page looks up among the providers
    /// it lists, so the query string never carries words for the page to show.
    /// </summary>
    public static string ResultUrl(string outcome, string? provider = null)
    {
        var url = $"{ExternalLoginsPage}?outcome={Uri.EscapeDataString(outcome)}";
        return provider is null ? url : $"{url}&provider={Uri.EscapeDataString(provider)}";
    }

    /// <summary>Sends the browser to <paramref name="provider"/> to sign in, to link that login to this account.</summary>
    [HttpPost("LinkLogin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkLogin([FromForm] string? provider)
    {
        var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
        if (provider is null || schemes.All(scheme => scheme.Name != provider))
        {
            return BadRequest();
        }

        // Clear the existing external cookie to ensure a clean login process
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, CallbackPath, _userManager.GetUserId(User));
        return Challenge(properties, provider);
    }

    /// <summary>Where the provider's sign-in returns: adds the login to the account that started it.</summary>
    [HttpGet("LinkLoginCallback")]
    public async Task<IActionResult> LinkLoginCallback()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var info = await _signInManager.GetExternalLoginInfoAsync(user.Id.ToString());
        if (info is null)
        {
            // No external sign-in, or one another user started. Name its provider if there is one, for the message.
            var externalSignIn = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
            string? provider = null;
            externalSignIn.Properties?.Items.TryGetValue("LoginProvider", out provider);
            _logger.LogWarning("User with ID '{UserId}' reached the link login callback without a sign-in of their own.", user.Id);
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            return Redirect(ResultUrl(Outcome.Failed, provider));
        }

        var result = await _userManager.AddLoginAsync(user, info);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        if (!result.Succeeded)
        {
            return Redirect(ResultUrl(Outcome.NotAdded));
        }

        await _patreonService.RefreshPlusUserRole(user);

        // Linking Patreon can make the user a Plus user: put the role in the cookie and the session's copy of the user.
        await _signInManager.RefreshSignInAsync(user);
        CurrentUserSessionCache.Clear(HttpContext.Session);

        return Redirect(ResultUrl(Outcome.Added));
    }
}
