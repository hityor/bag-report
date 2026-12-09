using bar_report_backend.Data.Entities;
using bar_report_backend.Models.Filters;

namespace bar_report_backend.Data.Repositories;

public interface TicketRepository
{
    /// <summary>Резервирует уникальный номер, в том числе при одновременном создании тикетов.</summary>
    Task<string> NextNumber();

    /// <summary>Загружает карточку вместе с участниками, историей, передачами и проверками.</summary>
    Task<BugTicket?> FindById(Guid id);

    /// <summary>
    /// Отбирает доступные сотруднику тикеты по фильтру. До разбиения на страницы сортирует
    /// по рангу (без ранга в конце), затем по приоритету от CRITICAL до LOW, дате создания и номеру.
    /// </summary>
    Task<IReadOnlyList<BugTicket>> ListForMember(Guid actorId, TicketFilter filter);

    /// <summary>
    /// Сохраняет агрегат и новое событие в текущей транзакции. При создании expectedVersion равна 0.
    /// При обновлении сверяет версию с БД и сигнализирует о конфликте через DbUpdateConcurrencyException.
    /// Новая версия уже установлена сервисом.
    /// </summary>
    Task Save(BugTicket ticket, int expectedVersion);
}
