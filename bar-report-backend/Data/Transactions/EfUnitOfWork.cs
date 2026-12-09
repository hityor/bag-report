using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Transactions;

public sealed class EfUnitOfWork(BugTrackerDbContext db) : UnitOfWork
{
    public async Task Execute(Func<Task> operation)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            await operation();
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await operation();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
