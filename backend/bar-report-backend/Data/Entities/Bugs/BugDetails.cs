namespace bar_report_backend.Data.Entities;

public sealed record BugDetails
{
    public required string Description { get; init; }
    public required string ExpectedResult { get; init; }
    public required string ActualResult { get; init; }
    public Priority Priority { get; init; }
    public IReadOnlyList<string> ReproductionSteps { get; init; } = new List<string>();
    public IReadOnlyList<AttachmentRef> Attachments { get; init; } = new List<AttachmentRef>();

    public bool Equals(BugDetails? other) => other is not null
        && Description == other.Description
        && ExpectedResult == other.ExpectedResult
        && ActualResult == other.ActualResult
        && Priority == other.Priority
        && ReproductionSteps.SequenceEqual(other.ReproductionSteps)
        && Attachments.SequenceEqual(other.Attachments);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Description);
        hash.Add(ExpectedResult);
        hash.Add(ActualResult);
        hash.Add(Priority);
        foreach (var step in ReproductionSteps)
            hash.Add(step);
        foreach (var attachment in Attachments)
            hash.Add(attachment);
        return hash.ToHashCode();
    }
}
