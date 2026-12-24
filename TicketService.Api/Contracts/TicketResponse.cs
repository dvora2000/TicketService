using TicketService.Api.Enums;

namespace TicketService.Api.Contracts;

public record TicketResponse(
    string TicketId,
    string CustomerId,
    string Subject,
    TicketStatus Status,
    DateTime UpdatedAt);
