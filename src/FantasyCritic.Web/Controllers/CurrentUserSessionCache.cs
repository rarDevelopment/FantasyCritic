using Microsoft.AspNetCore.Http;

namespace FantasyCritic.Web.Controllers;

/// <summary>
/// The session's copy of the signed-in user and their roles, which <see cref="FantasyCriticController"/> and
/// <c>AccountController</c> keep so they needn't read the database on every request.
/// </summary>
public static class CurrentUserSessionCache
{
    /// <summary>Drops the copy, so the next request reads the user and their roles afresh.</summary>
    public static void Clear(ISession session)
    {
        session.Remove("current-user");
        session.Remove("current-user-roles");
    }
}
