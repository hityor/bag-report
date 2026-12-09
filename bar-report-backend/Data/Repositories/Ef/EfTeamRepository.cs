using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

public sealed class EfTeamRepository(BugTrackerDbContext db) : TeamRepository
{
    public Task<Team?> FindById(Guid id) => db.Teams.Include(team => team.Lead).Include(team => team.Developers)
        .AsSplitQuery().SingleOrDefaultAsync(team => team.Id == id);

    public async Task<IReadOnlyList<Team>> ListBySoftware(Guid softwareId) => await db.Teams
        .Where(team => db.Software.Any(project => project.Id == softwareId && project.TeamIds.Contains(team.Id)))
        .Include(team => team.Lead).Include(team => team.Developers).AsSplitQuery().AsNoTracking()
        .OrderBy(team => team.Name).ThenBy(team => team.Id).ToListAsync();

    public Task<bool> BelongsToSoftware(Guid teamId, Guid softwareId) => db.Software
        .AnyAsync(project => project.Id == softwareId && project.TeamIds.Contains(teamId)
            && db.Teams.Any(team => team.Id == teamId));

    public Task<bool> HasDeveloper(Guid teamId, Guid actorId) => db.Teams
        .AnyAsync(team => team.Id == teamId && team.Developers.Any(developer => developer.Id == actorId));
}
