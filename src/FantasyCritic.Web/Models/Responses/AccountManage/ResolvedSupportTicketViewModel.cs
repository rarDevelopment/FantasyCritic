using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Web.Models.Responses.AccountManage;

public record ResolvedSupportTicketViewModel(Instant OpenedAt, Instant ClosedAt, string IssueDescription, string? ResolutionNotes)
{
    public ResolvedSupportTicketViewModel(SupportTicket ticket)
        : this(ticket.OpenedAt, ticket.ClosedAt!.Value, ticket.IssueDescription, ticket.ResolutionNotes)
    {
    }
}
