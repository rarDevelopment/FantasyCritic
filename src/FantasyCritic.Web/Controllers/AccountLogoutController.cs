using FantasyCritic.Lib.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FantasyCritic.Web.Controllers;

/// <summary>
/// Logs the user out in one step, from the client's top nav or the Razor pages' menu: each posts a form here, which
/// signs out and sends the browser home. That full page load also resets the client.
/// </summary>
/// <remarks>
/// Logging out is a POST with an antiforgery token, so another site can't log a user out. The token belongs to the
/// signed-in user, so it is checked only while someone is signed in: a form posted after the sign-in has already
/// expired has nobody to log out, and goes home rather than failing.
/// </remarks>
[Route("Account/Logout")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ApiExplorerSettings(IgnoreApi = true)]
public class AccountLogoutController : Controller
{
    private readonly FantasyCriticSignInManager _signInManager;
    private readonly IAntiforgery _antiforgery;
    private readonly ILogger<AccountLogoutController> _logger;

    public AccountLogoutController(FantasyCriticSignInManager signInManager, IAntiforgery antiforgery, ILogger<AccountLogoutController> logger)
    {
        _signInManager = signInManager;
        _antiforgery = antiforgery;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        if (_signInManager.IsSignedIn(User))
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext))
            {
                return BadRequest();
            }

            await _signInManager.SignOutAsync();
            CurrentUserSessionCache.Clear(HttpContext.Session);
            _logger.LogInformation("User logged out.");
        }

        return Redirect("/");
    }

    /// <summary>The old Log Out page's address, from bookmarks: there is no page now, so home.</summary>
    [HttpGet]
    public IActionResult Home() => Redirect("/");
}
