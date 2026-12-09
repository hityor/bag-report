using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

internal static class DetachedTicketMerge
{
    public static async Task Apply(BugTrackerDbContext db, BugTicket source, BugTicket target)
    {
        async Task<T> Member<T>(Guid id) where T : Employee => await db.Set<T>().FindAsync(id)
            ?? throw new KeyNotFoundException("Сотрудник не найден.");

        async Task<Verification> Check(Verification value) => new()
        {
            Id = value.Id, Tester = await Member<Tester>(value.Tester.Id), Passed = value.Passed,
            Details = value.Details, CheckedAt = value.CheckedAt,
            Attachments = value.Attachments.Select(file => file with { }).ToList()
        };

        db.Entry(target).CurrentValues.SetValues(source);
        target.Reporter = await Member<Tester>(source.Reporter.Id);
        if (target.FixOrder != source.FixOrder) target.FixOrder = source.FixOrder is null ? null : source.FixOrder with { };
        if (target.Details != source.Details)
            target.Details = source.Details with
            {
                ReproductionSteps = source.Details.ReproductionSteps.ToList(),
                Attachments = source.Details.Attachments.Select(file => file with { }).ToList()
            };

        var assigneeIds = source.Assignees.Select(member => member.Id).Distinct().ToArray();
        var assignees = await db.Developers.Where(member => assigneeIds.Contains(member.Id)).ToListAsync();
        if (assignees.Count != assigneeIds.Length) throw new KeyNotFoundException("Исполнитель не найден.");
        target.Assignees.Clear();
        target.Assignees.AddRange(assignees);

        foreach (var report in source.Reports)
        {
            var stored = target.Reports.SingleOrDefault(value => value.Id == report.Id);
            if (stored is null)
            {
                stored = new WorkReport
                {
                    Id = report.Id, SubmittedBy = await Member<TeamLead>(report.SubmittedBy.Id), Summary = report.Summary,
                    ReleaseVersion = report.ReleaseVersion, SubmittedAt = report.SubmittedAt, CommitLinks = report.CommitLinks.ToList()
                };
                target.Reports.Add(stored);
            }
            if (stored.Verification is null && report.Verification is not null)
                stored.Verification = await Check(report.Verification);
        }
        target.CurrentReview = source.CurrentReview is null ? null
            : target.Reports.SingleOrDefault(report => report.Id == source.CurrentReview.Id)
                ?? throw new InvalidOperationException("Текущая передача должна принадлежать тикету.");

        var requestIds = target.ExtensionRequests.Select(request => request.Id).ToHashSet();
        foreach (var request in source.ExtensionRequests.Where(request => !requestIds.Contains(request.Id)))
            target.ExtensionRequests.Add(new ExtensionRequest
            {
                Id = request.Id, Lead = await Member<TeamLead>(request.Lead.Id), Reason = request.Reason,
                ProposedDate = request.ProposedDate, RequestedAt = request.RequestedAt
            });
        var eventIds = target.Events.Select(item => item.Id).ToHashSet();
        foreach (var item in source.Events.Where(item => !eventIds.Contains(item.Id)))
            target.Events.Add(new TicketEvent
            {
                Id = item.Id, Type = item.Type, ActorId = item.ActorId, OccurredAt = item.OccurredAt,
                Changes = item.Changes.ToDictionary(pair => pair.Key, pair => pair.Value.Clone())
            });
        foreach (var comment in source.Comments)
        {
            var stored = target.Comments.SingleOrDefault(value => value.Id == comment.Id);
            if (stored is null)
            {
                stored = new Comment { Id = comment.Id, Body = comment.Body };
                target.Comments.Add(stored);
            }
            db.Entry(stored).CurrentValues.SetValues(comment);
            stored.Author = await Member<Employee>(comment.Author.Id);
            stored.Recipient = comment.Recipient is null ? null : await Member<Employee>(comment.Recipient.Id);
            if (!stored.Attachments.SequenceEqual(comment.Attachments))
                stored.Attachments = comment.Attachments.Select(file => file with { }).ToList();
        }
    }
}
