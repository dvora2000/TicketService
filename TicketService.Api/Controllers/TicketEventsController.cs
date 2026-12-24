using Microsoft.AspNetCore.Mvc;
using TicketService.Api.Contracts;
using TicketService.Api.Services;

namespace TicketService.Api.Controllers;

[ApiController]
[Route("api/ticket-events")]
public class TicketEventsController(TicketEventService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(TicketEventRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ProcessAsync(request, cancellationToken);

        return result.Outcome switch
        {
            TicketEventOutcome.Processed or TicketEventOutcome.Duplicate or TicketEventOutcome.Stale => Ok(),
            TicketEventOutcome.Invalid => Problem(result.Error, statusCode: StatusCodes.Status400BadRequest),
            TicketEventOutcome.TicketNotFound => Problem("Ticket not found.", statusCode: StatusCodes.Status404NotFound),
            TicketEventOutcome.TicketExists => Problem("Ticket already exists.", statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException($"Unhandled outcome {result.Outcome}.")
        };
    }
}
