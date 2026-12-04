using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Repositories;

public interface CommentRepository
{
    Task<IReadOnlyList<Comment>> ListByTicket(Guid ticketId);

    Task Save(Guid ticketId, Comment comment);
}
