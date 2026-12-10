namespace bar_report_backend.Data.Entities;

public sealed class TeamLead : Employee
{
    private List<Guid> teamIds = [];

    private TeamLead() { }
    public TeamLead(Guid id, string firstName, string lastName, string email, bool canRegisterSoftware = false,
        IEnumerable<Guid>? teamIds = null) : base(id, firstName, lastName, email, canRegisterSoftware)
    {
        this.teamIds = teamIds?.ToList() ?? [];
    }

    public IReadOnlyList<Guid> TeamIds => teamIds.AsReadOnly();
}
