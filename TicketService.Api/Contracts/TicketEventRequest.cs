using TicketService.Api.Enums;

namespace TicketService.Api.Contracts;

// Everything is nullable so that a missing field is rejected instead of silently getting a default value.
public record TicketEventRequest(
    string? EventId,
    string? TicketId,
    EventType? Type,
    TicketStatus? Status,
    DateTime? OccurredAt,
    string? CustomerId,
    string? Subject);
