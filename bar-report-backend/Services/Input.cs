using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Storage;

namespace bar_report_backend.Services;

internal static class Input
{
    public static string Text(string? value, string field) => !string.IsNullOrWhiteSpace(value)
        ? value.Trim() : throw ServiceException.Invalid($"Заполните поле «{field}».");

    public static DateOnly Today(Software project, TimeProvider clock) => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(project.TimeZone)).DateTime);

    public static void Page(int page, int size)
    {
        if (page < 1 || size < 1 || (long)(page - 1) * size > int.MaxValue)
            throw ServiceException.Invalid("Некорректные параметры страницы.");
    }

    public static async Task<List<AttachmentRef>> Attachments(IReadOnlyList<AttachmentRef>? references,
        AttachmentStore files)
    {
        var result = new List<AttachmentRef>();
        foreach (var file in references ?? [])
        {
            if (file?.Uri is null || string.IsNullOrWhiteSpace(file.FileName) ||
                string.IsNullOrWhiteSpace(file.MediaType) || file.SizeBytes < 0)
                throw ServiceException.Invalid("Некорректные сведения о вложении.");
            await using var content = await files.Find(file);
            if (content is null || (content.CanSeek && content.Length != file.SizeBytes))
                throw ServiceException.Invalid("Вложение не найдено или размер файла изменился.");
            result.Add(file);
        }
        return result;
    }
}
