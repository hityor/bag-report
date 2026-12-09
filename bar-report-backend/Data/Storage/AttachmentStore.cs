using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Storage;

public interface AttachmentStore
{
    Task<AttachmentRef> Save(Stream content, string fileName, string mediaType);

    Task<Stream?> Find(AttachmentRef reference);

    Task Delete(AttachmentRef reference);
}
