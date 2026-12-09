using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/tickets/{ticketId:guid}/comments")]
public sealed class DiscussionController(DiscussionService discussion) : ApiControllerBase
{
    [HttpPost]
    public Task<CommentDto> AddComment(Guid ticketId, CommentDraft request) =>
        discussion.AddComment(ticketId, request, ActorId);

    [HttpGet]
    public Task<IReadOnlyList<CommentDto>> ListComments(Guid ticketId) =>
        discussion.ListComments(ticketId, ActorId);
}
