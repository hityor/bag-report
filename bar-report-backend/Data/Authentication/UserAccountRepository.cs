namespace bar_report_backend.Data.Authentication;

public interface UserAccountRepository
{
    Task<UserAccount?> FindByLogin(string normalizedLogin);
    Task<UserAccount?> FindByEmployeeId(Guid employeeId);
    Task Save(UserAccount account);
}
