using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Storage;

public sealed class FileAttachmentStore : AttachmentStore
{
    private readonly string root;

    public FileAttachmentStore(string rootPath)
    {
        root = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(root);
    }

    public async Task<AttachmentRef> Save(Stream content, string fileName, string mediaType)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(mediaType))
            throw new ArgumentException("Укажите имя файла и тип содержимого.");
        var name = Path.GetFileName(fileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name) || name is "." or "..") throw new ArgumentException("Некорректное имя файла.");
        var id = Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, id);
        var created = false;
        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            created = true;
            var buffer = new byte[81920];
            long size = 0;
            int read;
            while ((read = await content.ReadAsync(buffer)) != 0)
            {
                size += read;
                if (size > int.MaxValue) throw new InvalidDataException("Размер вложения превышает диапазон SizeBytes.");
                await target.WriteAsync(buffer.AsMemory(0, read));
            }
            return new AttachmentRef { FileName = name, MediaType = mediaType.Trim(), SizeBytes = (int)size,
                Uri = new Uri($"attachments/{id}", UriKind.Relative) };
        }
        catch
        {
            if (created) File.Delete(path);
            throw;
        }
    }

    public Task<Stream?> Find(AttachmentRef reference)
    {
        var uri = reference.Uri;
        if (uri.IsAbsoluteUri || !uri.OriginalString.StartsWith("attachments/", StringComparison.Ordinal)
            || !Guid.TryParseExact(uri.OriginalString["attachments/".Length..], "N", out var id))
            return Task.FromResult<Stream?>(null);
        var path = Path.Combine(root, id.ToString("N"));
        try
        {
            return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read, 81920, useAsync: true));
        }
        catch (FileNotFoundException) { return Task.FromResult<Stream?>(null); }
        catch (DirectoryNotFoundException) { return Task.FromResult<Stream?>(null); }
    }
}
