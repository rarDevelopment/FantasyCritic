using System.ComponentModel.DataAnnotations;

namespace FantasyCritic.Web.Models.Requests.AccountManage;

/// <summary>Names the provider only: the server finds the login among the signed-in user's own.</summary>
public record RemoveExternalLoginRequest([Required] string LoginProvider);
