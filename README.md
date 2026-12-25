# TicketService

A small ASP.NET Core service that receives ticket events from an external CRM and keeps the current
state of each ticket.

## Run

Requires the .NET 10 SDK.

```
dotnet run --project TicketService.Api
```

The service listens on `http://localhost:5096`. The SQLite file `tickets.db` is created at startup.
Sample requests are in `TicketService.Api/TicketService.Api.http`.

```
dotnet test
```

## Endpoints

`POST /api/ticket-events`

```json
{
  "eventId": "evt-1001",
  "ticketId": "T-501",
  "customerId": "C-100",
  "type": "Created",
  "status": "Open",
  "subject": "Customer cannot log in",
  "occurredAt": "2026-10-20T10:30:00Z"
}
```

| Case | Response |
|---|---|
| Event applied | 200 |
| `eventId` already processed | 200, nothing changes |
| `StatusChanged` older than the ticket's last update | 200, event saved, ticket unchanged |
| Invalid request | 400 |
| `StatusChanged` for a missing ticket | 404, event not saved so it can be retried |
| `Created` for an existing ticket | 409 |

`GET /api/tickets/{ticketId}` returns `ticketId`, `customerId`, `subject`, `status` and `updatedAt`,
or 404.

## Design

- **Idempotency:** the primary key on `Events.EventId` guarantees it in the database. The event and the
  ticket change are saved in one transaction.
- **Concurrency:** `UpdatedAt` is a concurrency token. On a conflict the rules are checked again, so an
  older event does not overwrite a newer one.
- **Time:** `updatedAt` is the event's `occurredAt` in UTC. A time without a zone is treated as UTC.
- **Logging:** `customerId` and `subject` are never written by the application's log messages.

## Completed

Both endpoints, validation, database-level idempotency, and one integration test showing that a
repeated `eventId` does not change the ticket again.

Part A answers are in `ANSWERS.md`, and the AI usage notes are in `AI_USAGE.md`.

## Known limitations

- There is only one automated test. It does not cover validation, the other status codes or parallel
  requests.
- After 3 concurrency conflicts in a row on the same ticket, the request fails with 500. Nothing is
  saved, so it can be sent again.
- A `ticketId` containing `/` is accepted, but probably cannot be fetched with `GET`.
- A request that cannot be parsed is logged with the bad field names only, without `eventId` or
  `ticketId`.
- Only the `eventId` and `ticketId` of an event are stored, not the whole event.
- The schema is created with `EnsureCreated`. After a schema change, delete `tickets.db`.
- There is no authentication or HTTPS.
