using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

public class SetPasswordRequest
{
    [Required]
    [Display(Name = "New password")]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
    public required string NewPassword { get; init; }

    [Compare(nameof(NewPassword), ErrorMessage = "The new password and confirmation password do not match.")]
    public string? ConfirmPassword { get; init; }
}
