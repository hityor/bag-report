using bar_report_backend.Data.Entities;
using bar_report_backend.Models.Filters;

namespace bar_report_backend.Data.Repositories;

public interface TicketRepository
{
    Task<string> NextNumber();

    Task<BugTicket?> FindById(Guid id);

    Task<IReadOnlyList<BugTicket>> ListForMember(Guid actorId, TicketFilter filter);

    Task Save(BugTicket ticket, int expectedVersion);
}
