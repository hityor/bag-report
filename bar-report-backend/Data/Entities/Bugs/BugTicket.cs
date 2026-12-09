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
    public List<WorkReport> Reports { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
    public List<TicketEvent> Events { get; set; } = [];

    public void AssignTeam(Team team)
    {
        ArgumentNullException.ThrowIfNull(team);
        RequireOpen();
        if (TeamId == team.Id) return;
        TeamId = team.Id;
        Assignees.Clear();
        CurrentReview = null;
        OutcomeReason = null;
        Status = BugStatus.TEAM_ASSIGNED;
    }

    public void AssignDevelopers(IReadOnlyCollection<Developer> developers)
    {
        ArgumentNullException.ThrowIfNull(developers);
        RequireTeamWork();
        if (developers.Count == 0 || developers.Any(developer => !developer.TeamIds.Contains(TeamId!.Value)))
            throw new ArgumentException("Назначьте хотя бы одного разработчика из ответственной команды.", nameof(developers));
        var assignees = developers.DistinctBy(developer => developer.Id).ToList();
        Assignees.Clear();
        Assignees.AddRange(assignees);
        if (Status == BugStatus.TEAM_ASSIGNED) Status = BugStatus.IN_PROGRESS;
    }

    public void ChangeDeadline(DateOnly date)
    {
        RequireOpen();
        if (date == default) throw new ArgumentOutOfRangeException(nameof(date));
        Deadline = date;
    }

    public void SetFixOrder(int rank, string reason)
    {
        RequireOpen();
        if (rank < 1) throw new ArgumentOutOfRangeException(nameof(rank), "Ранг должен быть положительным.");
        FixOrder = new FixOrder { Rank = rank, Reason = RequireReason(reason) };
    }

    public void RecordDelay(string reason, DateOnly proposedDate)
    {
        RequireTeamWork();
        if (proposedDate == default || (Deadline is DateOnly deadline && proposedDate <= deadline))
            throw new ArgumentOutOfRangeException(nameof(proposedDate), "Предлагаемая дата должна быть позже дедлайна.");
        OutcomeReason = RequireReason(reason);
        Status = BugStatus.DELAYED;
    }

    public void MarkFailed(string reason)
    {
        RequireTeamWork();
        OutcomeReason = RequireReason(reason);
        Status = BugStatus.FAILED;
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
        Reports.Add(report);
        CurrentReview = report;
        OutcomeReason = null;
        Status = BugStatus.READY_FOR_REVIEW;
    }

    public void ApplyVerification(Verification result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (Status != BugStatus.READY_FOR_REVIEW || CurrentReview is null || CurrentReview.Verification is not null)
            throw new InvalidOperationException("Текущая передача не ожидает проверки.");
        if (!result.Passed && string.IsNullOrWhiteSpace(result.Details))
            throw new ArgumentException("Укажите описание оставшейся ошибки.", nameof(result));
        CurrentReview.Verification = result;
        Status = result.Passed ? BugStatus.CLOSED : BugStatus.REWORK;
        OutcomeReason = result.Details;
        CurrentReview = null;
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
