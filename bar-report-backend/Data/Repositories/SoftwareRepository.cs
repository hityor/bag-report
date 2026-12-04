using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Repositories;

public interface SoftwareRepository
{
    Task<Software?> FindById(Guid id);

    Task<Employee?> FindMember(Guid softwareId, Guid actorId);

    Task<IReadOnlyList<Software>> ListFor(Guid actorId);

    Task Save(Software software);

    Task<Employee?> GetEmployee(Guid actorId);

    Task SaveEmployee(Employee employee);
}
