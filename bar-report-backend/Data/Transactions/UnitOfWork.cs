namespace bar_report_backend.Data.Transactions;

public interface UnitOfWork
{
    Task Execute(Func<Task> operation);
}
