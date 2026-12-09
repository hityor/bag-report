namespace bar_report_backend.Data.Entities;

public sealed record FixOrder
{
    public int Rank { get; init; }
    public required string Reason { get; init; }
}
