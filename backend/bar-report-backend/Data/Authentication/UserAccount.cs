using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Authentication;

public sealed class UserAccount
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public required string Login { get; set; }
    public required string NormalizedLogin { get; set; }
    public required string PasswordHash { get; set; }
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
}
