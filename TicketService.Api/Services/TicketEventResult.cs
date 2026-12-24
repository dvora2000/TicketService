namespace TicketService.Api.Services;

public enum TicketEventOutcome
{
    Processed,
    Duplicate,
    Stale,
    Invalid,
    TicketExists,
    TicketNotFound
}

/// <param name="Error">Set only when the outcome is Invalid.</param>
public record TicketEventResult(TicketEventOutcome Outcome, string? Error = null);
