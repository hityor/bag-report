namespace bar_report_backend.Data.Entities;

public sealed class SoftwareManager : Employee
{
    public List<Guid> ManagedSoftwareIds { get; set; } = [];
}
