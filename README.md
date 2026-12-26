# TicketService

A small ASP.NET Core service that receives support ticket events from an external customer relationship management (CRM) system and keeps track of the current state of each ticket.

## Prerequisites

You need the **.NET 10 SDK** installed on your computer. This is the tool that allows you to build and run this service. Download it from [dotnet.microsoft.com](https://dotnet.microsoft.com/download).

To verify it's installed, open a terminal and run:
```
dotnet --version
```

## Building the project

Open a terminal, navigate to the folder containing this project, and run:

```
dotnet build
```

This command compiles the code and checks for errors. If you see "Build succeeded", you're ready to go.

## Running the service

In your terminal, run:

```
dotnet run --project TicketService.Api
```

You should see output that says the service is listening on `http://localhost:5096`. The service creates a SQLite database file called `tickets.db` in the `TicketService.Api` folder. This file stores all ticket information.

**To stop the service:** Press `Ctrl+C` in the terminal.

### Testing the service

**You need a second terminal window** to test the running service. Open a new terminal while the service is still running.

The service accepts ticket events (like "ticket created" or "status changed") through its API. You don't need any special tools—just your terminal.

**On Windows (PowerShell):**

Create a new ticket:
```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5096/api/ticket-events -ContentType 'application/json' -Body '{"eventId":"evt-1001","ticketId":"T-501","customerId":"C-100","type":"Created","status":"Open","subject":"Customer cannot log in","occurredAt":"2026-10-20T10:30:00Z"}'
```

Then retrieve that ticket:
```powershell
Invoke-RestMethod http://localhost:5096/api/tickets/T-501
```

**On macOS or Linux (Bash/curl):**

Create a new ticket:
```bash
curl -i -X POST http://localhost:5096/api/ticket-events -H 'Content-Type: application/json' -d '{"eventId":"evt-1001","ticketId":"T-501","customerId":"C-100","type":"Created","status":"Open","subject":"Customer cannot log in","occurredAt":"2026-10-20T10:30:00Z"}'
```

Then retrieve that ticket:
```bash
curl -i http://localhost:5096/api/tickets/T-501
```

**What these commands do:**
- The first command creates a new ticket in the system
- The second command fetches that ticket back to verify it was created

You should see a response with status code `200` (success). If the response shows the ticket details, everything is working correctly.

### Running the automated tests

The project includes automated tests to verify the service works correctly. To run them:

1. **Stop the running service** by pressing `Ctrl+C` in the service terminal (the first one)
2. In any terminal, run:

```
dotnet test
```

This command runs all tests and shows you which ones passed or failed. If all tests pass, you'll see "Test Run Successful" at the end.

## API Endpoints

### 1. Create or update a ticket: `POST /api/ticket-events`

This endpoint receives events from your CRM system. Each event describes something that happened to a ticket (like "ticket was created" or "status was changed").

**What to send (JSON format):**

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

**Field explanations:**
- `eventId`: A unique identifier for this event (e.g., "evt-1001"). Must be unique across all events.
- `ticketId`: The ticket this event is about (e.g., "T-501").
- `customerId`: The customer who reported the issue (e.g., "C-100").
- `type`: Either `"Created"` (new ticket) or `"StatusChanged"` (ticket status updated).
- `status`: The ticket's status - `"Open"` (needs work), `"InProgress"` (someone is working on it), or `"Resolved"` (done).
- `subject`: Short description of the issue (only required for "Created" events).
- `occurredAt`: When this event happened (UTC time, format: `YYYY-MM-DDTHH:MM:SSZ`).

**What can go wrong (and what the service responds):**

| Situation | Response Code | What it means |
|---|---|---|
| Event successfully created or ticket updated | `200` | Everything worked |
| This `eventId` was already processed before | `200` | No change made (the system prevents duplicates) |
| Event is older than the ticket's last update | `200` | Event saved for record-keeping, but ticket stays unchanged |
| Missing or invalid fields | `400` | The request is malformed (missing required fields, wrong format, etc.) |
| Trying to change status of a ticket that doesn't exist | `404` | Cannot proceed—the CRM should retry this event later |
| Trying to create a ticket that already exists | `409` | Cannot proceed—this ticket is already in the system |

### 2. Retrieve a ticket: `GET /api/tickets/{ticketId}`

This endpoint fetches the current state of a ticket.

**Example:** `GET http://localhost:5096/api/tickets/T-501`

**What you get back (success response):**

```json
{
  "ticketId": "T-501",
  "customerId": "C-100",
  "subject": "Customer cannot log in",
  "status": "Open",
  "updatedAt": "2026-10-20T10:30:00Z"
}
```

**What can go wrong:**
- **`404` (Not Found):** The ticket with that ID doesn't exist in the system.

## How it works

### Preventing duplicates (Idempotency)

If the same event is sent twice (which can happen if the CRM retries), the service only processes it once. Here's how:

- Each event has a unique `eventId`
- The database requires all `eventId` values to be unique
- The event and ticket changes are saved together in one database transaction (all or nothing)

This means if the CRM sends the same event again, the service will return success without making any changes.

### Handling simultaneous updates (Concurrency)

If two events arrive at almost the same time (e.g., one person marks a ticket "In Progress" while another marks it "Resolved"), the service uses the `updatedAt` timestamp to decide which one wins.

- The service tracks when each ticket was last updated
- When a new event arrives, it checks if the new event is newer than the ticket's current state
- Older events are saved for record-keeping but don't change the ticket

### Time zones

All times use UTC (Coordinated Universal Time). If you send a time without a time zone, it's treated as UTC.

### Privacy & Security

Customer IDs and ticket subjects are never written to log files. This protects customer privacy.

## What's completed

✅ Both endpoints working (`POST /api/ticket-events` and `GET /api/tickets/{ticketId}`)  
✅ Request validation (checks for missing or invalid fields)  
✅ Database-level duplicate prevention  
✅ One automated test showing duplicate events are handled correctly  

Documentation: See `ANSWERS.md` for implementation details and `AI_USAGE.md` for how AI was used.

## Known limitations

**Testing:**
- Only one automated test exists. It doesn't cover all error cases or test what happens when requests arrive simultaneously.

**Concurrency:**
- If the same ticket gets 3 conflicting simultaneous updates in a row, the request fails with error `500`. Nothing is saved, so it can be resent and will work on the next attempt.

**Data:**
- Ticket IDs with forward slashes (`/`) are allowed in the database but cannot be retrieved with the `GET` endpoint.
- Only the `eventId` and `ticketId` are stored in the events table—the full event details are not saved.

**Administration:**
- The database table structure is created automatically at startup with `EnsureCreated`. If you change the table structure, you must delete the `tickets.db` file and restart the service to recreate it.

**Security:**
- There is no user authentication. Anyone can access the endpoints.
- HTTPS is not configured. Use HTTP only for local testing.

**Performance:**
- Requests that cannot be parsed are logged with field names only, not values or error details.
- For handling high volumes of events, consider using a message queue (like RabbitMQ) in future versions.
