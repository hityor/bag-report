using bar_report_backend.Data.Entities;

namespace bar_report_backend.Models.Filters;

public sealed record NotificationFilter
{
    public EventType? Type { get; init; }
    public bool? IsRead { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
