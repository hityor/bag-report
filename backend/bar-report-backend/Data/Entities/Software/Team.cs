namespace bar_report_backend.Data.Entities;

public sealed class Team
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public TeamLead Lead { get; set; } = null!;
    public List<Developer> Developers { get; set; } = [];
}
