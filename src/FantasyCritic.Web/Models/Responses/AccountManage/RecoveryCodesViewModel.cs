namespace FantasyCritic.Web.Models.Responses.AccountManage;

/// <summary>New recovery codes, shown once. Null when verifying an authenticator left the existing codes in place.</summary>
public record RecoveryCodesViewModel(IReadOnlyList<string>? RecoveryCodes);
