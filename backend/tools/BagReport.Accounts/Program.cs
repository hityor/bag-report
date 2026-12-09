using System.ComponentModel.DataAnnotations;
using System.Text;
using bar_report_backend.Data;
using bar_report_backend.Data.Entities;
using bar_report_backend.Services;
using bar_report_backend.Services.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

if (args.Length == 0 || args[0] is "--help" or "help")
{
    Console.WriteLine("create [--login LOGIN] [--employee-id GUID]");
    Console.WriteLine("create [--login LOGIN] [--role Tester|Developer|TeamLead|SoftwareManager] [--first-name NAME] [--last-name NAME] [--email EMAIL] [--can-register-software]");
    Console.WriteLine("reset-password [--login LOGIN]");
    return 0;
}

try
{
    var command = args[0];
    if (command is not ("create" or "reset-password")) throw new ArgumentException("Неизвестная команда.");
    var options = Parse(args[1..]);
    var login = Text(options.GetValueOrDefault("login"), "Логин: ");
    var configuration = new ConfigurationBuilder().AddUserSecrets<BugTrackerDbContextFactory>(optional: true)
        .AddEnvironmentVariables().Build();
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddBugTrackerPersistence(configuration, AppContext.BaseDirectory).AddBugTrackerApplication();
    await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    await using var scope = provider.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Database.MigrateAsync();
    var provisioner = scope.ServiceProvider.GetRequiredService<AccountProvisioner>();
    if (command == "reset-password")
    {
        await provisioner.ResetPassword(login, Password());
        Console.WriteLine("Пароль изменён. Ранее выданные cookie больше не действуют.");
        return 0;
    }
    if (options.TryGetValue("employee-id", out var value))
    {
        if (!Guid.TryParse(value, out var employeeId)) throw new ArgumentException("Некорректный EmployeeId.");
        await provisioner.Create(employeeId, login, Password());
        Console.WriteLine($"Учётная запись создана для сотрудника {employeeId}.");
        return 0;
    }
    var role = Text(options.GetValueOrDefault("role"), "Роль (Tester, Developer, TeamLead, SoftwareManager): ");
    Employee employee = role.ToUpperInvariant() switch
    {
        "TESTER" => new Tester { FirstName = "", LastName = "", Email = "" },
        "DEVELOPER" => new Developer { FirstName = "", LastName = "", Email = "" },
        "TEAMLEAD" => new TeamLead { FirstName = "", LastName = "", Email = "" },
        "SOFTWAREMANAGER" => new SoftwareManager { FirstName = "", LastName = "", Email = "" },
        _ => throw new ArgumentException("Неизвестная роль.")
    };
    employee.Id = Guid.NewGuid();
    employee.FirstName = Text(options.GetValueOrDefault("first-name"), "Имя: ");
    employee.LastName = Text(options.GetValueOrDefault("last-name"), "Фамилия: ");
    employee.Email = Text(options.GetValueOrDefault("email"), "Электронная почта: ");
    if (!new EmailAddressAttribute().IsValid(employee.Email)) throw new ArgumentException("Некорректный адрес почты.");
    employee.CanRegisterSoftware = options.ContainsKey("can-register-software");
    if (!employee.CanRegisterSoftware && !Console.IsInputRedirected)
    {
        Console.Write("Разрешить создание ПО? [y/N]: ");
        employee.CanRegisterSoftware = Console.ReadLine()?.Trim().Equals("y", StringComparison.OrdinalIgnoreCase) == true;
    }
    await provisioner.CreateEmployee(employee, login, Password());
    Console.WriteLine($"Сотрудник и учётная запись созданы. EmployeeId: {employee.Id}.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static Dictionary<string, string> Parse(string[] values)
{
    var result = new Dictionary<string, string>(StringComparer.Ordinal);
    var names = new HashSet<string> { "login", "employee-id", "role", "first-name", "last-name", "email", "can-register-software" };
    for (var index = 0; index < values.Length; index++)
    {
        var key = values[index].StartsWith("--", StringComparison.Ordinal) ? values[index][2..] : "";
        if (!names.Contains(key) || result.ContainsKey(key)) throw new ArgumentException("Некорректные параметры команды.");
        if (key == "can-register-software") { result[key] = "true"; continue; }
        if (++index >= values.Length) throw new ArgumentException($"Не указано значение --{key}.");
        result[key] = values[index];
    }
    return result;
}

static string Text(string? value, string prompt)
{
    if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
    if (Console.IsInputRedirected) throw new ArgumentException($"Не задан параметр: {prompt}");
    Console.Write(prompt);
    return !string.IsNullOrWhiteSpace(value = Console.ReadLine()) ? value.Trim()
        : throw new ArgumentException("Значение не может быть пустым.");
}

static string Password()
{
    var provided = Environment.GetEnvironmentVariable("BAG_REPORT_ACCOUNT_PASSWORD");
    if (provided is not null) return provided;
    if (Console.IsInputRedirected) throw new ArgumentException("Для автоматизации задайте BAG_REPORT_ACCOUNT_PASSWORD.");
    var password = ReadSecret("Пароль (15–1024 символа): ");
    if (password != ReadSecret("Повторите пароль: ")) throw new ArgumentException("Пароли не совпадают.");
    return password;
}

static string ReadSecret(string prompt)
{
    Console.Write(prompt);
    var value = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
        if (key.Key == ConsoleKey.Backspace) { if (value.Length > 0) value.Length--; continue; }
        if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
    }
}
