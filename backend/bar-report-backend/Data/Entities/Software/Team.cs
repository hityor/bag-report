namespace bar_report_backend.Data.Entities;

public sealed class Team
{
    private Guid id;
    private string name = null!;
    private TeamLead lead = null!;
    private List<Developer> developers = [];

    private Team() { }
    public Team(Guid id, string name, TeamLead lead, IEnumerable<Developer> developers)
    {
        this.id = id;
        this.name = name;
        this.lead = lead;
        this.developers = developers.ToList();
    }

    public Guid Id => id;
    public string Name => name;
    public TeamLead Lead => lead;
    public IReadOnlyList<Developer> Developers => developers.AsReadOnly();
}
