using bar_report_backend.Data.Entities;
using bar_report_backend.Models.Filters;

namespace bar_report_backend.Data.Notifications;

public interface NotificationGateway
{
    /// <summary>
    /// Создаёт уведомления по сохранённому событию для адресатов соответствующего сценария
    /// в общей транзакции с тикетом. Для адресного комментария сервис сам вызывает Notify.
    /// </summary>
    Task Publish(Guid ticketId, TicketEvent ticketEvent);

    Task Notify(Notification notification);

    Task<IReadOnlyList<Notification>> ListFor(Guid recipientId, NotificationFilter filter);

    Task MarkRead(Guid id, Guid recipientId);

    Task MarkAllRead(Guid recipientId);
}
