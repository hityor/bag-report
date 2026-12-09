namespace bar_report_backend.Data.Storage;

public interface AttachmentStore
{
    Task<bool> TrySave(Guid id, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);

    Stream? Open(Guid id);

    Task Delete(Guid id);
}
