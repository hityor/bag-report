using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Storage;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace bar_report_backend.Controllers;

[Route("api/attachments")]
public sealed class AttachmentController(AttachmentService attachments) : ApiControllerBase
{
    public const string UploadLimiter = "attachment-upload";

    [HttpPost]
    [RequestSizeLimit(AttachmentStorageSettings.MaxFileBytes + 1)]
    [EnableRateLimiting(UploadLimiter)]
    public async Task<ActionResult<AttachmentRef>> Upload([FromQuery] Guid softwareId, [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        if (Request.ContentLength > AttachmentStorageSettings.MaxFileBytes) throw AttachmentService.FileTooLarge();
        AttachmentRef reference;
        try
        {
            reference = await attachments.Upload(softwareId, ActorId, Request.Body, fileName, Request.ContentType, cancellationToken);
        }
        catch (BadHttpRequestException error) when (error.StatusCode == 413) { throw AttachmentService.FileTooLarge(); }

        AttachmentUpload.TryGetId(reference.Uri, out var id);
        return CreatedAtAction(nameof(Download), new { id }, reference);
    }

    [HttpGet("{id:guid}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Download(Guid id)
    {
        var (reference, content) = await attachments.Download(id, ActorId);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, "application/octet-stream", reference.FileName);
    }
}
