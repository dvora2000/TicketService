### 1. A significant prompt

> read claude.md and implement only the data stage: enums, entities, AppDbContext, SQLite registration and schema creation at startup. Status stored as text, UpdatedAt always UTC. No controllers or event logic yet. Show me a short plan first and wait for my approval.

I wanted the AI to work on one small stage at a time and to show me a plan first, so I could check the design and understand the code before anything was written.

### 2. Something I changed, and why

I asked a code-reviewer agent to review the AI-written code. It found a bug: when the same Created request is sent twice in parallel, one of them could get 409 instead of 200.

While the AI was fixing it, I stopped it and asked for a simpler solution without more files. The fix was to move one line, so the ticket is read before checking whether the event exists. I preferred this because it is less code and easier to explain.

### 3. How I checked that the code works

- An integration test (DuplicateEventTests) sends the same eventId twice and checks that the ticket doesn't change again.
- I ran the service locally, sent events with POST and checked the result with GET.
- A Stop hook runs `dotnet test` when Claude Code finishes with uncommitted C# changes.
- The code-reviewer agent also found a case where a newer status could be lost, and it was fixed.

### Before production

- API key authentication over HTTPS, so only the CRM can send events.
- Rate limiting against request floods.
