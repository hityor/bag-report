using bar_report_backend.Data.Entities;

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
}
