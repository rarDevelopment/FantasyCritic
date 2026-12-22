namespace FantasyCritic.Web.Models.Responses.AccountManage;

public record TwoFactorStatusViewModel(bool HasAuthenticator, bool IsTwoFactorEnabled, bool IsMachineRemembered, int RecoveryCodesLeft);
