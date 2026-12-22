namespace FantasyCritic.Web.Models.Responses.AccountManage;

/// <summary>The signed-in user's account, as the Profile, General Settings, Email and Password pages show it.</summary>
public record AccountSettingsViewModel(
    string DisplayName,
    int DisplayNumber,
    string Email,
    bool EmailConfirmed,
    bool HasPassword,
    bool ShowDecimalPoints,
    bool SendPublicBidEmails);
