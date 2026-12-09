namespace bar_report_backend.Data.Entities;

public sealed class Software
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string TimeZone { get; set; }
    public SoftwareManager Manager { get; set; } = null!;
    public List<Guid> TesterIds { get; set; } = [];
    public List<Guid> TeamIds { get; set; } = [];
}
