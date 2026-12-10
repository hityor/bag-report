namespace bar_report_backend.Data.Entities;

public sealed class Software
{
    private Guid id;
    private string name = null!;
    private string description = null!;
    private string timeZone = null!;
    private SoftwareManager manager = null!;
    private List<Guid> testerIds = [];
    private List<Guid> teamIds = [];

    private Software() { }
    public Software(Guid id, string name, string description, string timeZone, SoftwareManager manager,
        IEnumerable<Guid>? testerIds = null, IEnumerable<Guid>? teamIds = null)
    {
        this.id = id;
        this.name = name;
        this.description = description;
        this.timeZone = timeZone;
        this.manager = manager;
        this.testerIds = testerIds?.ToList() ?? [];
        this.teamIds = teamIds?.ToList() ?? [];
    }

    public Guid Id => id;
    public string Name => name;
    public string Description => description;
    public string TimeZone => timeZone;
    public SoftwareManager Manager => manager;
    public IReadOnlyList<Guid> TesterIds => testerIds.AsReadOnly();
    public IReadOnlyList<Guid> TeamIds => teamIds.AsReadOnly();
}
