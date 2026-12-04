namespace bar_report_backend.Data.Entities;

public class Verification
{
    public Guid Id { get; init; }
    public Tester Tester { get; init; } = null!;
    public bool Passed { get; init; }
    public string? Details { get; init; }
    public DateTime CheckedAt { get; init; }
    public IReadOnlyList<AttachmentRef> Attachments { get; init; } = new List<AttachmentRef>();
}
