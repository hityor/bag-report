using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

internal static class DetachedTicketMerge
{
    public static async Task Apply(BugTrackerDbContext db, BugTicket source, BugTicket target)
    {
        async Task<T> Member<T>(Guid id) where T : Employee => await db.Set<T>().FindAsync(id)
            ?? throw new KeyNotFoundException("Сотрудник не найден.");

        async Task<Verification> Check(Verification value) => new(value.Id,
            await Member<Tester>(value.Tester.Id), value.Passed, value.Details, value.CheckedAt,
            value.Attachments.Select(file => file with { }));

        db.Entry(target).CurrentValues.SetValues(source);
        db.Entry(target).Reference(value => value.Reporter).CurrentValue = await Member<Tester>(source.Reporter.Id);
        if (target.FixOrder != source.FixOrder) db.Entry(target).Reference(value => value.FixOrder).CurrentValue = source.FixOrder is null ? null : source.FixOrder with { };
        if (target.Details != source.Details)
            target.Details = source.Details with
            {
                ReproductionSteps = source.Details.ReproductionSteps.ToList(),
                Attachments = source.Details.Attachments.Select(file => file with { }).ToList()
            };

        var assigneeIds = source.Assignees.Select(member => member.Id).Distinct().ToArray();
        var assignees = await db.Developers.Where(member => assigneeIds.Contains(member.Id)).ToListAsync();
        if (assignees.Count != assigneeIds.Length) throw new KeyNotFoundException("Исполнитель не найден.");
        db.Entry(target).Collection(value => value.Assignees).CurrentValue = assignees;

        foreach (var report in source.Reports)
        {
            var stored = target.Reports.SingleOrDefault(value => value.Id == report.Id);
            if (stored is null)
            {
                stored = new WorkReport(report.Id, await Member<TeamLead>(report.SubmittedBy.Id), report.Summary,
                    report.ReleaseVersion, report.SubmittedAt, report.CommitLinks);
                target.RestoreReport(stored);
            }
            if (stored.Verification is null && report.Verification is not null)
                stored.RecordVerification(await Check(report.Verification));
        }
        db.Entry(target).Reference(value => value.CurrentReview).CurrentValue = source.CurrentReview is null ? null
            : target.Reports.SingleOrDefault(report => report.Id == source.CurrentReview.Id)
                ?? throw new InvalidOperationException("Текущая передача должна принадлежать тикету.");

        var requestIds = target.ExtensionRequests.Select(request => request.Id).ToHashSet();
        foreach (var request in source.ExtensionRequests.Where(request => !requestIds.Contains(request.Id)))
            target.AddExtensionRequest(new ExtensionRequest(request.Id, await Member<TeamLead>(request.Lead.Id), request.Reason,
                request.ProposedDate, request.RequestedAt));
        var eventIds = target.Events.Select(item => item.Id).ToHashSet();
        foreach (var item in source.Events.Where(item => !eventIds.Contains(item.Id)))
            target.AddEvent(new TicketEvent(item.Id, item.Type, item.ActorId, item.OccurredAt, item.Changes));
        foreach (var comment in source.Comments)
        {
            var stored = target.Comments.SingleOrDefault(value => value.Id == comment.Id);
            if (stored is null)
            {
                stored = new Comment(comment.Id, await Member<Employee>(comment.Author.Id),
                    comment.Recipient is null ? null : await Member<Employee>(comment.Recipient.Id),
                    comment.ReplyToId, comment.Body, comment.CreatedAt,
                    comment.Attachments.Select(file => file with { }));
                target.AddComment(stored);
            }
        }
    }
}
