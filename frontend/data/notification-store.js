import { formatDeadline } from '../dates.js';
import { getCurrentUser } from './session.js';
import { listComments, listTickets, ticketHistory } from './ticket-store.js';

function eventMessage(event, ticket) {
  const number = ticket.number;
  switch (event.type) {
    case 'TICKET_CREATED': return [`Зарегистрирован ${number}`, ticket.title];
    case 'TEAM_ASSIGNED': return [`${number} назначен вашей команде`, ticket.title];
    case 'DEVELOPER_ASSIGNED': return [`Вам назначен ${number}`, ticket.title];
    case 'DEADLINE_SET': return [`Изменён дедлайн ${number}`, formatDeadline(event.deadline)];
    case 'FIX_ORDER_SET': return [`Изменена очерёдность ${number}`, `Ранг ${event.rank} · ${event.reason}`];
    case 'HANDED_OFF': return [`${number} готов к проверке`, `Версия ${event.version} · ${event.summary}`];
    case 'PROBLEM_REPORTED': return [
      event.outcome === 'DELAYED' ? `Задержка исправления ${number}` : `Не удалось исправить ${number}`, event.reason,
    ];
    case 'REVIEW_RECORDED': return [
      event.outcome === 'CLOSED' ? `${number} закрыт` : `${number} возвращён на доработку`, event.note || ticket.title,
    ];
  }
}

function inbox(projectId) {
  const { accountId } = getCurrentUser();
  const items = [];
  for (const ticket of listTickets().filter(item => item.softwareId === projectId)) {
    const context = { projectId, recipientId: accountId, ticketNumber: ticket.number };
    for (const event of ticketHistory(ticket)) {
      if (!event.recipientIds?.includes(accountId)) continue;
      const [title, body] = eventMessage(event, ticket);
      items.push({ ...context, id: event.id, eventId: event.id, title, body, createdAt: event.createdAt });
    }
    for (const comment of listComments(ticket)) {
      if (comment.recipientId !== accountId) continue;
      const action = comment.replyToId ? 'Ответ на ваш комментарий' : 'Комментарий для вас';
      items.push({
        ...context, id: comment.id, commentId: comment.id, createdAt: comment.createdAt,
        title: `${ticket.number} · ${action}`, body: `${comment.authorName}: ${comment.text}`,
      });
    }
  }
  return items;
}

function readKey(item) {
  return `opp-bug-tracker:notification-read:v1:${item.recipientId}:${item.projectId}:${item.id}`;
}

export function listNotifications(projectId) {
  return inbox(projectId)
    .map(item => ({ ...item, readAt: localStorage.getItem(readKey(item)) }))
    .sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt));
}

function markRead(item, readAt) {
  const key = readKey(item);
  if (localStorage.getItem(key) === null) localStorage.setItem(key, readAt);
}

export function markNotificationRead(projectId, id) {
  const item = inbox(projectId).find(notification => notification.id === id);
  if (item) markRead(item, new Date().toISOString());
}

export function markAllNotificationsRead(projectId) {
  const readAt = new Date().toISOString();
  for (const item of inbox(projectId)) markRead(item, readAt);
}
