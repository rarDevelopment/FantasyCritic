using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Account;

/// <summary>A ticket support closes shows among the user's resolved tickets, with support's notes if it left any.</summary>
[TestFixture]
public class SupportTicketResolvedHistoryTests : IntegrationTestBase
{
    [Test]
    public async Task ClosedSupportTicket_ResolutionNotes_AppearInTheUsersResolvedTickets()
    {
        var issueDescription = "I cannot log in to my account anymore.";
        var resolutionNotes = "Your account email has been verified. You should be able to log in now.";
        using var userSession = await NewUserWithTicketAsync(issueDescription);

        await CloseTicketAsAdminAsync(userSession, resolutionNotes);
        var tickets = await userSession.AccountManage.SupportTicketsAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tickets.ActiveTicket, Is.Null);
            Assert.That(tickets.ResolvedTickets, Has.Count.EqualTo(1));
            Assert.That(tickets.ResolvedTickets.Single().IssueDescription, Is.EqualTo(issueDescription));
            Assert.That(tickets.ResolvedTickets.Single().ResolutionNotes, Is.EqualTo(resolutionNotes));
        }
    }

    [Test]
    public async Task ClosedSupportTicket_WithNoResolutionNotes_HasNoNotes()
    {
        using var userSession = await NewUserWithTicketAsync("Please reset my two-factor authentication setup.");

        await CloseTicketAsAdminAsync(userSession, null);
        var tickets = await userSession.AccountManage.SupportTicketsAsync();

        Assert.That(tickets.ResolvedTickets.Single().ResolutionNotes, Is.Null.Or.Empty,
            "The page shows its empty-state message for a ticket without notes.");
    }

    private async Task<ApiSession> NewUserWithTicketAsync(string issueDescription)
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        await session.UseAccountManageAntiforgeryAsync();
        await session.AccountManage.OpenSupportTicketAsync(new SupportTicketIssueRequest { IssueDescription = issueDescription });
        return session;
    }

    private async Task CloseTicketAsAdminAsync(ApiSession userSession, string? resolutionNotes)
    {
        var me = await userSession.Account.CurrentUserAsync();

        using var adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(adminSession);
        var activeTickets = await adminSession.Admin.GetActiveSupportTicketsAsync();
        var ticket = FindTicketForUser(activeTickets, me.UserID);

        await adminSession.Admin.CloseSupportTicketAsync(new CloseSupportTicketRequest
        {
            SupportTicketID = ticket.SupportTicketID,
            ResolutionNotes = resolutionNotes,
        });
    }

    private static SupportTicketAdminListEntryViewModel FindTicketForUser(
        ICollection<SupportTicketAdminListEntryViewModel> tickets,
        System.Guid userID)
    {
        foreach (var ticket in tickets)
        {
            if (ticket.UserID == userID)
            {
                return ticket;
            }
        }

        throw new AssertionException($"Expected an active support ticket for user {userID}.");
    }
}
