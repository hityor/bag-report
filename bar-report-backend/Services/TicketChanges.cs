using System.Text.Json;
using bar_report_backend.Data.Transactions;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Notifications;
using bar_report_backend.Data.Repositories;

namespace bar_report_backend.Services;

public sealed class TicketChanges(TicketRepository tickets, NotificationGateway notifications,
    CommentRepository comments, TimeProvider clock, UnitOfWork unitOfWork, AttachmentService attachments)
{
    public async Task<BugTicket> Get(Guid id) =>
        await tickets.FindById(id) ?? throw ServiceException.Missing("Тикет не найден.");

    public static void RequireOpen(BugTicket ticket)
    {
        if (ticket.Status == BugStatus.CLOSED) throw ServiceException.Conflict("Тикет закрыт.");
    }

    public static void RequireTeamWork(BugTicket ticket)
    {
        if (ticket.TeamId is null || ticket.Status is not (BugStatus.TEAM_ASSIGNED or BugStatus.IN_PROGRESS
            or BugStatus.DELAYED or BugStatus.FAILED or BugStatus.REWORK))
            throw ServiceException.Conflict("Тикет недоступен для работы команды в текущем статусе.");
    }

    public async Task Save(BugTicket ticket, Guid actorId, EventType? type = null, object? changes = null,
        Comment? comment = null, IReadOnlyList<AttachmentRef>? attachmentClaims = null)
    {
        var expectedVersion = ticket.Version;
        var now = clock.GetUtcNow().UtcDateTime;
        TicketEvent? ticketEvent = type is EventType eventType ? new TicketEvent
        {
            Id = Guid.NewGuid(), ActorId = actorId, Type = eventType, OccurredAt = now,
            Changes = JsonSerializer.SerializeToElement(changes ?? new { }).Deserialize<Dictionary<string, JsonElement>>()!
        } : null;
        if (ticketEvent is not null) ticket.Events.Add(ticketEvent);
        ticket.Version++;
        ticket.UpdatedAt = now;

        await unitOfWork.Execute(async () =>
        {
            await tickets.Save(ticket, expectedVersion);
            var files = comment?.Attachments ?? attachmentClaims;
            if (files is { Count: > 0 }) await attachments.Claim(files, ticket, actorId, discussionOnly: comment is not null);
            if (comment is not null)
            {
                ticket.Comments.Add(comment);
                await comments.Save(ticket.Id, comment);
                if (comment.Recipient is { } recipient && recipient.Id != comment.Author.Id)
                {
                    var addressed = comment.ReplyToId is null;
                    await notifications.Notify(new Notification
                    {
                        Id = Guid.NewGuid(), RecipientId = recipient.Id, TicketId = ticket.Id,
                        Type = addressed ? EventType.COMMENT_ADDRESSED : EventType.COMMENT_REPLIED,
                        Title = ticket.Number + (addressed ? ": Комментарий для вас" : ": Ответ на ваш комментарий"),
                        Body = $"{comment.Author.FirstName} {comment.Author.LastName}: "
                            + (comment.Body.Length > 240 ? string.Concat(comment.Body.EnumerateRunes().Take(239)) + "…" : comment.Body),
                        CreatedAt = comment.CreatedAt, TargetCommentId = comment.Id
                    });
                }
            }
            if (ticketEvent is not null) await notifications.Publish(ticket.Id, ticketEvent);
        });
    }
}
