namespace FantasyCritic.Web.Models.Responses.AccountManage;

/// <summary>The authenticator key, formatted for reading, and the otpauth URI its QR code shows. A secret: never cached.</summary>
public record AuthenticatorSetupViewModel(string SharedKey, string AuthenticatorUri);
