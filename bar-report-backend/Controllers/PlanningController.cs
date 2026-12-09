using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/tickets/{ticketId:guid}")]
public sealed class PlanningController(PlanningService planning) : ApiControllerBase
{
    [HttpPut("team")]
    public async Task<IActionResult> AssignTeam(Guid ticketId, AssignTeamRequest request)
    {
        await planning.AssignTeam(ticketId, request.TeamId, ActorId);
        return NoContent();
    }

    [HttpPut("deadline")]
    public async Task<IActionResult> SetDeadline(Guid ticketId, DeadlineRequest request)
    {
        await planning.SetDeadline(ticketId, request.Deadline, ActorId);
        return NoContent();
    }

    [HttpPut("fix-order")]
    public async Task<IActionResult> SetFixOrder(Guid ticketId, FixOrderRequest request)
    {
        await planning.SetFixOrder(ticketId, request.Rank, request.Reason, ActorId);
        return NoContent();
    }

    [HttpPut("assignees")]
    public async Task<IActionResult> AssignDevelopers(Guid ticketId, AssignDevelopersRequest request)
    {
        await planning.AssignDevelopers(ticketId, request.DeveloperIds, ActorId);
        return NoContent();
    }
}
