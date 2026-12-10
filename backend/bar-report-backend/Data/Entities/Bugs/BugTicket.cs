namespace bar_report_backend.Data.Entities;

public class BugTicket
{
    private Guid id;
    private string number = null!;
    private string title = null!;
    private Guid softwareId;
    private Tester reporter = null!;
    private Guid? teamId;
    private DateOnly? deadline;
    private BugStatus status = BugStatus.NEW;
    private string? outcomeReason;
    private FixOrder? fixOrder;
    private DateTime createdAt;
    private DateTime updatedAt;
    private int version;
    private WorkReport? currentReview;
    private List<Developer> assignees = [];

    private BugTicket() { }

    public BugTicket(Guid id, string number, string title, Guid softwareId, Tester reporter,
        BugDetails details, DateTime createdAt)
    {
        this.id = id;
        this.number = number;
        this.title = title;
        this.softwareId = softwareId;
        this.reporter = reporter;
        Details = details;
        this.createdAt = createdAt;
    }

    public Guid Id => id;
    public string Number => number;
    public string Title => title;
    public Guid SoftwareId => softwareId;
    public Tester Reporter => reporter;
    public Guid? TeamId => teamId;
    public DateOnly? Deadline => deadline;
    public BugStatus Status => status;
    public string? OutcomeReason => outcomeReason;
    public FixOrder? FixOrder => fixOrder;
    public DateTime CreatedAt => createdAt;
    public DateTime UpdatedAt => updatedAt;
    public int Version => version;
    public WorkReport? CurrentReview => currentReview;
    public BugDetails Details { get; set; } = null!;
    public IReadOnlyList<Developer> Assignees => assignees.AsReadOnly();

    internal void PrepareSave(DateTime now)
    {
        version = checked(version + 1);
        updatedAt = now;
    }

    private List<ExtensionRequest> extensionRequests = [];
    private List<WorkReport> reports = [];
    private List<Comment> comments = [];
    private List<TicketEvent> events = [];

    public IReadOnlyList<ExtensionRequest> ExtensionRequests => extensionRequests.AsReadOnly();
    public IReadOnlyList<WorkReport> Reports => reports.AsReadOnly();
    public IReadOnlyList<Comment> Comments => comments.AsReadOnly();
    public IReadOnlyList<TicketEvent> Events => events.AsReadOnly();

    internal void AddExtensionRequest(ExtensionRequest request) => extensionRequests.Add(request);
    internal void AddEvent(TicketEvent value) => events.Add(value);
    internal void AddComment(Comment comment) => comments.Add(comment);
    internal void RestoreReport(WorkReport report) => reports.Add(report);

    public void AssignTeam(Team team)
    {
        ArgumentNullException.ThrowIfNull(team);
        RequireOpen();
        if (TeamId == team.Id) return;
        teamId = team.Id;
        assignees.Clear();
        currentReview = null;
        outcomeReason = null;
        status = BugStatus.TEAM_ASSIGNED;
    }

    public void AssignDevelopers(IReadOnlyCollection<Developer> developers)
    {
        ArgumentNullException.ThrowIfNull(developers);
        RequireTeamWork();
        if (developers.Count == 0 || developers.Any(developer => !developer.TeamIds.Contains(TeamId!.Value)))
            throw new ArgumentException("Назначьте хотя бы одного разработчика из ответственной команды.", nameof(developers));
        var assignees = developers.DistinctBy(developer => developer.Id).ToList();
        this.assignees.Clear();
        this.assignees.AddRange(assignees);
        if (Status == BugStatus.TEAM_ASSIGNED) status = BugStatus.IN_PROGRESS;
    }

    public void ChangeDeadline(DateOnly date)
    {
        RequireOpen();
        if (date == default) throw new ArgumentOutOfRangeException(nameof(date));
        deadline = date;
    }

    public void SetFixOrder(int rank, string reason)
    {
        RequireOpen();
        if (rank < 1) throw new ArgumentOutOfRangeException(nameof(rank), "Ранг должен быть положительным.");
        fixOrder = new FixOrder { Rank = rank, Reason = RequireReason(reason) };
    }

    public void RecordDelay(string reason, DateOnly proposedDate)
    {
        RequireTeamWork();
        if (proposedDate == default || (Deadline is DateOnly deadline && proposedDate <= deadline))
            throw new ArgumentOutOfRangeException(nameof(proposedDate), "Предлагаемая дата должна быть позже дедлайна.");
        outcomeReason = RequireReason(reason);
        status = BugStatus.DELAYED;
    }

    public void MarkFailed(string reason)
    {
        RequireTeamWork();
        outcomeReason = RequireReason(reason);
        status = BugStatus.FAILED;
    }

    public void ReadyForVerification(WorkReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        RequireTeamWork();
        if (Assignees.Count == 0) throw new InvalidOperationException("Сначала назначьте исполнителей.");
        if (string.IsNullOrWhiteSpace(report.Summary) || string.IsNullOrWhiteSpace(report.ReleaseVersion)
            || report.CommitLinks.Count == 0)
            throw new ArgumentException("Укажите результат работы, версию ПО и ссылки на коммиты.", nameof(report));
        if (report.Verification is not null || Reports.Any(previous => previous.Id == report.Id))
            throw new InvalidOperationException("Передача уже использовалась.");
        reports.Add(report);
        currentReview = report;
        outcomeReason = null;
        status = BugStatus.READY_FOR_REVIEW;
    }

    public void ApplyVerification(Verification result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (Status != BugStatus.READY_FOR_REVIEW || CurrentReview is null || CurrentReview.Verification is not null)
            throw new InvalidOperationException("Текущая передача не ожидает проверки.");
        if (!result.Passed && string.IsNullOrWhiteSpace(result.Details))
            throw new ArgumentException("Укажите описание оставшейся ошибки.", nameof(result));
        CurrentReview.RecordVerification(result);
        status = result.Passed ? BugStatus.CLOSED : BugStatus.REWORK;
        outcomeReason = result.Details;
        currentReview = null;
    }

    private void RequireOpen()
    {
        if (Status == BugStatus.CLOSED) throw new InvalidOperationException("Тикет закрыт.");
    }

    private void RequireTeamWork()
    {
        if (TeamId is null || Status is not (BugStatus.TEAM_ASSIGNED or BugStatus.IN_PROGRESS
            or BugStatus.DELAYED or BugStatus.FAILED or BugStatus.REWORK))
            throw new InvalidOperationException("Тикет недоступен для работы команды в текущем статусе.");
    }

    private static string RequireReason(string reason) => !string.IsNullOrWhiteSpace(reason)
        ? reason.Trim() : throw new ArgumentException("Укажите причину.", nameof(reason));
}
