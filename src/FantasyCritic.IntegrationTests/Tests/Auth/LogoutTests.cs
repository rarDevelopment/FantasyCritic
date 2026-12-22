using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Auth;

/// <summary>
/// Logging out is one form post to /Account/Logout, which signs out and goes home. It is a page navigation, not part of
/// the API, so these tests post to the path itself.
/// </summary>
[TestFixture]
public class LogoutTests : IntegrationTestBase
{
    private const string LogoutPath = "/Account/Logout";

    [Test]
    public async Task Logout_WithTheToken_SignsOutAndGoesHome()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        await session.UseAccountManageAntiforgeryAsync();

        var response = await session.PostFormAsync(LogoutPath, new Dictionary<string, string>());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo("/"));
        }

        Assert.That(async () => await session.Account.CurrentUserAsync(),
            Throws.InstanceOf<ApiException>().With.Property(nameof(ApiException.StatusCode)).EqualTo(401));
    }

    [Test]
    public async Task Logout_WithoutTheToken_KeepsTheUserSignedIn()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var response = await session.PostFormAsync(LogoutPath, new Dictionary<string, string>());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var user = await session.Account.CurrentUserAsync();
        Assert.That(user.EmailAddress, Is.EqualTo(email).IgnoreCase);
    }

    [Test]
    public async Task Logout_WhenAlreadySignedOut_GoesHome()
    {
        using var session = new ApiSession(Factory);

        var response = await session.PostFormAsync(LogoutPath, new Dictionary<string, string>());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo("/"));
        }
    }

    [Test]
    public async Task OldLogoutPage_GoesHome()
    {
        using var session = new ApiSession(Factory);

        var response = await session.GetAsync(LogoutPath);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo("/"));
        }
    }
}
