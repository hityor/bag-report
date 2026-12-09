using bar_report_backend.Data.Entities;

namespace bar_report_backend.Models;

public sealed record BugDetailsRequest(string Description, string ExpectedResult, string ActualResult,
    Priority? Priority, IReadOnlyList<string> ReproductionSteps, IReadOnlyList<AttachmentRef>? Attachments = null);
public sealed record CreateBugRequest(Guid SoftwareId, string Title, BugDetailsRequest Details);
public sealed record AssignTeamRequest(Guid TeamId);
public sealed record DeadlineRequest(DateOnly Deadline);
public sealed record FixOrderRequest(int Rank, string Reason);
public sealed record AssignDevelopersRequest(IReadOnlyList<Guid> DeveloperIds);
public sealed record CommentDraft(string Body, Guid? RecipientId = null, Guid? ReplyToId = null,
    IReadOnlyList<AttachmentRef>? Attachments = null);
public sealed record ReasonRequest(string Reason);
public sealed record DelayRequest(string Reason, DateOnly ProposedDate);
public sealed record HandoffRequest(string Summary, string ReleaseVersion, IReadOnlyList<Uri> CommitLinks);
public sealed record VerificationRequest(Guid WorkReportId, bool? Passed, string? Details,
    IReadOnlyList<AttachmentRef>? Attachments = null);
public sealed record SoftwareRequest(string Name, string Description, string TimeZone, Guid? ManagerId = null);
public sealed record ProfileRequest(string FirstName, string LastName, string Email);
