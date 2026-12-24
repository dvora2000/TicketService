namespace TicketService.Api.Data;

public class ProcessedEvent
{
    public required string EventId { get; set; }
    public required string TicketId { get; set; }
}
