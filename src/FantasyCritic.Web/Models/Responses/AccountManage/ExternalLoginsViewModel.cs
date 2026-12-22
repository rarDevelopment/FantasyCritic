namespace FantasyCritic.Web.Models.Responses.AccountManage;

public record ExternalLoginsViewModel(
    IReadOnlyList<ExternalLoginViewModel> CurrentLogins,
    IReadOnlyList<ExternalProviderViewModel> OtherProviders,
    bool CanRemoveLogins);
