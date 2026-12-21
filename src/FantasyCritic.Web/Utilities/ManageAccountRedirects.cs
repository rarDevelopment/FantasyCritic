using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using IResult = Microsoft.AspNetCore.Http.IResult;

namespace FantasyCritic.Web.Utilities;

/// <summary>
/// Sends the old Razor Manage Account URLs to the client's pages with a permanent redirect. They live on in old public
/// bid emails, Discord bot replies and bookmarks.
/// </summary>
public static class ManageAccountRedirects
{
    public const string ManageAccountPath = "/manage-account";

    /// <summary>Each old page, by its name under /Account/Manage, and the client page that does its job now.</summary>
    private static readonly IReadOnlyDictionary<string, string> NewPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Index"] = ManageAccountPath,
        ["GeneralSettings"] = $"{ManageAccountPath}/general-settings",
        ["Email"] = $"{ManageAccountPath}/email",
        ["ChangePassword"] = $"{ManageAccountPath}/password",
        ["SetPassword"] = $"{ManageAccountPath}/password",
        ["ExternalLogins"] = $"{ManageAccountPath}/external-logins",
        ["TwoFactorAuthentication"] = $"{ManageAccountPath}/two-factor-authentication",
        ["EnableAuthenticator"] = $"{ManageAccountPath}/enable-authenticator",
        ["Disable2fa"] = $"{ManageAccountPath}/disable-2fa",
        ["ResetAuthenticator"] = $"{ManageAccountPath}/reset-authenticator",
        ["GenerateRecoveryCodes"] = $"{ManageAccountPath}/generate-recovery-codes",
        // Codes were shown once, after making them; without them the old page sent you to Two-factor
        ["ShowRecoveryCodes"] = $"{ManageAccountPath}/two-factor-authentication",
        ["SupportTicket"] = $"{ManageAccountPath}/support-ticket",
        ["DeletePersonalData"] = $"{ManageAccountPath}/delete-account",
    };

    public static void MapManageAccountRedirects(this WebApplication app)
    {
        app.MapGet("/Account/Manage/{**page}", Redirect).ExcludeFromDescription();
    }

    /// <summary>
    /// The new page for an old one's name. Any other path under /Account/Manage, the bare one included, goes to the
    /// Manage Account page itself. The query string isn't carried over: no old page needed one.
    /// </summary>
    public static string NewPathFor(string? page)
    {
        var name = page?.Trim('/') ?? string.Empty;
        return NewPaths.GetValueOrDefault(name, ManageAccountPath);
    }

    private static IResult Redirect(string? page) => Results.Redirect(NewPathFor(page), permanent: true);
}
