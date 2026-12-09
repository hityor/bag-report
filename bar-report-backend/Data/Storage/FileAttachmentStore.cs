namespace bar_report_backend.Data.Storage;

public sealed class FileAttachmentStore : AttachmentStore
{
    private readonly string root;
    private readonly long quotaBytes;
    private readonly SemaphoreSlim writes = new(1);

    public FileAttachmentStore(string rootPath, long quotaBytes)
    {
        root = Path.GetFullPath(rootPath);
        this.quotaBytes = quotaBytes;
        Directory.CreateDirectory(root);
    }

    public async Task<bool> TrySave(Guid id, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        if (content.Length > AttachmentStorageSettings.MaxFileBytes)
            throw new ArgumentOutOfRangeException(nameof(content));

        await writes.WaitAsync(cancellationToken);
        try
        {
            var remaining = quotaBytes - ReservedBytes(content.Length);
            foreach (var file in new DirectoryInfo(root).EnumerateFiles())
            {
                if (Guid.TryParseExact(file.Name, "N", out _)) remaining -= ReservedBytes(file.Length);
                if (remaining < 0) return false;
            }
            if (remaining < 0) return false;

            var path = FilePath(id);
            var created = false;
            try
            {
                await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, bufferSize: 65536, useAsync: true);
                created = true;
                await target.WriteAsync(content, cancellationToken);
            }
            catch
            {
                if (created) File.Delete(path);
                throw;
            }
            return true;
        }
        finally
        {
            writes.Release();
        }
    }

    public Stream? Open(Guid id)
    {
        try
        {
            return new FileStream(FilePath(id), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 65536, useAsync: true);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public async Task Delete(Guid id)
    {
        await writes.WaitAsync();
        try { File.Delete(FilePath(id)); }
        finally { writes.Release(); }
    }

    private string FilePath(Guid id) => Path.Combine(root, id.ToString("N"));

    // Reserve space in 4 KiB blocks so uploads of tiny files also consume quota.
    private static long ReservedBytes(long length) => (Math.Max(1, length) + 4095) / 4096 * 4096;
}
