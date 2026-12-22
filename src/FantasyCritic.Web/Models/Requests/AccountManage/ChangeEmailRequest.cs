using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

public record ChangeEmailRequest([Required][EmailAddress][Display(Name = "New email")] string NewEmail);
