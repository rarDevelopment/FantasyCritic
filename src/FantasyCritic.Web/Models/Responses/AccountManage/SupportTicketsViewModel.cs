namespace FantasyCritic.Web.Models.Responses.AccountManage;

public record SupportTicketsViewModel(ActiveSupportTicketViewModel? ActiveTicket, IReadOnlyList<ResolvedSupportTicketViewModel> ResolvedTickets);
