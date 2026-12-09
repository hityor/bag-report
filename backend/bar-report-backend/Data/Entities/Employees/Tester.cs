namespace bar_report_backend.Data.Entities;

public sealed class Tester : Employee
{
    public List<Guid> SoftwareIds { get; set; } = [];
}
