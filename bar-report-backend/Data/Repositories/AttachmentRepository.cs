using bar_report_backend.Data.Storage;

namespace bar_report_backend.Data.Repositories;

public interface AttachmentRepository
{
    Task<UploadedAttachment?> FindById(Guid id);

    Task Save(UploadedAttachment attachment);

    Task<IReadOnlyList<AttachmentUse>> FindUses(Guid id);
}
