namespace bar_report_backend.Data.Entities;

public sealed class Tester : Employee
{
    private List<Guid> softwareIds = [];

    private Tester() { }
    public Tester(Guid id, string firstName, string lastName, string email, bool canRegisterSoftware = false,
        IEnumerable<Guid>? softwareIds = null) : base(id, firstName, lastName, email, canRegisterSoftware)
    {
        this.softwareIds = softwareIds?.ToList() ?? [];
    }

    public IReadOnlyList<Guid> SoftwareIds => softwareIds.AsReadOnly();
}
