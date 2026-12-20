using Microsoft.AspNetCore.Mvc.Rendering;

namespace FantasyCritic.Web.Pages.Account.Manage;

public static class ManageNavPages
{
    public static string Index => "Index";
    public static string GeneralSettings => "GeneralSettings";

    public static string Email => "Email";

    public static string ChangePassword => "ChangePassword";

    public static string ExternalLogins => "ExternalLogins";

    public static string PersonalData => "PersonalData";

    public static string TwoFactorAuthentication => "TwoFactorAuthentication";
    public static string SupportTicket => "SupportTicket";

    public static string? IndexNavClass(ViewContext viewContext) => PageNavClass(viewContext, Index);

    public static string? GeneralSettingsNavClass(ViewContext viewContext) => PageNavClass(viewContext, GeneralSettings);
    public static string? EmailNavClass(ViewContext viewContext) => PageNavClass(viewContext, Email);

    public static string? ChangePasswordNavClass(ViewContext viewContext) => PageNavClass(viewContext, ChangePassword);

    public static string? ExternalLoginsNavClass(ViewContext viewContext) => PageNavClass(viewContext, ExternalLogins);

    public static string? PersonalDataNavClass(ViewContext viewContext) => PageNavClass(viewContext, PersonalData);

    public static string? TwoFactorAuthenticationNavClass(ViewContext viewContext) => PageNavClass(viewContext, TwoFactorAuthentication);
    public static string? SupportTicketNavClass(ViewContext viewContext) => PageNavClass(viewContext, SupportTicket);

    /// <summary>The Font Awesome 4 icon of a section, shown on its nav pill and its pages' titles.</summary>
    public static string Icon(string page) => page switch
    {
        "Index" => "fa-user",
        "GeneralSettings" => "fa-sliders",
        "Email" => "fa-envelope",
        "ChangePassword" => "fa-key",
        "ExternalLogins" => "fa-link",
        "TwoFactorAuthentication" => "fa-shield",
        "SupportTicket" => "fa-life-ring",
        "PersonalData" => "fa-trash",
        _ => "fa-cog"
    };

    /// <summary>The icon of the section the page being shown belongs to.</summary>
    public static string Icon(ViewContext viewContext) => Icon(ActivePage(viewContext));

    private static string? PageNavClass(ViewContext viewContext, string page) =>
        string.Equals(ActivePage(viewContext), page, StringComparison.OrdinalIgnoreCase) ? "active" : null;

    private static string ActivePage(ViewContext viewContext) =>
        viewContext.ViewData["ActivePage"] as string
        ?? System.IO.Path.GetFileNameWithoutExtension(viewContext.ActionDescriptor.DisplayName)
        ?? "";
}
