using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/tickets/{ticketId:guid}/comments")]
public sealed class DiscussionController(DiscussionService discussion) : ApiControllerBase
{
    [HttpPost]
    public async Task<CommentDto> AddComment(Guid ticketId, CommentDraft request) =>
        CommentDto.From(await discussion.AddComment(ticketId, request, ActorId));

    [HttpGet]
    public async Task<IReadOnlyList<CommentDto>> ListComments(Guid ticketId) =>
        (await discussion.ListComments(ticketId, ActorId)).Select(CommentDto.From).ToList();
}
