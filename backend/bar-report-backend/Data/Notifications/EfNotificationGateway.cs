using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories.Ef;
using bar_report_backend.Data.Transactions;
using bar_report_backend.Models.Filters;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data.Notifications;

public sealed class EfNotificationGateway(BugTrackerDbContext db, UnitOfWork unitOfWork, TimeProvider clock)
    : NotificationGateway
{
    public Task Publish(Guid ticketId, TicketEvent ticketEvent) => unitOfWork.Execute(async () =>
    {
        if (!Enum.IsDefined(ticketEvent.Type)) throw new ArgumentOutOfRangeException(nameof(ticketEvent));
        if (!await db.TicketEvents.AnyAsync(item => item.Id == ticketEvent.Id
            && EF.Property<Guid>(item, "BugTicketId") == ticketId))
            throw new KeyNotFoundException("Сохранённое событие тикета не найдено.");

        var ticket = await db.BugTickets.Include(item => item.Reporter).Include(item => item.Assignees)
            .AsSplitQuery().SingleAsync(item => item.Id == ticketId);
        var managerId = await db.Software.Where(project => project.Id == ticket.SoftwareId)
            .Select(project => EF.Property<Guid>(project, "ManagerId")).SingleAsync();
        var recipients = ticket.Assignees.Select(member => member.Id).Append(ticket.Reporter.Id).Append(managerId).ToHashSet();
        if (ticket.TeamId is Guid teamId)
        {
            var leadId = await db.Teams.Where(team => team.Id == teamId)
                .Select(team => (Guid?)EF.Property<Guid>(team, "LeadId")).SingleOrDefaultAsync();
            if (leadId is Guid lead) recipients.Add(lead);
        }
        recipients.Remove(ticketEvent.ActorId);
        var existing = await db.Notifications.Where(note => note.TargetEventId == ticketEvent.Id)
            .Select(note => note.RecipientId).ToListAsync();
        recipients.ExceptWith(existing);
        var description = ticketEvent.Type switch
        {
            EventType.TEAM_ASSIGNED => "Назначена ответственная команда",
            EventType.DEADLINE_SET => "Установлен срок исправления",
            EventType.DEVELOPER_ASSIGNED => "Назначены исполнители",
            EventType.HANDED_OFF => "Исправление передано на проверку",
            EventType.REVIEW_RECORDED => ticket.Status == BugStatus.CLOSED ? "Исправление подтверждено" : "Требуется доработка",
            _ => throw new ArgumentOutOfRangeException(nameof(ticketEvent))
        };
        var now = clock.GetUtcNow().UtcDateTime;
        db.Notifications.AddRange(recipients.Select(recipient => new Notification
        {
            Id = Guid.NewGuid(), RecipientId = recipient, TicketId = ticketId, Type = ticketEvent.Type,
            Title = $"{ticket.Number}: {description}", Body = ticket.Title, CreatedAt = now, TargetEventId = ticketEvent.Id
        }));
        await db.SaveChangesAsync();
    });

    public async Task Notify(Notification notification)
    {
        if (!Enum.IsDefined(notification.Type)) throw new ArgumentOutOfRangeException(nameof(notification));
        if (await db.Notifications.AnyAsync(stored => stored.Id == notification.Id)) return;
        if (notification.CreatedAt == default) notification.CreatedAt = clock.GetUtcNow().UtcDateTime;
        db.Notifications.Add(notification);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Notification>> ListFor(Guid recipientId, NotificationFilter filter)
    {
        var offset = RepositoryQueries.Offset(filter.Page, filter.PageSize);
        var query = db.Notifications.AsNoTracking().Where(note => note.RecipientId == recipientId);
        if (filter.Type is EventType type) query = query.Where(note => note.Type == type);
        if (filter.IsRead is bool isRead) query = query.Where(note => note.ReadAt.HasValue == isRead);
        return await query.OrderByDescending(note => note.CreatedAt).ThenByDescending(note => note.Id)
            .Skip(offset).Take(filter.PageSize).ToListAsync();
    }

    public async Task MarkRead(Guid id, Guid recipientId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var changed = await db.Notifications.Where(note => note.Id == id && note.RecipientId == recipientId && note.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(note => note.ReadAt, now));
        if (changed == 0 && !await db.Notifications.AnyAsync(note => note.Id == id && note.RecipientId == recipientId))
            throw new KeyNotFoundException("Уведомление не найдено.");
    }

    public async Task MarkAllRead(Guid recipientId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        await db.Notifications.Where(note => note.RecipientId == recipientId && note.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(note => note.ReadAt, now));
    }
}
