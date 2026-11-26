namespace bar_report_backend.Data.Entities;

public class ExtensionRequest
{
    public Guid Id { get; set; }
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public Guid LeadId { get; set; }
    public Employee Lead { get; set; } = null!;
    public required string Reason { get; set; }
    public DateOnly ProposedDate { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
}

public class WorkReport
{
    public Guid Id { get; set; }
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public Guid SubmittedById { get; set; }
    public Employee SubmittedBy { get; set; } = null!;
    public required string Summary { get; set; }
    public Guid SoftwareVersionId { get; set; }
    public SoftwareVersion SoftwareVersion { get; set; } = null!;
    public DateTimeOffset SubmittedAt { get; set; }
    public List<string> CommitLinks { get; set; } = [];
    public Verification? Verification { get; set; }
}

public class Verification
{
    public Guid Id { get; set; }
    public Guid WorkReportId { get; set; }
    public WorkReport WorkReport { get; set; } = null!;
    public Guid TesterId { get; set; }
    public Employee Tester { get; set; } = null!;
    public bool Passed { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
    public List<AttachmentRef> Attachments { get; set; } = [];
}
