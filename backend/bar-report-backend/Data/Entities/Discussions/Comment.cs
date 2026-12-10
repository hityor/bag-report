namespace bar_report_backend.Data.Entities;

public sealed class Comment
{
    private Guid id;
    private Employee author = null!;
    private Employee? recipient;
    private Guid? replyToId;
    private string body = null!;
    private DateTime createdAt;
    private List<AttachmentRef> attachments = [];

    private Comment() { }

    public Comment(Guid id, Employee author, Employee? recipient, Guid? replyToId, string body,
        DateTime createdAt, IEnumerable<AttachmentRef> attachments)
    {
        this.id = id;
        this.author = author;
        this.recipient = recipient;
        this.replyToId = replyToId;
        this.body = body;
        this.createdAt = createdAt;
        this.attachments = attachments.ToList();
    }

    public Guid Id => id;
    public Employee Author => author;
    public Employee? Recipient => recipient;
    public Guid? ReplyToId => replyToId;
    public string Body => body;
    public DateTime CreatedAt => createdAt;
    public IReadOnlyList<AttachmentRef> Attachments => attachments.AsReadOnly();
}
