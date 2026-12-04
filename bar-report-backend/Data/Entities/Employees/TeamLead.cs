namespace bar_report_backend.Data.Entities;

public sealed class TeamLead : Employee
{
    public List<Guid> TeamIds { get; set; } = [];
}
