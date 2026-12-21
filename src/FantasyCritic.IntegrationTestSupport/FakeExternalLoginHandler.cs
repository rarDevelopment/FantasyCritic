using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FantasyCritic.IntegrationTests;

/// <summary>
/// A stand-in external login provider, so tests can run the real link-a-login chain of redirects. Web registers the real
/// providers only in production.
/// </summary>
/// <remarks>
/// <para>
/// The challenge redirects straight to the callback path with the protected state, standing in for the provider's
/// sign-in page. The test follows that redirect, adding <c>key=...</c> for the provider's id of the person who signed in,
/// or <c>error=access_denied</c> to cancel. The handler then does what a real one does: on success it signs in to the
/// external cookie and redirects to where the challenge said to return; on failure it raises
/// <see cref="RemoteAuthenticationEvents.OnRemoteFailure"/>.
/// </para>
/// <para>
/// There is no correlation cookie: a real one is <c>Secure</c>, and the test server is plain HTTP. The state still
/// can't be forged, since it is protected by the app's data protection keys.
/// </para>
/// </remarks>
public sealed class FakeExternalLoginHandler : RemoteAuthenticationHandler<FakeExternalLoginOptions>
{
    public const string SchemeName = "FakeProvider";
    public const string DisplayName = "Fake Provider";
    public const string CallbackPath = "/signin-fake";

    private readonly PropertiesDataFormat _stateFormat;

    public FakeExternalLoginHandler(IOptionsMonitor<FakeExternalLoginOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        IDataProtectionProvider dataProtection)
        : base(options, logger, encoder)
    {
        _stateFormat = new PropertiesDataFormat(dataProtection.CreateProtector(nameof(FakeExternalLoginHandler)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var state = _stateFormat.Protect(properties);
        Response.Redirect($"{CallbackPath}?state={UrlEncoder.Encode(state)}");
        return Task.CompletedTask;
    }

    protected override Task<HandleRequestResult> HandleRemoteAuthenticateAsync()
    {
        var properties = _stateFormat.Unprotect(Request.Query["state"]);
        if (properties is null)
        {
            return Task.FromResult(HandleRequestResult.Fail("The state was missing or invalid."));
        }

        if (!string.IsNullOrEmpty(Request.Query["error"]))
        {
            return Task.FromResult(HandleRequestResult.Fail($"The provider answered {Request.Query["error"]}.", properties));
        }

        string? key = Request.Query["key"];
        if (string.IsNullOrEmpty(key))
        {
            return Task.FromResult(HandleRequestResult.Fail("The provider gave no key.", properties));
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, key), new Claim(ClaimTypes.Name, $"fake-{key}")],
            Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, Scheme.Name);
        return Task.FromResult(HandleRequestResult.Success(ticket));
    }
}

public sealed class FakeExternalLoginOptions : RemoteAuthenticationOptions
{
    public FakeExternalLoginOptions()
    {
        CallbackPath = new PathString(FakeExternalLoginHandler.CallbackPath);
        Events = new RemoteAuthenticationEvents();
    }
}
