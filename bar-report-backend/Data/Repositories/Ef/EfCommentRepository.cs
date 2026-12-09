using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

public sealed class EfCommentRepository(BugTrackerDbContext db) : CommentRepository
{
    public async Task<IReadOnlyList<Comment>> ListByTicket(Guid ticketId) => await db.Comments
        .Where(comment => EF.Property<Guid>(comment, "BugTicketId") == ticketId)
        .Include(comment => comment.Author).Include(comment => comment.Recipient)
        .AsNoTrackingWithIdentityResolution().OrderBy(comment => comment.CreatedAt).ThenBy(comment => comment.Id).ToListAsync();

    public async Task Save(Guid ticketId, Comment comment)
    {
        var storedTicketId = await db.Comments.Where(stored => stored.Id == comment.Id)
            .Select(stored => (Guid?)EF.Property<Guid>(stored, "BugTicketId")).SingleOrDefaultAsync();
        if (storedTicketId is Guid owner && owner != ticketId)
            throw new InvalidOperationException("Комментарий принадлежит другому тикету.");
        if (storedTicketId is null)
        {
            if (db.Entry(comment.Author).State == EntityState.Detached) db.Attach(comment.Author);
            if (comment.Recipient is not null && db.Entry(comment.Recipient).State == EntityState.Detached)
                db.Attach(comment.Recipient);
            db.Comments.Add(comment);
        }
        else if (db.Entry(comment).State == EntityState.Detached) db.Comments.Update(comment);
        db.Entry(comment).Property<Guid>("BugTicketId").CurrentValue = ticketId;
        await db.SaveChangesAsync();
    }
}
