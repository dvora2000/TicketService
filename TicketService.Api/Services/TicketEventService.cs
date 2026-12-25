using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TicketService.Api.Contracts;
using TicketService.Api.Data;
using TicketService.Api.Enums;

namespace TicketService.Api.Services;

public class TicketEventService(AppDbContext db, ILogger<TicketEventService> logger)
{
    private const int MaxAttempts = 3;
    private const int SqlitePrimaryKeyViolation = 1555;
    private const int SqliteUniqueViolation = 2067;

    public async Task<TicketEventResult> ProcessAsync(
        TicketEventRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Received event {EventId} for ticket {TicketId}", request.EventId, request.TicketId);

        var error = Validate(request);
        if (error is not null)
        {
            logger.LogWarning("Invalid event {EventId} for ticket {TicketId}: {Error}",
                request.EventId, request.TicketId, error);
            return new TicketEventResult(TicketEventOutcome.Invalid, error);
        }

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await ApplyAsync(request, cancellationToken);
                }
                catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
                {
                    // Another event changed the ticket after we read it: check the rules again.
                    db.ChangeTracker.Clear();
                }
                catch (DbUpdateException exception) when (IsUniqueViolation(exception))
                {
                    // Another request saved the same event or ticket first.
                    db.ChangeTracker.Clear();

                    if (await EventExistsAsync(request.EventId!, cancellationToken))
                    {
                        return Duplicate(request);
                    }

                    if (request.Type == EventType.Created
                        && await db.Tickets.AnyAsync(t => t.TicketId == request.TicketId, cancellationToken))
                    {
                        return TicketExists(request);
                    }

                    throw;
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Failed to process event {EventId} for ticket {TicketId}",
                request.EventId, request.TicketId);
            throw;
        }
    }

    public async Task<TicketResponse?> GetTicketAsync(string ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await db.Tickets.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);

        if (ticket is null)
        {
            logger.LogWarning("Ticket {TicketId} not found", ticketId);
            return null;
        }

        return new TicketResponse(
            ticket.TicketId, ticket.CustomerId, ticket.Subject, ticket.Status, ticket.UpdatedAt);
    }

    private static string? Validate(TicketEventRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.EventId)) return "eventId is required.";
        if (string.IsNullOrWhiteSpace(request.TicketId)) return "ticketId is required.";
        if (request.Type is not { } type || !Enum.IsDefined(type)) return "type is missing or unknown.";
        if (request.Status is not { } status || !Enum.IsDefined(status)) return "status is missing or unknown.";
        if (request.OccurredAt is null) return "occurredAt is required.";

        if (type == EventType.Created)
        {
            if (status != TicketStatus.Open) return "A Created event must have status Open.";
            if (string.IsNullOrWhiteSpace(request.CustomerId)) return "customerId is required for a Created event.";
            if (string.IsNullOrWhiteSpace(request.Subject)) return "subject is required for a Created event.";
        }
        else if (status == TicketStatus.Open)
        {
            return "A StatusChanged event must have status InProgress or Resolved.";
        }

        return null;
    }

    // Expects a validated request. The order of the checks matters.
    private async Task<TicketEventResult> ApplyAsync(TicketEventRequest request, CancellationToken cancellationToken)
    {
        var eventId = request.EventId!;
        var ticketId = request.TicketId!;
        var status = request.Status!.Value;
        var occurredAt = ToUtc(request.OccurredAt!.Value);

        // Read the ticket before checking the event. Both are saved together, so if a parallel copy of this
        // event created the ticket we just read, the check below is sure to see the event too.
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);

        // Only a shortcut: the primary key on EventId is the real guard.
        if (await EventExistsAsync(eventId, cancellationToken))
        {
            return Duplicate(request);
        }

        var outcome = TicketEventOutcome.Processed;

        if (request.Type == EventType.Created)
        {
            if (ticket is not null)
            {
                return TicketExists(request);
            }

            db.Tickets.Add(new Ticket
            {
                TicketId = ticketId,
                CustomerId = request.CustomerId!,
                Subject = request.Subject!,
                Status = status,
                UpdatedAt = occurredAt
            });
        }
        else if (ticket is null)
        {
            // The event is not saved, so the CRM can send it again.
            logger.LogWarning("Ticket {TicketId} not found for event {EventId}", ticketId, eventId);
            return new TicketEventResult(TicketEventOutcome.TicketNotFound);
        }
        else if (occurredAt < ticket.UpdatedAt)
        {
            outcome = TicketEventOutcome.Stale;
        }
        else
        {
            ticket.Status = status;
            ticket.UpdatedAt = occurredAt;

            // Write the status even if it matches what we read: an event with the same time may have changed
            // it since, without changing UpdatedAt, so the concurrency check would not notice.
            db.Entry(ticket).Property(t => t.Status).IsModified = true;
        }

        db.Events.Add(new ProcessedEvent { EventId = eventId, TicketId = ticketId });

        // One call, so the event and the ticket change are saved in the same transaction.
        await db.SaveChangesAsync(cancellationToken);

        if (outcome == TicketEventOutcome.Stale)
        {
            logger.LogWarning("Stale event {EventId} saved, ticket {TicketId} left unchanged", eventId, ticketId);
        }
        else
        {
            logger.LogInformation("Processed event {EventId} for ticket {TicketId}", eventId, ticketId);
        }

        return new TicketEventResult(outcome);
    }

    private Task<bool> EventExistsAsync(string eventId, CancellationToken cancellationToken) =>
        db.Events.AnyAsync(e => e.EventId == eventId, cancellationToken);

    private TicketEventResult Duplicate(TicketEventRequest request)
    {
        logger.LogInformation("Duplicate event {EventId} for ticket {TicketId} ignored",
            request.EventId, request.TicketId);
        return new TicketEventResult(TicketEventOutcome.Duplicate);
    }

    private TicketEventResult TicketExists(TicketEventRequest request)
    {
        logger.LogWarning("Ticket {TicketId} already exists, event {EventId} rejected",
            request.TicketId, request.EventId);
        return new TicketEventResult(TicketEventOutcome.TicketExists);
    }

    // A time without a zone is taken as UTC, not as the server's local time.
    private static DateTime ToUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: SqlitePrimaryKeyViolation or SqliteUniqueViolation
        };
}
