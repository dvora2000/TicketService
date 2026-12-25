using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TicketService.Tests;

public class DuplicateEventTests
{
    [Fact]
    public async Task SameEventId_SentTwice_DoesNotChangeTheTicketAgain()
    {
        // A real SQLite file of its own, so the database constraints apply.
        var path = Path.Combine(Path.GetTempPath(), $"ticket-test-{Guid.NewGuid():N}.db");

        try
        {
            await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
                builder.UseSetting("ConnectionStrings:Default", $"Data Source={path};Pooling=False"));
            var client = app.CreateClient();

            await Post(client, new
            {
                eventId = "evt-1", ticketId = "T-1", type = "Created", status = "Open",
                customerId = "C-1", subject = "Subject", occurredAt = "2026-10-20T10:00:00Z"
            });
            await Post(client, new
            {
                eventId = "evt-2", ticketId = "T-1", type = "StatusChanged", status = "InProgress",
                occurredAt = "2026-10-20T11:00:00Z"
            });

            // Same eventId with a newer time and another status: it must be ignored.
            await Post(client, new
            {
                eventId = "evt-2", ticketId = "T-1", type = "StatusChanged", status = "Resolved",
                occurredAt = "2026-10-20T12:00:00Z"
            });

            var ticket = await client.GetFromJsonAsync<JsonObject>("/api/tickets/T-1");

            Assert.Equal("InProgress", (string?)ticket!["status"]);
            Assert.Equal("2026-10-20T11:00:00Z", (string?)ticket["updatedAt"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task Post(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/ticket-events", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
