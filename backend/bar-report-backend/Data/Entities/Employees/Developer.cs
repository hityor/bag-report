namespace bar_report_backend.Data.Entities;

public sealed class Developer : Employee
{
    public List<Guid> TeamIds { get; set; } = [];
}
