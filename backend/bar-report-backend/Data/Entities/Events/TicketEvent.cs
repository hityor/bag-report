using System.Collections.ObjectModel;
using System.Text.Json;

namespace bar_report_backend.Data.Entities;

public sealed class TicketEvent
{
    private Guid id;
    private EventType type;
    private Guid actorId;
    private DateTime occurredAt;
    private IReadOnlyDictionary<string, JsonElement> changes = new ReadOnlyDictionary<string, JsonElement>(new Dictionary<string, JsonElement>());

    private TicketEvent() { } // EF Core

    public TicketEvent(Guid id, EventType type, Guid actorId, DateTime occurredAt,
        IReadOnlyDictionary<string, JsonElement> changes)
    {
        this.id = id;
        this.type = type;
        this.actorId = actorId;
        this.occurredAt = occurredAt;
        this.changes = CopyChanges(changes);
    }

    public Guid Id => id;
    public EventType Type => type;
    public Guid ActorId => actorId;
    public DateTime OccurredAt => occurredAt;
    public IReadOnlyDictionary<string, JsonElement> Changes => CopyChanges(changes);

    private static IReadOnlyDictionary<string, JsonElement> CopyChanges(IReadOnlyDictionary<string, JsonElement> source) =>
        new ReadOnlyDictionary<string, JsonElement>(source.ToDictionary(pair => pair.Key, pair => pair.Value.Clone()));
}
