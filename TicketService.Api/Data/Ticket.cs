using TicketService.Api.Enums;

namespace TicketService.Api.Data;

public class Ticket
{
    public required string TicketId { get; set; }
    public required string CustomerId { get; set; }
    public required string Subject { get; set; }
    public TicketStatus Status { get; set; }

    /// <summary>The occurredAt of the last applied event, in UTC. Not the server time.</summary>
    public DateTime UpdatedAt { get; set; }
}
