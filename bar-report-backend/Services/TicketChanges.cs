using System.Text.Json;
using System.Transactions;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Notifications;
using bar_report_backend.Data.Repositories;

namespace bar_report_backend.Services;

public sealed class TicketChanges(TicketRepository tickets, NotificationGateway notifications,
    CommentRepository comments, TimeProvider clock)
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

    public async Task Save(BugTicket ticket, Guid actorId, EventType type, object changes, Comment? comment = null)
    {
        var expectedVersion = ticket.Version;
        var now = clock.GetUtcNow().UtcDateTime;
        var ticketEvent = new TicketEvent
        {
            Id = Guid.NewGuid(), ActorId = actorId, Type = type, OccurredAt = now,
            Changes = JsonSerializer.SerializeToElement(changes).Deserialize<Dictionary<string, JsonElement>>()!
        };
        ticket.Events.Add(ticketEvent);
        ticket.Version++;
        ticket.UpdatedAt = now;

        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        await tickets.Save(ticket, expectedVersion);
        if (comment is not null) await comments.Save(ticket.Id, comment);
        if (type != EventType.COMMENT_ADDED)
        {
            await notifications.Publish(ticket.Id, ticketEvent);
        }
        else if (comment?.Recipient is Employee recipient && recipient.Id != actorId)
        {
            await notifications.Notify(new Notification
            {
                Id = Guid.NewGuid(), RecipientId = recipient.Id, TicketId = ticket.Id,
                Type = type, Title = $"Комментарий к {ticket.Number}", Body = comment.Body,
                CreatedAt = now, TargetCommentId = comment.Id, TargetEventId = ticketEvent.Id
            });
        }
        transaction.Complete();
    }
}
