using System.Text.Json;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.SharedSerialization.API;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FantasyCritic.Web.Controllers.API;

[Route("api/[controller]/[action]")]
[Authorize]
public class AccountController : FantasyCriticController
{
    public AccountController(FantasyCriticUserManager userManager) :
        base(userManager)
    {

    }

    [HttpGet]
    public async Task<ActionResult<FantasyCriticUserViewModel>> CurrentUser()
    {
        var currentUserResult = await GetCurrentUser();
        if (currentUserResult.IsFailure)
        {
            return BadRequest(currentUserResult.Error);
        }
        var currentUser = currentUserResult.Value;

        IList<string> userRoles;
        var sessionUserRoles = HttpContext.Session.GetString(CurrentUserSessionCache.RolesKey);
        if (!string.IsNullOrWhiteSpace(sessionUserRoles))
        {
            userRoles = JsonSerializer.Deserialize<string[]>(sessionUserRoles)!;
        }
        else
        {
            userRoles = await _userManager.GetRolesAsync(currentUser);
            var jsonString = JsonSerializer.Serialize(userRoles);
            HttpContext.Session.SetString(CurrentUserSessionCache.RolesKey, jsonString);
        }

        FantasyCriticUserViewModel vm = new FantasyCriticUserViewModel(currentUser, userRoles);
        return vm;
    }
}
