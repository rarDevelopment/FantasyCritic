using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

// The Manage Account pages' requests. Their rules, and the messages that break them, are the Razor pages' own.

public record UpdateProfileRequest([Required][Display(Name = "Display Name")] string DisplayName);

public record UpdateGeneralSettingsRequest(bool ShowDecimalPoints);

public record UpdateEmailSettingsRequest(bool SendPublicBidEmails);

public record ChangeEmailRequest([Required][EmailAddress][Display(Name = "New email")] string NewEmail);

// Classes, not records like the rest: Compare can't go on a record's constructor parameter.
public class ChangePasswordRequest
{
    [Required]
    [Display(Name = "Current password")]
    public required string OldPassword { get; init; }

    [Required]
    [Display(Name = "New password")]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
    public required string NewPassword { get; init; }

    [Compare(nameof(NewPassword), ErrorMessage = "The new password and confirmation password do not match.")]
    public string? ConfirmPassword { get; init; }
}

public class SetPasswordRequest
{
    [Required]
    [Display(Name = "New password")]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
    public required string NewPassword { get; init; }

    [Compare(nameof(NewPassword), ErrorMessage = "The new password and confirmation password do not match.")]
    public string? ConfirmPassword { get; init; }
}

public record VerifyAuthenticatorRequest(
    [Required][Display(Name = "Verification Code")][StringLength(7, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)] string Code);

/// <summary>Names the provider only: the server finds the login among the signed-in user's own.</summary>
public record RemoveExternalLoginRequest([Required] string LoginProvider);

public record SupportTicketIssueRequest(string? IssueDescription);

public record DeleteAccountRequest(string? Password);
