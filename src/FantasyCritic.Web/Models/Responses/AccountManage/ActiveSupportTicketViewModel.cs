using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Web.Models.Responses.AccountManage;

public record ActiveSupportTicketViewModel(string VerificationCode, string IssueDescription, bool OpenedByUser)
{
    public ActiveSupportTicketViewModel(SupportTicket ticket)
        : this(SupportTicket.FormatVerificationCodeForDisplay(ticket.VerificationCode), ticket.IssueDescription, ticket.OpenedByUser)
    {
    }
}
