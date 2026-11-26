namespace bar_report_backend.Data.Entities;

public class BugTicket
{
    public Guid Id { get; set; }
    public required string Number { get; set; }
    public required string Title { get; set; }
    public Guid SoftwareId { get; set; }
    public Software Software { get; set; } = null!;
    public Guid ReporterId { get; set; }
    public Employee Reporter { get; set; } = null!;
    public Guid? TeamId { get; set; }
    public Team? Team { get; set; }
    public DateOnly? Deadline { get; set; }
    public BugStatus Status { get; set; } = BugStatus.NEW;
    public string? OutcomeReason { get; set; }
    public int? FixOrderRank { get; set; }
    public string? FixOrderReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }

    public Guid? CurrentReviewId { get; set; }
    public WorkReport? CurrentReview { get; set; }
    public BugDetails Details { get; set; } = null!;
    public List<Employee> Assignees { get; set; } = [];
    public List<ExtensionRequest> ExtensionRequests { get; set; } = [];
    public List<WorkReport> WorkReports { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
    public List<TicketEvent> Events { get; set; } = [];
    public List<AttachmentRef> Attachments { get; set; } = [];
}
