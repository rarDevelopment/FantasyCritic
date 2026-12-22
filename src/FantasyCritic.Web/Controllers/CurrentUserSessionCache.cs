using Microsoft.AspNetCore.Http;

namespace FantasyCritic.Web.Controllers;

/// <summary>
/// The session's copy of the signed-in user and their roles, which <see cref="FantasyCriticController"/> and
/// <c>AccountController</c> keep so they needn't read the database on every request.
/// </summary>
public static class CurrentUserSessionCache
{
    public const string UserKey = "current-user";
    public const string RolesKey = "current-user-roles";

    /// <summary>Drops the copy, so the next request reads the user and their roles afresh.</summary>
    public static void Clear(ISession session)
    {
        session.Remove(UserKey);
        session.Remove(RolesKey);
    }
}
