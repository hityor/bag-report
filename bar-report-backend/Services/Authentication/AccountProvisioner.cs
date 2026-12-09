using bar_report_backend.Data.Authentication;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Transactions;
using Microsoft.AspNetCore.Identity;

namespace bar_report_backend.Services.Authentication;

public sealed class AccountProvisioner(SoftwareRepository employees, UserAccountRepository accounts,
    IPasswordHasher<UserAccount> hasher, UnitOfWork unitOfWork)
{
    public async Task Create(Guid employeeId, string login, string password)
    {
        AccountCredentials.ValidatePassword(password);
        var normalized = AccountCredentials.NormalizeLogin(login);
        var employee = await employees.GetEmployee(employeeId) ?? throw new KeyNotFoundException("Сотрудник не найден.");
        await Save(employee, login, normalized, password, createEmployee: false);
    }

    public Task CreateEmployee(Employee employee, string login, string password)
    {
        AccountCredentials.ValidatePassword(password);
        return Save(employee, login, AccountCredentials.NormalizeLogin(login), password, createEmployee: true);
    }

    private Task Save(Employee employee, string login, string normalized, string password, bool createEmployee) =>
        unitOfWork.Execute(async () =>
        {
            if (await accounts.FindByEmployeeId(employee.Id) is not null || await accounts.FindByLogin(normalized) is not null)
                throw new InvalidOperationException("Учётная запись сотрудника или логин уже существуют.");
            var account = new UserAccount
            {
                EmployeeId = employee.Id, Employee = employee, Login = login.Trim(), NormalizedLogin = normalized, PasswordHash = ""
            };
            account.PasswordHash = hasher.HashPassword(account, password);
            if (createEmployee) await employees.SaveEmployee(employee);
            await accounts.Save(account);
        });

    public async Task ResetPassword(string login, string password)
    {
        AccountCredentials.ValidatePassword(password);
        var account = await accounts.FindByLogin(AccountCredentials.NormalizeLogin(login))
            ?? throw new KeyNotFoundException("Учётная запись не найдена.");
        account.PasswordHash = hasher.HashPassword(account, password);
        account.SecurityStamp = Guid.NewGuid();
        await accounts.Save(account);
    }
}
