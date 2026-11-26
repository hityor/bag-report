namespace bar_report_backend.Data.Entities;

public sealed class Employee
{
    public Guid Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public bool CanRegisterSoftware { get; set; }
}

public sealed class Software
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string TimeZone { get; set; }
    public Guid ManagerId { get; set; }
    public Employee Manager { get; set; } = null!;
    public List<Employee> Testers { get; set; } = [];
    public List<Team> Teams { get; set; } = [];
    public List<SoftwareVersion> Versions { get; set; } = [];
    public List<BugTicket> Tickets { get; set; } = [];
}

public sealed class SoftwareVersion
{
    public Guid Id { get; set; }
    public Guid SoftwareId { get; set; }
    public Software Software { get; set; } = null!;
    public required string Designation { get; set; }
    public DateOnly? ReleaseDate { get; set; }
}

public sealed class Team
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid LeadId { get; set; }
    public Employee Lead { get; set; } = null!;
    public List<Employee> Developers { get; set; } = [];
    public List<Software> Software { get; set; } = [];
}
