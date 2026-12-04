namespace bar_report_backend.Data.Entities;

public class ExtensionRequest
{
    public Guid Id { get; init; }
    public TeamLead Lead { get; init; } = null!;
    public required string Reason { get; init; }
    public DateOnly ProposedDate { get; init; }
    public DateTime RequestedAt { get; init; }
}
