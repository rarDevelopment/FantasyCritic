using FantasyCritic.Web.Utilities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FantasyCritic.IntegrationTests;

/// <summary>
/// The test host with <see cref="FakeExternalLoginHandler"/> as an external login provider, failing to the same
/// <see cref="ExternalLoginFailure"/> handler the real providers use. A factory of its own, so other tests' pages don't
/// list a provider that isn't real.
/// </summary>
public sealed class ExternalLoginWebApplicationFactory : FantasyCriticWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddAuthentication()
            .AddRemoteScheme<FakeExternalLoginOptions, FakeExternalLoginHandler>(
                FakeExternalLoginHandler.SchemeName,
                FakeExternalLoginHandler.DisplayName,
                options => options.Events.OnRemoteFailure = ExternalLoginFailure.Handle));
    }
}
