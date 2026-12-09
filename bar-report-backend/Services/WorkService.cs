using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class WorkService(TicketChanges changes, AccessPolicy policy, TeamRepository teams,
    DiscussionService discussion, AttachmentStore files, TimeProvider clock)
{
    public Task<CommentDto> SubmitReport(Guid ticketId, CommentDraft draft, Guid actorId) =>
        AddDeveloperComment(ticketId, draft, actorId);

    public Task<CommentDto> ReportBlocker(Guid ticketId, string reason, Guid actorId) =>
        AddDeveloperComment(ticketId, new CommentDraft(reason), actorId);

    private async Task<CommentDto> AddDeveloperComment(Guid ticketId, CommentDraft draft, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var developer = await policy.RequireRole<Developer>(actorId, ticket.SoftwareId);
        if (!ticket.Assignees.Any(d => d.Id == actorId)) throw ServiceException.Forbidden();
        TicketChanges.RequireTeamWork(ticket);
        var team = await teams.FindById(ticket.TeamId!.Value) ?? throw ServiceException.Missing("Команда не найдена.");
        return await discussion.Add(ticket, draft with { RecipientId = draft.RecipientId ?? team.Lead.Id }, developer);
    }

    private async Task<(BugTicket Ticket, TeamLead Lead)> GetTeamWork(Guid ticketId, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var team = await policy.RequireTeamLead(actorId, ticket);
        TicketChanges.RequireTeamWork(ticket);
        return (ticket, team.Lead);
    }

    public async Task MarkDelay(Guid ticketId, DelayRequest input, Guid actorId)
    {
        var (ticket, lead) = await GetTeamWork(ticketId, actorId);
        var project = await policy.GetSoftware(ticket.SoftwareId);
        var reason = Input.Text(input.Reason, "Причина задержки");
        if (input.ProposedDate < Input.Today(project, clock) || input.ProposedDate <= ticket.Deadline)
            throw ServiceException.Invalid("Предложите непрошедшую дату позже действующего дедлайна.");
        var request = new ExtensionRequest
        {
            Id = Guid.NewGuid(), Lead = lead, Reason = reason, ProposedDate = input.ProposedDate,
            RequestedAt = clock.GetUtcNow().UtcDateTime
        };
        ticket.ExtensionRequests.Add(request);
        ticket.Status = BugStatus.DELAYED;
        ticket.OutcomeReason = reason;
        await changes.Save(ticket, actorId, EventType.DELAY_REPORTED,
            new { requestId = request.Id, reason, input.ProposedDate });
    }

    public async Task MarkFailed(Guid ticketId, string reason, Guid actorId)
    {
        var (ticket, _) = await GetTeamWork(ticketId, actorId);
        ticket.OutcomeReason = Input.Text(reason, "Причина неудачи");
        ticket.Status = BugStatus.FAILED;
        await changes.Save(ticket, actorId, EventType.FIX_FAILED, new { reason = ticket.OutcomeReason });
    }

    public async Task<ReportDto> ReadyForVerification(Guid ticketId, HandoffRequest input, Guid actorId)
    {
        var (ticket, lead) = await GetTeamWork(ticketId, actorId);
        if (ticket.Assignees.Count == 0) throw ServiceException.Conflict("Сначала назначьте исполнителей.");
        if (input.CommitLinks is not { Count: > 0 } || input.CommitLinks.Any(link =>
            link is not { IsAbsoluteUri: true } || link.Scheme is not ("http" or "https") || link.Host.Length == 0))
            throw ServiceException.Invalid("Укажите ссылки HTTP(S) на коммиты или merge request.");
        var report = new WorkReport
        {
            Id = Guid.NewGuid(), SubmittedBy = lead, Summary = Input.Text(input.Summary, "Что исправлено"),
            ReleaseVersion = Input.Text(input.ReleaseVersion, "Версия ПО"), CommitLinks = input.CommitLinks.ToList(),
            SubmittedAt = clock.GetUtcNow().UtcDateTime
        };
        ticket.WorkReports.Add(report);
        ticket.CurrentReview = report;
        ticket.Status = BugStatus.READY_FOR_REVIEW;
        ticket.OutcomeReason = null;
        await changes.Save(ticket, actorId, EventType.READY_FOR_REVIEW, new { reportId = report.Id, report.ReleaseVersion });
        return ReportDto.From(report);
    }

    public async Task RecordVerification(Guid ticketId, VerificationRequest input, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var tester = await policy.RequireRole<Tester>(actorId, ticket.SoftwareId);
        var report = ticket.CurrentReview;
        if (ticket.Status != BugStatus.READY_FOR_REVIEW || report is null ||
            report.Id != input.WorkReportId || report.Verification is not null)
            throw ServiceException.Conflict("Эта передача больше не ожидает проверки.");
        var passed = input.Passed ?? throw ServiceException.Invalid("Укажите результат проверки.");
        var details = passed ? input.Details?.Trim() : Input.Text(input.Details, "Описание оставшейся ошибки");
        report.Verification = new Verification
        {
            Id = Guid.NewGuid(), Tester = tester, Passed = passed, Details = details,
            CheckedAt = clock.GetUtcNow().UtcDateTime, Attachments = await Input.Attachments(input.Attachments, files)
        };
        ticket.Status = passed ? BugStatus.CLOSED : BugStatus.REWORK;
        ticket.OutcomeReason = details;
        ticket.CurrentReview = null;
        await changes.Save(ticket, actorId, passed ? EventType.VERIFICATION_PASSED : EventType.VERIFICATION_FAILED,
            new { reportId = report.Id, verificationId = report.Verification.Id, details });
    }
}
