using bar_report_backend.Data.Storage;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Repositories.Ef;

public sealed class EfAttachmentRepository(BugTrackerDbContext db) : AttachmentRepository
{
    public Task<UploadedAttachment?> FindById(Guid id) => db.UploadedAttachments.AsNoTracking()
        .SingleOrDefaultAsync(attachment => attachment.Id == id);

    public async Task Save(UploadedAttachment attachment)
    {
        db.UploadedAttachments.Add(attachment);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AttachmentUse>> FindUses(Guid id)
    {
        var uri = AttachmentUris.For(id);
        var legacy = AttachmentUris.Legacy(id);
        var tickets = await db.BugTickets.Where(ticket =>
                ticket.Details.Attachments.Any(attachment => attachment.Uri == uri || attachment.Uri == legacy)
                || ticket.Reports.Any(report => report.Verification != null
                    && report.Verification.Attachments.Any(attachment => attachment.Uri == uri || attachment.Uri == legacy)))
            .Select(ticket => new AttachmentUse(ticket.Id, false)).ToListAsync();
        var comments = await db.BugTickets.Where(ticket => ticket.Comments.Any(comment =>
                comment.Attachments.Any(attachment => attachment.Uri == uri || attachment.Uri == legacy)))
            .Select(ticket => new AttachmentUse(ticket.Id, true)).ToListAsync();
        return tickets.Concat(comments).ToList();
    }
}
