using FantasyCritic.Web.Controllers.API;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FantasyCritic.Web.Utilities;

/// <summary>
/// Sends a failed or cancelled external sign-in back to the page it started from with a message, instead of the error page.
/// A signed-in user was linking a login from Manage Account; anyone else was logging in.
/// </summary>
/// <remarks>
/// A failed link returns to the External Logins page with the outcome in the query string, a failed sign-in to the
/// Login page with a message.
/// </remarks>
public static class ExternalLoginFailure
{
    public static async Task Handle(RemoteFailureContext context)
    {
        var httpContext = context.HttpContext;
        var providerName = context.Scheme.DisplayName ?? context.Scheme.Name;

        var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ExternalLoginFailure));
        logger.LogWarning("External sign-in with {Provider} failed: {FailureMessage}", context.Scheme.Name, context.Failure?.Message);

        var applicationCookie = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        bool linkingLogin = applicationCookie.Succeeded;
        if (linkingLogin)
        {
            context.Response.Redirect(AccountLinkLoginController.ResultUrl(AccountLinkLoginController.Outcome.Failed, context.Scheme.Name));
            context.HandleResponse();
            return;
        }

        var tempData = httpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(httpContext);
        tempData["ErrorMessage"] = $"Signing in with {providerName} was cancelled or could not be completed. Please try again.";
        tempData.Save();
        context.Response.Redirect("/Account/Login");
        context.HandleResponse();
    }
}
