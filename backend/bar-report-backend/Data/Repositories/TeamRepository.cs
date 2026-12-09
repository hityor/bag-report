using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Repositories;

public interface TeamRepository
{
    Task<Team?> FindById(Guid id);

    Task<IReadOnlyList<Team>> ListByIds(IReadOnlyCollection<Guid> ids);

    Task<bool> BelongsToSoftware(Guid teamId, Guid softwareId);

    Task<bool> HasDeveloper(Guid teamId, Guid actorId);
}
