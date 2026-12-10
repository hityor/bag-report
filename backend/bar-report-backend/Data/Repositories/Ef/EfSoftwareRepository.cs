using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

public sealed class EfSoftwareRepository(BugTrackerDbContext db) : SoftwareRepository
{
    public Task<Software?> FindById(Guid id) => db.Software.Include(project => project.Manager)
        .SingleOrDefaultAsync(project => project.Id == id);

    public async Task<Employee?> FindMember(Guid softwareId, Guid actorId)
    {
        var actor = await db.Employees.FindAsync(actorId);
        return actor is not null && await RepositoryQueries.SoftwareFor(db, actor).AnyAsync(project => project.Id == softwareId)
            ? actor : null;
    }

    public async Task<IReadOnlyList<Software>> ListFor(Guid actorId)
    {
        var actor = await db.Employees.FindAsync(actorId);
        if (actor is null) return [];
        return await RepositoryQueries.SoftwareFor(db, actor).Include(project => project.Manager)
            .AsNoTrackingWithIdentityResolution().OrderBy(project => project.Name).ThenBy(project => project.Id).ToListAsync();
    }

    public async Task Save(Software software)
    {
        if (db.Entry(software).State == EntityState.Detached)
        {
            var manager = await db.SoftwareManagers.FindAsync(software.Manager.Id)
                ?? throw new KeyNotFoundException("Руководитель ПО не найден.");
            var stored = await db.Software.FindAsync(software.Id);
            if (stored is null)
            {
                db.Entry(software).Reference(value => value.Manager).CurrentValue = manager;
                db.Software.Add(software);
            }
            else
            {
                db.Entry(stored).CurrentValues.SetValues(software);
                db.Entry(stored).Reference(value => value.Manager).CurrentValue = manager;
            }
        }
        await db.SaveChangesAsync();
    }

    public async Task<Employee?> GetEmployee(Guid actorId) => await db.Employees.FindAsync(actorId);

    public async Task SaveEmployee(Employee employee)
    {
        if (db.Entry(employee).State == EntityState.Detached)
        {
            var stored = await db.Employees.FindAsync(employee.Id);
            if (stored is null) db.Employees.Add(employee);
            else
            {
                if (stored.GetType() != employee.GetType())
                    throw new InvalidOperationException("Изменение типа сотрудника требует отдельной операции.");
                db.Entry(stored).CurrentValues.SetValues(employee);
            }
        }
        await db.SaveChangesAsync();
    }
}
