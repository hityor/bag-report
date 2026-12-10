namespace bar_report_backend.Data.Entities;

public class ExtensionRequest
{
    private Guid id;
    private TeamLead lead = null!;
    private string reason = null!;
    private DateOnly proposedDate;
    private DateTime requestedAt;

    private ExtensionRequest() { } // EF Core

    public ExtensionRequest(Guid id, TeamLead lead, string reason, DateOnly proposedDate, DateTime requestedAt)
    {
        this.id = id;
        this.lead = lead;
        this.reason = reason;
        this.proposedDate = proposedDate;
        this.requestedAt = requestedAt;
    }

    public Guid Id => id;
    public TeamLead Lead => lead;
    public string Reason => reason;
    public DateOnly ProposedDate => proposedDate;
    public DateTime RequestedAt => requestedAt;
}
