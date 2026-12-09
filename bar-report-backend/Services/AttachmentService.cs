using System.Net.Http.Headers;
using bar_report_backend.Data;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using bar_report_backend.Data.Transactions;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Services;

public sealed class AttachmentService(BugTrackerDbContext db, AttachmentStore files, TicketRepository tickets,
    UnitOfWork unitOfWork, AccessPolicy policy, AttachmentStorageSettings settings, TimeProvider clock,
    ILogger<AttachmentService> logger)
{
    public async Task<AttachmentRef> Upload(Guid softwareId, Guid actorId, Stream content, string fileName,
        string? contentType, CancellationToken cancellationToken)
    {
        await policy.RequireSoftwareMember(actorId, softwareId);
        var name = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        if (name.Length is 0 or > 255 || name is "." or ".." || name.Any(char.IsControl))
            throw ServiceException.Invalid("Укажите корректное имя файла.");
        var type = MediaTypeHeaderValue.TryParse(contentType, out var media) && media.MediaType is { Length: <= 127 } parsed
            ? parsed : "application/octet-stream";

        var buffer = new byte[AttachmentStorageSettings.MaxFileBytes + 1];
        var size = await content.ReadAtLeastAsync(buffer, buffer.Length, false, cancellationToken);
        if (size > AttachmentStorageSettings.MaxFileBytes) throw FileTooLarge();
        if (size == 0) throw ServiceException.Invalid("Выберите непустой файл.");

        var upload = new AttachmentUpload
        {
            Id = Guid.NewGuid(), UploaderId = actorId, SoftwareId = softwareId, ExpiresAt = clock.GetUtcNow() + settings.UploadLifetime,
            FileName = name, MediaType = type, SizeBytes = size
        };
        db.AttachmentUploads.Add(upload);
        await db.SaveChangesAsync(cancellationToken);
        try
        {
            if (!await files.TrySave(upload.Id, buffer.AsMemory(0, size), cancellationToken))
                throw new ServiceException(507, "Хранилище вложений заполнено.");
        }
        catch
        {
            try { await db.AttachmentUploads.Where(item => item.Id == upload.Id).ExecuteDeleteAsync(); }
            catch (Exception error) { logger.LogWarning(error, "Could not remove failed upload {UploadId}", upload.Id); }
            throw;
        }
        return upload.ToReference();
    }

    public static ServiceException FileTooLarge() => new(413, "Файл больше 1 МиБ.");

    public async Task<List<AttachmentRef>> Resolve(IReadOnlyList<AttachmentRef>? references, Guid softwareId, Guid actorId)
    {
        if (references is not { Count: > 0 }) return [];
        var ids = new HashSet<Guid>();
        foreach (var reference in references)
        {
            if (!AttachmentUpload.TryGetId(reference?.Uri, out var id))
                throw ServiceException.Invalid("Некорректная ссылка на вложение.");
            if (!ids.Add(id)) throw ServiceException.Invalid("Одно вложение указано несколько раз.");
        }

        var uploads = await Pending(softwareId, actorId).Where(item => ids.Contains(item.Id))
            .AsNoTracking().ToDictionaryAsync(item => item.Id);
        var result = new List<AttachmentRef>(ids.Count);
        foreach (var reference in references)
        {
            AttachmentUpload.TryGetId(reference.Uri, out var id);
            if (!uploads.TryGetValue(id, out var upload)) throw Unavailable();
            using var source = files.Open(id);
            if (source is null || source.Length != upload.SizeBytes) throw Unavailable();
            result.Add(upload.ToReference());
        }
        return result;
    }

    public async Task Claim(IReadOnlyList<AttachmentRef> references, BugTicket ticket, Guid actorId, bool discussionOnly)
    {
        var ids = references.Select(reference => Guid.ParseExact(reference.Uri.OriginalString["attachments/".Length..], "N")).ToArray();
        var claimed = await Pending(ticket.SoftwareId, actorId).Where(item => ids.Contains(item.Id))
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.TicketId, ticket.Id)
                .SetProperty(item => item.DiscussionOnly, discussionOnly));
        if (claimed != ids.Length) throw Unavailable();
    }

    private IQueryable<AttachmentUpload> Pending(Guid softwareId, Guid actorId)
    {
        var now = clock.GetUtcNow();
        return db.AttachmentUploads.Where(item => item.SoftwareId == softwareId && item.UploaderId == actorId
            && item.TicketId == null && item.ExpiresAt > now);
    }

    private static ServiceException Unavailable() =>
        ServiceException.Invalid("Вложение недоступно. Загрузите его снова.");

    public async Task<(AttachmentRef Reference, Stream Content)> Download(Guid id, Guid actorId)
    {
        var upload = await db.AttachmentUploads.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        if (upload is null) return await DownloadLegacy(id, actorId);
        if (upload.TicketId is Guid ticketId && upload.DiscussionOnly)
        {
            var ticket = await tickets.FindById(ticketId) ?? throw Missing();
            await policy.RequireParticipant(actorId, ticket);
        }
        else
        {
            if (upload.TicketId is null && (upload.UploaderId != actorId || upload.ExpiresAt <= clock.GetUtcNow()))
                throw Missing();
            await policy.RequireSoftwareMember(actorId, upload.SoftwareId);
        }
        return (upload.ToReference(), files.Open(id) ?? throw Missing());
    }

    private async Task<(AttachmentRef, Stream)> DownloadLegacy(Guid id, Guid actorId)
    {
        var uri = AttachmentUpload.ReferenceUri(id);
        var candidates = await db.BugTickets.Where(ticket => ticket.Details.Attachments.Any(file => file.Uri == uri)
                || ticket.Comments.Any(comment => comment.Attachments.Any(file => file.Uri == uri))
                || ticket.Reports.Any(report => report.Verification != null
                    && report.Verification.Attachments.Any(file => file.Uri == uri)))
            .Select(ticket => ticket.Id).ToListAsync();
        foreach (var candidate in candidates)
        {
            var ticket = await tickets.FindById(candidate);
            if (ticket is null) continue;

            var reference = ticket.Details.Attachments.Concat(ticket.Reports
                .Where(report => report.Verification is not null).SelectMany(report => report.Verification!.Attachments))
                .FirstOrDefault(file => file.Uri == uri);
            try
            {
                if (reference is not null)
                    await policy.RequireSoftwareMember(actorId, ticket.SoftwareId);
                else
                {
                    await policy.RequireParticipant(actorId, ticket);
                    reference = ticket.Comments.SelectMany(comment => comment.Attachments).FirstOrDefault(file => file.Uri == uri);
                }
            }
            catch (ServiceException error) when (error.StatusCode == 403) { continue; }

            if (reference is not null) return (reference, files.Open(id) ?? throw Missing());
        }
        throw Missing();
    }

    private static ServiceException Missing() => ServiceException.Missing("Вложение не найдено.");

    public async Task RemoveExpired(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var expired = db.AttachmentUploads.Where(item => item.TicketId == null && item.ExpiresAt <= now);
        while (true)
        {
            var ids = await expired.OrderBy(item => item.ExpiresAt).Select(item => item.Id).Take(100)
                .ToListAsync(cancellationToken);
            if (ids.Count == 0) return;
            foreach (var id in ids)
            {
                await unitOfWork.Execute(async () =>
                {
                    if (await expired.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken) == 1)
                        await files.Delete(id);
                });
            }
        }
    }
}
