using bar_report_backend.Data.Entities;

namespace bar_report_backend.Models;

public sealed record MemberDto(Guid Id, string FirstName, string LastName)
{
    public static MemberDto From(Employee member) => new(member.Id, member.FirstName, member.LastName);
}

public sealed record CommentDto(Guid Id, MemberDto Author, Guid? RecipientId, Guid? ReplyToId,
    string Body, DateTime CreatedAt, IReadOnlyList<AttachmentRef> Attachments)
{
    public static CommentDto From(Comment comment) => new(comment.Id, MemberDto.From(comment.Author),
        comment.Recipient?.Id, comment.ReplyToId, comment.Body, comment.CreatedAt, comment.Attachments);
}

public sealed record VerificationDto(Guid Id, Guid TesterId, bool Passed, string? Details,
    DateTime CheckedAt, IReadOnlyList<AttachmentRef> Attachments);

public sealed record ReportDto(Guid Id, Guid SubmittedById, string Summary, string ReleaseVersion,
    IReadOnlyList<Uri> CommitLinks, DateTime SubmittedAt, VerificationDto? Verification)
{
    public static ReportDto From(WorkReport report)
    {
        var check = report.Verification;
        return new(report.Id, report.SubmittedBy.Id, report.Summary, report.ReleaseVersion,
            report.CommitLinks, report.SubmittedAt, check is null ? null : new(check.Id,
                check.Tester.Id, check.Passed, check.Details, check.CheckedAt, check.Attachments));
    }
}

public sealed record ExtensionDto(Guid Id, Guid LeadId, string Reason, DateOnly ProposedDate, DateTime RequestedAt);

public sealed record TicketDto(Guid Id, string Number, string Title, Guid SoftwareId, MemberDto Reporter,
    Guid? TeamId, DateOnly? Deadline, BugStatus Status, string? OutcomeReason, FixOrder? FixOrder,
    DateTime CreatedAt, DateTime UpdatedAt, int Version, BugDetails Details, IReadOnlyList<MemberDto> Assignees,
    Guid? CurrentReviewId, IReadOnlyList<ReportDto> WorkReports, IReadOnlyList<ExtensionDto> ExtensionRequests,
    IReadOnlyList<TicketEvent> Events)
{
    public static TicketDto From(BugTicket ticket) => new(ticket.Id, ticket.Number, ticket.Title,
        ticket.SoftwareId, MemberDto.From(ticket.Reporter), ticket.TeamId, ticket.Deadline, ticket.Status,
        ticket.OutcomeReason, ticket.FixOrder, ticket.CreatedAt, ticket.UpdatedAt, ticket.Version, ticket.Details,
        ticket.Assignees.Select(MemberDto.From).ToList(), ticket.CurrentReview?.Id,
        ticket.WorkReports.OrderBy(r => r.SubmittedAt).Select(ReportDto.From).ToList(),
        ticket.ExtensionRequests.OrderBy(r => r.RequestedAt).Select(r =>
            new ExtensionDto(r.Id, r.Lead.Id, r.Reason, r.ProposedDate, r.RequestedAt)).ToList(),
        ticket.Events.OrderBy(e => e.OccurredAt).ToList());
}

public sealed record SoftwareDto(Guid Id, string Name, string Description, string TimeZone, MemberDto Manager,
    IReadOnlyList<Guid> TesterIds, IReadOnlyList<Guid> TeamIds)
{
    public static SoftwareDto From(Software project) => new(project.Id, project.Name, project.Description,
        project.TimeZone, MemberDto.From(project.Manager), project.TesterIds, project.TeamIds);
}
