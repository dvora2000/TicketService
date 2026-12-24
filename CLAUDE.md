# TicketService

A small ASP.NET Core service that receives ticket events from an external CRM and keeps the current
state of each ticket. Take-home assignment: keep the code small, readable and easy to explain.

## Stack
- .NET 10, ASP.NET Core Web API with Controllers
- EF Core 10 + SQLite (local file), schema created at startup with `EnsureCreated`
- xUnit + `WebApplicationFactory` for integration tests

## Commands
- Build: `dotnet build`
- Test: `dotnet test`
- Run: `dotnet run --project TicketService.Api`

## Structure (TicketService.Api)
- `Controllers/` HTTP only: map the service result to a status code. No business logic.
- `Services/` `TicketEventService` holds all event-processing logic.
- `Contracts/` request and response DTOs. Never return EF entities from a controller.
- `Data/` `AppDbContext` and entities.
- `Enums/` `EventType { Created, StatusChanged }`, `TicketStatus { Open, InProgress, Resolved }`.

## Database
- `Tickets`: TicketId (PK), CustomerId, Subject, Status (stored as text), UpdatedAt (UTC)
- `Events`: EventId (PK), TicketId

Do not add columns or tables without asking.

## Endpoints
- `POST /api/ticket-events`
- `GET /api/tickets/{ticketId}` returns ticketId, customerId, subject, status, updatedAt; 404 if missing

## Event rules
Choose the handling by `type`. Check in this order:

1. Invalid request -> 400
   - Always required: eventId, ticketId, type, status, occurredAt
   - `Created`: status must be `Open`; customerId and subject are also required
   - `StatusChanged`: status must be `InProgress` or `Resolved`; customerId and subject are optional
     and never overwrite stored values
2. eventId already processed -> 200, no change (even if the body is different)
3. `Created` for an existing ticket -> 409, event not saved
4. `StatusChanged` for a missing ticket -> 404, event not saved, so the CRM can retry it
5. `StatusChanged` older than the ticket's `UpdatedAt` -> 200, save the event, leave the ticket unchanged
6. Otherwise create or update the ticket, save the event -> 200

`UpdatedAt` is the event's `occurredAt`, not the server time.
Moving from `Resolved` back to `InProgress` is allowed.

## Idempotency
- The event and the ticket change are saved in one transaction: a single `SaveChangesAsync`.
- The primary key on `Events.EventId` is the real guard. The lookup before saving is only a shortcut.
- If the save fails on a unique constraint, look again with a clean context state: event exists -> 200
  duplicate; ticket exists -> 409. Any other failure must surface as 500, never as success.

## Logging
- Built-in `ILogger`, console only, structured placeholders. Include EventId and TicketId.
- Information: received, processed, duplicate. Warning: stale event, 400, 404, 409. Error: unexpected, 500.
- Never log customerId or subject.
- Exception: a request that cannot be parsed has no EventId or TicketId to log. Log only the names of
  the bad fields, never values or error messages. A parsed but invalid request still logs both ids.

## Out of scope
RabbitMQ, outbox, workers, Docker, CI/CD, authentication, UI, Oracle, Elasticsearch. Do not add them.

## Working rules
- Do only the stage you were asked for, then stop and summarize what changed and why.
- Ask before adding a NuGet package or departing from a rule above.
- Never weaken, skip or delete a test to make it pass.
- `ANSWERS.md` was written without AI, as the assignment requires. Do not edit, review or comment on it.
- `AI_USAGE.md` is written by the developer. Do not write to it unless asked.
