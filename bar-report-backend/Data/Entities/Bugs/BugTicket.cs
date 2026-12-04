namespace bar_report_backend.Data.Entities;

public class BugTicket
{
    public Guid Id { get; set; }
    public required string Number { get; set; }
    public required string Title { get; set; }
    public Guid SoftwareId { get; set; }
    public Tester Reporter { get; set; } = null!;
    public Guid? TeamId { get; set; }
    public DateOnly? Deadline { get; set; }
    public BugStatus Status { get; set; } = BugStatus.NEW;
    public string? OutcomeReason { get; set; }
    public FixOrder? FixOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int Version { get; set; }

    public WorkReport? CurrentReview { get; set; }
    public BugDetails Details { get; set; } = null!;
    public List<Developer> Assignees { get; set; } = [];
    public List<ExtensionRequest> ExtensionRequests { get; set; } = [];
    public List<WorkReport> WorkReports { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
    public List<TicketEvent> Events { get; set; } = [];
}
