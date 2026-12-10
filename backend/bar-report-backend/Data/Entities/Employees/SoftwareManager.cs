namespace bar_report_backend.Data.Entities;

public sealed class SoftwareManager : Employee
{
    private List<Guid> managedSoftwareIds = [];

    private SoftwareManager() { }
    public SoftwareManager(Guid id, string firstName, string lastName, string email, bool canRegisterSoftware = false,
        IEnumerable<Guid>? managedSoftwareIds = null) : base(id, firstName, lastName, email, canRegisterSoftware)
    {
        this.managedSoftwareIds = managedSoftwareIds?.ToList() ?? [];
    }

    public IReadOnlyList<Guid> ManagedSoftwareIds => managedSoftwareIds.AsReadOnly();
    internal void AddManagedSoftware(Guid id)
    {
        if (!managedSoftwareIds.Contains(id)) managedSoftwareIds.Add(id);
    }
}
