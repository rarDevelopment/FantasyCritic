using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

public record VerifyAuthenticatorRequest(
    [Required][Display(Name = "Verification Code")][StringLength(7, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)] string Code);
