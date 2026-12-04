namespace bar_report_backend.Models;

public sealed record ProfileView
{
    public Guid EmployeeId { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
    public IReadOnlyList<Guid> SoftwareIds { get; init; } = [];
    public IReadOnlyList<Guid> TeamIds { get; init; } = [];
}
