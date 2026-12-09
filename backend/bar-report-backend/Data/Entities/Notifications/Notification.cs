namespace bar_report_backend.Data.Entities;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public Guid TicketId { get; set; }
    public EventType Type { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public Guid? TargetCommentId { get; set; }
    public Guid? TargetEventId { get; set; }
}
