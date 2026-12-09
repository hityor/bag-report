using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/tickets")]
public sealed class BugReportController(BugReportService bugs) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TicketDto>> Create(CreateBugRequest request)
    {
        var ticket = await bugs.CreateBug(request, ActorId);
        return CreatedAtAction(nameof(Get), new { ticketId = ticket.Id }, TicketDto.From(ticket));
    }

    [HttpGet("{ticketId:guid}")]
    public Task<TicketDto> Get(Guid ticketId) => bugs.Get(ticketId, ActorId);
}
