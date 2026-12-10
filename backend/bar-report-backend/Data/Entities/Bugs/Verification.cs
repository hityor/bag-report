namespace bar_report_backend.Data.Entities;

public class Verification
{
    private Guid id;
    private Tester tester = null!;
    private bool passed;
    private string? details;
    private DateTime checkedAt;
    private List<AttachmentRef> attachments = [];

    private Verification() { }

    public Verification(Guid id, Tester tester, bool passed, string? details, DateTime checkedAt,
        IEnumerable<AttachmentRef> attachments)
    {
        this.id = id;
        this.tester = tester;
        this.passed = passed;
        this.details = details;
        this.checkedAt = checkedAt;
        this.attachments = attachments.ToList();
    }

    public Guid Id => id;
    public Tester Tester => tester;
    public bool Passed => passed;
    public string? Details => details;
    public DateTime CheckedAt => checkedAt;
    public IReadOnlyList<AttachmentRef> Attachments => attachments.AsReadOnly();
}
