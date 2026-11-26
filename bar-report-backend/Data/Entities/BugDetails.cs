namespace bar_report_backend.Data.Entities;

public class BugDetails
{
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public required string Description { get; set; }
    public required string ExpectedResult { get; set; }
    public required string ActualResult { get; set; }
    public Priority Priority { get; set; }
    public List<string> ReproductionSteps { get; set; } = [];
}
