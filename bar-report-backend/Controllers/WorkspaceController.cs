using bar_report_backend.Data.Entities;
using bar_report_backend.Models;
using bar_report_backend.Models.Filters;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api")]
public sealed class WorkspaceController(WorkspaceService workspace) : ApiControllerBase
{
    [HttpGet("profile")]
    public Task<ProfileView> GetProfile() => workspace.GetProfile(ActorId);

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(ProfileRequest request)
    {
        await workspace.UpdateProfile(ActorId, request);
        return NoContent();
    }

    [HttpGet("tickets")]
    public Task<IReadOnlyList<TicketDto>> ListTickets([FromQuery] TicketFilter filter) =>
        workspace.ListTickets(ActorId, filter);

    [HttpGet("notifications")]
    public Task<IReadOnlyList<Notification>> ListNotifications([FromQuery] NotificationFilter filter) =>
        workspace.ListNotifications(ActorId, filter);

    [HttpPut("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid id)
    {
        await workspace.MarkNotificationRead(id, ActorId);
        return NoContent();
    }

    [HttpPut("notifications/read")]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        await workspace.MarkAllNotificationsRead(ActorId);
        return NoContent();
    }
}
