namespace bar_report_backend.Data.Entities;

public class WorkReport
{
    public Guid Id { get; init; }
    public TeamLead SubmittedBy { get; init; } = null!;
    public required string Summary { get; init; }
    public required string ReleaseVersion { get; init; }
    public DateTime SubmittedAt { get; init; }
    public IReadOnlyList<Uri> CommitLinks { get; init; } = new List<Uri>();
    public Verification? Verification { get; set; }
}
