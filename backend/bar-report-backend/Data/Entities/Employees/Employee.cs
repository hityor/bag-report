namespace bar_report_backend.Data.Entities;

public abstract class Employee
{
    public Guid Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public bool CanRegisterSoftware { get; set; }
}
