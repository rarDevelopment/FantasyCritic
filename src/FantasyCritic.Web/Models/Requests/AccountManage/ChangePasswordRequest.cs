using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

// A class, not a record like the others: Compare can't go on a record's constructor parameter.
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
