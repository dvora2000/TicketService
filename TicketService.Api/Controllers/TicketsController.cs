using Microsoft.AspNetCore.Mvc;
using TicketService.Api.Contracts;
using TicketService.Api.Services;

namespace TicketService.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public class TicketsController(TicketEventService service) : ControllerBase
{
    [HttpGet("{ticketId}")]
    public async Task<ActionResult<TicketResponse>> Get(string ticketId, CancellationToken cancellationToken)
    {
        var ticket = await service.GetTicketAsync(ticketId, cancellationToken);

        return ticket is null ? NotFound() : ticket;
    }
}
