using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

internal static class RepositoryQueries
{
    public static IQueryable<Software> SoftwareFor(BugTrackerDbContext db, Employee actor) => actor switch
    {
        SoftwareManager => db.Software.Where(project => EF.Property<Guid>(project, "ManagerId") == actor.Id),
        Tester => db.Software.Where(project => project.TesterIds.Contains(actor.Id)),
        TeamLead => db.Software.Where(project => db.Teams.Any(team => project.TeamIds.Contains(team.Id)
            && EF.Property<Guid>(team, "LeadId") == actor.Id)),
        Developer => db.Software.Where(project => db.Teams.Any(team => project.TeamIds.Contains(team.Id)
            && team.Developers.Any(developer => developer.Id == actor.Id))),
        _ => db.Software.Where(_ => false)
    };

    public static IQueryable<BugTicket> Tickets(BugTrackerDbContext db) => db.BugTickets
        .Include(ticket => ticket.Reporter)
        .Include(ticket => ticket.Assignees)
        .Include(ticket => ticket.Reports).ThenInclude(report => report.SubmittedBy)
        .Include(ticket => ticket.Reports).ThenInclude(report => report.Verification).ThenInclude(check => check!.Tester)
        .Include(ticket => ticket.CurrentReview).ThenInclude(report => report!.SubmittedBy)
        .Include(ticket => ticket.CurrentReview).ThenInclude(report => report!.Verification).ThenInclude(check => check!.Tester)
        .Include(ticket => ticket.ExtensionRequests).ThenInclude(request => request.Lead)
        .Include(ticket => ticket.Comments).ThenInclude(comment => comment.Author)
        .Include(ticket => ticket.Comments).ThenInclude(comment => comment.Recipient)
        .Include(ticket => ticket.Events)
        .AsSplitQuery();

    public static int Offset(int page, int pageSize)
    {
        if (page < 1 || pageSize < 1 || (long)(page - 1) * pageSize > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(page), "Некорректные параметры страницы.");
        return (page - 1) * pageSize;
    }
}
