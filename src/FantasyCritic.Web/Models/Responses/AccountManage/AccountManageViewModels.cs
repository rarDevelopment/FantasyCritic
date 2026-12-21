using FantasyCritic.Lib.Identity;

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

public record ChangeEmailResponse(bool ConfirmationSent);

public record TwoFactorStatusViewModel(bool HasAuthenticator, bool IsTwoFactorEnabled, bool IsMachineRemembered, int RecoveryCodesLeft);

/// <summary>The authenticator key, formatted for reading, and the otpauth URI its QR code shows. A secret: never cached.</summary>
public record AuthenticatorSetupViewModel(string SharedKey, string AuthenticatorUri);

/// <summary>New recovery codes, shown once. Null when verifying an authenticator left the existing codes in place.</summary>
public record RecoveryCodesViewModel(IReadOnlyList<string>? RecoveryCodes);

public record ExternalLoginViewModel(string LoginProvider, string ProviderDisplayName);

public record ExternalProviderViewModel(string Name, string DisplayName);

public record ExternalLoginsViewModel(
    IReadOnlyList<ExternalLoginViewModel> CurrentLogins,
    IReadOnlyList<ExternalProviderViewModel> OtherProviders,
    bool CanRemoveLogins);

public record ActiveSupportTicketViewModel(string VerificationCode, string IssueDescription, bool OpenedByUser)
{
    public ActiveSupportTicketViewModel(SupportTicket ticket)
        : this(SupportTicket.FormatVerificationCodeForDisplay(ticket.VerificationCode), ticket.IssueDescription, ticket.OpenedByUser)
    {
    }
}

public record ResolvedSupportTicketViewModel(Instant OpenedAt, Instant ClosedAt, string IssueDescription, string? ResolutionNotes)
{
    public ResolvedSupportTicketViewModel(SupportTicket ticket)
        : this(ticket.OpenedAt, ticket.ClosedAt!.Value, ticket.IssueDescription, ticket.ResolutionNotes)
    {
    }
}

public record SupportTicketsViewModel(ActiveSupportTicketViewModel? ActiveTicket, IReadOnlyList<ResolvedSupportTicketViewModel> ResolvedTickets);

public record AntiforgeryTokenViewModel(string RequestToken);
