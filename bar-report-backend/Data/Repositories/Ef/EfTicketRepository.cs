using bar_report_backend.Data.Entities;
using bar_report_backend.Models.Filters;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

public sealed class EfTicketRepository(BugTrackerDbContext db) : TicketRepository
{
    public async Task<string> NextNumber()
    {
        var number = await db.Database.SqlQuery<long>($"SELECT nextval('\"TicketNumbers\"') AS \"Value\"").SingleAsync();
        return $"BUG-{number:D6}";
    }

    public Task<BugTicket?> FindById(Guid id) => RepositoryQueries.Tickets(db)
        .SingleOrDefaultAsync(ticket => ticket.Id == id);

    public async Task<IReadOnlyList<BugTicket>> ListForMember(Guid actorId, TicketFilter filter)
    {
        var offset = RepositoryQueries.Offset(filter.Page, filter.PageSize);
        var actor = await db.Employees.FindAsync(actorId);
        if (actor is null) return [];
        var softwareIds = RepositoryQueries.SoftwareFor(db, actor).Select(project => project.Id);
        var query = RepositoryQueries.Tickets(db).AsNoTrackingWithIdentityResolution()
            .Where(ticket => softwareIds.Contains(ticket.SoftwareId));
        if (filter.SoftwareId is Guid softwareId) query = query.Where(ticket => ticket.SoftwareId == softwareId);
        if (filter.TeamId is Guid teamId) query = query.Where(ticket => ticket.TeamId == teamId);
        if (filter.Status is BugStatus status) query = query.Where(ticket => ticket.Status == status);
        if (filter.Priority is Priority priority) query = query.Where(ticket => ticket.Details.Priority == priority);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = "%" + filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(ticket => EF.Functions.ILike(ticket.Number, search, "\\")
                || EF.Functions.ILike(ticket.Title, search, "\\"));
        }
        return await query.OrderBy(ticket => ticket.FixOrder == null).ThenBy(ticket => ticket.FixOrder!.Rank)
            .ThenBy(ticket => ticket.Details.Priority == Priority.CRITICAL ? 0 : ticket.Details.Priority == Priority.HIGH ? 1
                : ticket.Details.Priority == Priority.MEDIUM ? 2 : 3)
            .ThenBy(ticket => ticket.CreatedAt).ThenBy(ticket => ticket.Number)
            .Skip(offset).Take(filter.PageSize).ToListAsync();
    }

    public async Task Save(BugTicket ticket, int expectedVersion)
    {
        if (ticket.Version != checked(expectedVersion + 1))
            throw new ArgumentException("Новая версия должна быть на единицу больше ожидаемой.", nameof(ticket));
        var entry = db.Entry(ticket);
        if (entry.State == EntityState.Detached)
        {
            if (expectedVersion == 0)
            {
                if (db.Entry(ticket.Reporter).State == EntityState.Detached) db.Attach(ticket.Reporter);
                db.BugTickets.Add(ticket);
            }
            else
            {
                var stored = await RepositoryQueries.Tickets(db).SingleOrDefaultAsync(value => value.Id == ticket.Id);
                if (stored is null || stored.Version != expectedVersion) throw new DbUpdateConcurrencyException();
                await DetachedTicketMerge.Apply(db, ticket, stored);
                ticket = stored;
                entry = db.Entry(ticket);
            }
        }
        if (expectedVersion != 0)
        {
            entry.State = EntityState.Modified;
            entry.Property(value => value.Version).OriginalValue = expectedVersion;
            await TrackNewHistory(ticket);
        }
        await db.SaveChangesAsync();
    }

    private async Task TrackNewHistory(BugTicket ticket)
    {
        var reportIds = await db.WorkReports.Where(report => EF.Property<Guid>(report, "BugTicketId") == ticket.Id)
            .Select(report => report.Id).ToListAsync();
        var verificationIds = await db.Verifications.Where(check => reportIds.Contains(EF.Property<Guid>(check, "WorkReportId")))
            .Select(check => check.Id).ToListAsync();
        foreach (var report in ticket.Reports)
        {
            if (!reportIds.Contains(report.Id)) db.WorkReports.Add(report);
            if (report.Verification is not null && !verificationIds.Contains(report.Verification.Id))
                db.Verifications.Add(report.Verification);
        }
        var eventIds = await db.TicketEvents.Where(item => EF.Property<Guid>(item, "BugTicketId") == ticket.Id)
            .Select(item => item.Id).ToListAsync();
        foreach (var item in ticket.Events)
            if (!eventIds.Contains(item.Id)) db.TicketEvents.Add(item);
        var requestIds = await db.ExtensionRequests.Where(request => EF.Property<Guid>(request, "BugTicketId") == ticket.Id)
            .Select(request => request.Id).ToListAsync();
        foreach (var request in ticket.ExtensionRequests)
            if (!requestIds.Contains(request.Id)) db.ExtensionRequests.Add(request);
        var commentIds = await db.Comments.Where(comment => EF.Property<Guid>(comment, "BugTicketId") == ticket.Id)
            .Select(comment => comment.Id).ToListAsync();
        foreach (var comment in ticket.Comments)
            if (!commentIds.Contains(comment.Id)) db.Comments.Add(comment);
    }
}
