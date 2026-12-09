using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class DiscussionService(TicketChanges changes, CommentRepository comments, AccessPolicy policy,
    AttachmentStore files, TimeProvider clock)
{
    public async Task<CommentDto> AddComment(Guid ticketId, CommentDraft draft, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var author = await policy.RequireParticipant(actorId, ticket);
        return await Add(ticket, draft, author);
    }

    internal async Task<CommentDto> Add(BugTicket ticket, CommentDraft draft, Employee author)
    {
        var recipientId = draft.RecipientId;
        if (draft.ReplyToId is Guid parentId)
        {
            var parent = (await comments.ListByTicket(ticket.Id)).FirstOrDefault(c => c.Id == parentId)
                ?? throw ServiceException.Invalid("Исходный комментарий не найден в этом тикете.");
            recipientId = parent.Author.Id;
        }
        var recipient = recipientId is Guid id ? await policy.RequireParticipant(id, ticket) : null;
        var comment = new Comment
        {
            Id = Guid.NewGuid(), Body = Input.Text(draft.Body, "Текст комментария"),
            Author = author, Recipient = recipient, ReplyToId = draft.ReplyToId,
            Attachments = await Input.Attachments(draft.Attachments, files), CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        await changes.Save(ticket, author.Id, EventType.COMMENT_ADDED,
            new { commentId = comment.Id, recipientId, comment.ReplyToId }, comment);
        return CommentDto.From(comment);
    }

    public async Task<IReadOnlyList<CommentDto>> ListComments(Guid ticketId, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireParticipant(actorId, ticket);
        return (await comments.ListByTicket(ticketId)).OrderBy(c => c.CreatedAt).Select(CommentDto.From).ToList();
    }
}
