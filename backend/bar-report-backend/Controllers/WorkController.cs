using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/tickets/{ticketId:guid}/work")]
public sealed class WorkController(WorkService work) : ApiControllerBase
{
    [HttpPost("reports")]
    public async Task<CommentDto> SubmitReport(Guid ticketId, CommentDraft request) =>
        CommentDto.From(await work.SubmitReport(ticketId, request, ActorId));

    [HttpPost("blockers")]
    public async Task<CommentDto> ReportBlocker(Guid ticketId, ReasonRequest request) =>
        CommentDto.From(await work.ReportBlocker(ticketId, request.Reason, ActorId));

    [HttpPost("delays")]
    public async Task<IActionResult> MarkDelay(Guid ticketId, DelayRequest request)
    {
        await work.MarkDelay(ticketId, request.Reason, request.ProposedDate, ActorId);
        return NoContent();
    }

    [HttpPost("failures")]
    public async Task<IActionResult> MarkFailed(Guid ticketId, ReasonRequest request)
    {
        await work.MarkFailed(ticketId, request.Reason, ActorId);
        return NoContent();
    }

    [HttpPost("handoffs")]
    public async Task<ReportDto> ReadyForVerification(Guid ticketId, HandoffRequest request) =>
        ReportDto.From(await work.ReadyForVerification(ticketId, request, ActorId));

    [HttpPost("verifications")]
    public async Task<IActionResult> RecordVerification(Guid ticketId, VerificationRequest request)
    {
        await work.RecordVerification(ticketId, request, ActorId);
        return NoContent();
    }
}
