using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Storage;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/attachments")]
public sealed class AttachmentsController(AttachmentService attachments) : ApiControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(AttachmentLimits.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = AttachmentLimits.MaxFileSize)]
    public async Task<ActionResult<AttachmentRef>> Upload(IFormFile file)
    {
        if (file.Length > AttachmentLimits.MaxFileSize) throw new ServiceException(413, "Размер вложения превышает 20 МиБ.");
        await using var content = file.OpenReadStream();
        var reference = await attachments.Upload(content, file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType, ActorId);
        return Created(reference.Uri.OriginalString, reference);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id)
    {
        var (reference, content) = await attachments.Download(id, ActorId);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(content, reference.MediaType, reference.FileName, enableRangeProcessing: true);
    }
}
