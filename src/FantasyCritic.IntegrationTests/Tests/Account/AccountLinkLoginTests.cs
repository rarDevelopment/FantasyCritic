using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Account;

/// <summary>
/// Linking an external login from Manage Account: the form POST that goes to the provider, the provider's return, and
/// the callback that adds the login, run through <see cref="FakeExternalLoginHandler"/>.
/// </summary>
/// <remarks>
/// These requests are page navigations rather than API calls, so they aren't in the generated client and go by path.
/// </remarks>
[TestFixture]
public class AccountLinkLoginTests : IntegrationTestBase
{
    private const string LinkLoginPath = "/api/AccountManage/LinkLogin";
    private const string CallbackPath = "/api/AccountManage/LinkLoginCallback";
    private const string ResultPage = "/manage-account/external-logins";
    private const string Provider = FakeExternalLoginHandler.SchemeName;

    private readonly List<ApiSession> _sessions = [];

    protected override FantasyCriticWebApplicationFactory CreateFactory() => new ExternalLoginWebApplicationFactory();

    [TearDown]
    public void DisposeSessions()
    {
        _sessions.ForEach(session => session.Dispose());
        _sessions.Clear();
    }

    [Test]
    public async Task Link_AddsTheLogin()
    {
        var (email, session) = await NewSignedInSession();
        var before = await session.AccountManage.ExternalLoginsAsync();

        var result = await LinkThroughProvider(session, $"key={NewKey()}");
        var after = await session.AccountManage.ExternalLoginsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before.OtherProviders.Select(x => x.Name), Does.Contain(Provider), "The provider should be offered before linking.");
            Assert.That(result, Is.EqualTo($"{ResultPage}?outcome=added"));
            Assert.That(await GetLoginProviders(email), Is.EqualTo(new[] { Provider }));
            Assert.That(after.CurrentLogins.Select(x => x.LoginProvider), Is.EqualTo(new[] { Provider }));
            Assert.That(after.OtherProviders.Select(x => x.Name), Does.Not.Contain(Provider), "A linked provider isn't offered again.");
        }
    }

    [Test]
    public async Task Link_ALoginAnotherAccountHas_IsNotAdded()
    {
        var key = NewKey();
        var (_, first) = await NewSignedInSession();
        var (secondEmail, second) = await NewSignedInSession();

        var firstResult = await LinkThroughProvider(first, $"key={key}");
        var secondResult = await LinkThroughProvider(second, $"key={key}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstResult, Is.EqualTo($"{ResultPage}?outcome=added"));
            Assert.That(secondResult, Is.EqualTo($"{ResultPage}?outcome=not-added"));
            Assert.That(await GetLoginProviders(secondEmail), Is.Empty);
        }
    }

    [Test]
    public async Task Link_CancelledAtTheProvider_ReturnsToThePageWithTheProvider()
    {
        var (email, session) = await NewSignedInSession();

        var challenge = await StartLink(session);
        var providerReturn = await session.GetAsync($"{Location(challenge)}&error=access_denied");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(providerReturn.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Location(providerReturn), Is.EqualTo($"{ResultPage}?outcome=failed&provider={Provider}"));
            Assert.That(await GetLoginProviders(email), Is.Empty);
        }
    }

    [Test]
    public async Task Link_FinishedInAnotherUsersBrowser_IsNotLinkedToEitherAccount()
    {
        var (startedByEmail, startedBy) = await NewSignedInSession();
        var (finishedByEmail, finishedBy) = await NewSignedInSession();

        // One user starts linking, and another finishes that sign-in in their own browser: the login-CSRF case.
        var challenge = await StartLink(startedBy);
        var providerReturn = await finishedBy.GetAsync($"{Location(challenge)}&key={NewKey()}");
        var callback = await finishedBy.GetAsync(Location(providerReturn));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Location(callback), Is.EqualTo($"{ResultPage}?outcome=failed&provider={Provider}"));
            Assert.That(await GetLoginProviders(startedByEmail), Is.Empty);
            Assert.That(await GetLoginProviders(finishedByEmail), Is.Empty);
        }
    }

    [Test]
    public async Task LinkLogin_WithoutAntiforgeryToken_IsRejected()
    {
        var (_, session) = await NewSignedInSession();

        var response = await StartLink(session, withAntiforgery: false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task LinkLogin_ForAProviderThatIsNotSetUp_IsRejected()
    {
        var (_, session) = await NewSignedInSession();

        var response = await StartLink(session, provider: "Google");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    /// <summary>
    /// Runs the whole chain: the form POST, the provider's return with <paramref name="providerAnswer"/>, and the
    /// callback. Answers where the callback sent the browser.
    /// </summary>
    private static async Task<string> LinkThroughProvider(ApiSession session, string providerAnswer)
    {
        var challenge = await StartLink(session);
        Assert.That(Location(challenge), Does.StartWith($"{FakeExternalLoginHandler.CallbackPath}?state="), "The POST should send the browser to the provider.");

        var providerReturn = await session.GetAsync($"{Location(challenge)}&{providerAnswer}");
        Assert.That(Location(providerReturn), Is.EqualTo(CallbackPath), "The provider's return should go on to the callback.");

        var callback = await session.GetAsync(CallbackPath);
        return Location(callback);
    }

    private static async Task<HttpResponseMessage> StartLink(ApiSession session, string provider = Provider, bool withAntiforgery = true)
    {
        var fields = new Dictionary<string, string> { ["provider"] = provider };
        if (withAntiforgery)
        {
            var token = await session.AccountManage.AntiforgeryTokenAsync();
            fields["__RequestVerificationToken"] = token.RequestToken;
        }

        return await session.PostFormAsync(LinkLoginPath, fields);
    }

    private static string Location(HttpResponseMessage response) =>
        response.Headers.Location?.OriginalString ?? throw new InvalidOperationException($"Expected a redirect, got {(int)response.StatusCode}.");

    private static string NewKey() => Guid.NewGuid().ToString("N");

    private async Task<(string email, ApiSession session)> NewSignedInSession()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        _sessions.Add(session);
        await session.RegisterAsync(email, password, displayName);
        Assert.That(await session.LoginAsync(email, password), Is.True, "The new user should be able to log in.");
        return (email, session);
    }

    private async Task<IReadOnlyList<string>> GetLoginProviders(string email)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<FantasyCriticUserManager>();
        var user = await userManager.FindByEmailAsync(email) ?? throw new InvalidOperationException($"No user {email}.");
        IList<UserLoginInfo> logins = await userManager.GetLoginsAsync(user);
        return logins.Select(x => x.LoginProvider).ToList();
    }
}
