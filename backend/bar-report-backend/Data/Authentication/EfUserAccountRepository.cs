using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Authentication;

public sealed class EfUserAccountRepository(BugTrackerDbContext db) : UserAccountRepository
{
    public Task<UserAccount?> FindByLogin(string normalizedLogin) => db.UserAccounts
        .Include(account => account.Employee).SingleOrDefaultAsync(account => account.NormalizedLogin == normalizedLogin);

    public Task<UserAccount?> FindByEmployeeId(Guid employeeId) => db.UserAccounts
        .Include(account => account.Employee).SingleOrDefaultAsync(account => account.EmployeeId == employeeId);

    public async Task Save(UserAccount account)
    {
        if (db.Entry(account).State == EntityState.Detached)
        {
            if (await db.UserAccounts.AnyAsync(stored => stored.EmployeeId == account.EmployeeId))
                throw new InvalidOperationException("Для изменения загрузите учётную запись из репозитория.");
            if (db.Entry(account.Employee).State == EntityState.Detached) db.Attach(account.Employee);
            db.UserAccounts.Add(account);
        }
        await db.SaveChangesAsync();
    }
}
