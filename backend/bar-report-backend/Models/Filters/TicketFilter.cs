using bar_report_backend.Data.Entities;

namespace bar_report_backend.Models.Filters;

public sealed record TicketFilter
{
    public Guid? SoftwareId { get; init; }
    public string? Search { get; init; }
    public BugStatus? Status { get; init; }
    public Priority? Priority { get; init; }
    public Guid? TeamId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
