using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

public record UpdateProfileRequest([Required][Display(Name = "Display Name")] string DisplayName);
