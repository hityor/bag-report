using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using Microsoft.Net.Http.Headers;

namespace bar_report_backend.Services;

public sealed class AttachmentService(AttachmentStore files, AttachmentRepository attachments,
    TicketRepository tickets, AccessPolicy policy)
{
    public async Task<AttachmentRef> Upload(Stream content, string fileName, string mediaType, Guid actorId)
    {
        await policy.GetEmployee(actorId);
        fileName = Input.Text(fileName, "Имя файла");
        if (fileName.Any(char.IsControl) || !MediaTypeHeaderValue.TryParse(mediaType, out var parsedType)
            || parsedType.MediaType.Value is not string type || type.Contains('*'))
            throw ServiceException.Invalid("Некорректное имя файла или тип содержимого.");
        if (content.CanSeek && content.Length - content.Position > AttachmentLimits.MaxFileSize)
            throw new ServiceException(413, "Размер вложения превышает 20 МиБ.");
        AttachmentRef reference;
        try { reference = await files.Save(content, fileName, parsedType.ToString()); }
        catch (InvalidDataException) { throw new ServiceException(413, "Размер вложения превышает 20 МиБ."); }
        catch (ArgumentException error) { throw ServiceException.Invalid(error.Message); }
        AttachmentUris.TryGetId(reference.Uri, out var id);
        try
        {
            await attachments.Save(new UploadedAttachment
            {
                Id = id, UploadedById = actorId, FileName = reference.FileName,
                MediaType = reference.MediaType, SizeBytes = reference.SizeBytes
            });
        }
        catch
        {
            await files.Delete(reference);
            throw;
        }
        return reference;
    }

    public async Task<(AttachmentRef Reference, Stream Content)> Download(Guid id, Guid actorId)
    {
        var stored = await attachments.FindById(id) ?? throw ServiceException.Missing("Вложение не найдено.");
        await RequireAccess(stored, actorId);
        var reference = stored.ToReference();
        var content = await files.Find(reference) ?? throw ServiceException.Missing("Файл вложения не найден.");
        return (reference, content);
    }

    public async Task<List<AttachmentRef>> Validate(IReadOnlyList<AttachmentRef>? references, Guid actorId)
    {
        var result = new List<AttachmentRef>();
        foreach (var reference in references ?? [])
        {
            if (reference is null || !AttachmentUris.TryGetId(reference.Uri, out var id))
                throw ServiceException.Invalid("Некорректная ссылка на вложение.");
            var stored = await attachments.FindById(id) ?? throw ServiceException.Invalid("Вложение не найдено.");
            await RequireAccess(stored, actorId);
            if (reference.FileName != stored.FileName || reference.MediaType != stored.MediaType || reference.SizeBytes != stored.SizeBytes)
                throw ServiceException.Invalid("Сведения о вложении не совпадают с загруженным файлом.");
            var canonical = stored.ToReference();
            await using var content = await files.Find(canonical);
            if (content is null || content.CanSeek && content.Length != stored.SizeBytes)
                throw ServiceException.Invalid("Вложение не найдено или размер файла изменился.");
            result.Add(canonical);
        }
        return result;
    }

    private async Task RequireAccess(UploadedAttachment attachment, Guid actorId)
    {
        if (attachment.UploadedById == actorId) return;
        foreach (var use in await attachments.FindUses(attachment.Id))
        {
            var ticket = await tickets.FindById(use.TicketId);
            if (ticket is null) continue;
            if (use.IsComment ? await policy.FindParticipant(actorId, ticket) is not null
                : await policy.CanReadTicket(actorId, ticket)) return;
        }
        throw ServiceException.Forbidden();
    }
}
