namespace bar_report_backend.Data.Entities;

public class WorkReport
{
    private Guid id;
    private TeamLead submittedBy = null!;
    private string summary = null!;
    private string releaseVersion = null!;
    private DateTime submittedAt;
    private List<Uri> commitLinks = [];
    private Verification? verification;

    private WorkReport() { }

    public WorkReport(Guid id, TeamLead submittedBy, string summary, string releaseVersion,
        DateTime submittedAt, IEnumerable<Uri> commitLinks)
    {
        this.id = id;
        this.submittedBy = submittedBy;
        this.summary = summary;
        this.releaseVersion = releaseVersion;
        this.submittedAt = submittedAt;
        this.commitLinks = commitLinks.ToList();
    }

    public Guid Id => id;
    public TeamLead SubmittedBy => submittedBy;
    public string Summary => summary;
    public string ReleaseVersion => releaseVersion;
    public DateTime SubmittedAt => submittedAt;
    public IReadOnlyList<Uri> CommitLinks => commitLinks.AsReadOnly();
    public Verification? Verification => verification;

    internal void RecordVerification(Verification result)
    {
        if (verification is not null) throw new InvalidOperationException("Передача уже проверена.");
        verification = result;
    }
}
