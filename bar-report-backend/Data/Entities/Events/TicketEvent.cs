using System.Text.Json;

namespace bar_report_backend.Data.Entities;

public sealed class TicketEvent
{
    public Guid Id { get; init; }
    public EventType Type { get; init; }
    public Guid ActorId { get; init; }
    public DateTime OccurredAt { get; init; }
    public IReadOnlyDictionary<string, JsonElement> Changes { get; init; } = new Dictionary<string, JsonElement>();
}
