import { getCurrentUser } from './session.js';

const demoNotifications = [
  {
    id: 'bug-019-review', projectId: 'campus', recipientId: 'tester', ticketNumber: 'BUG-019',
    createdAt: '2026-10-07T11:30:00+07:00', title: 'BUG-019 готов к проверке',
    body: 'Проверьте отправку письма восстановления в версии 1.4.2.',
  },
  {
    id: 'bug-021-assigned', projectId: 'campus', recipientId: 'dev-ilya', ticketNumber: 'BUG-021',
    createdAt: '2026-10-06T14:00:00+07:00', title: 'Вам назначен BUG-021',
    body: 'Корзина теряет товары после обновления. Дедлайн — 9 октября.',
  },
  {
    id: 'bug-024-created', projectId: 'campus', recipientId: 'manager', ticketNumber: 'BUG-024',
    createdAt: '2026-10-07T10:42:00+07:00', title: 'Зарегистрирован BUG-024',
    body: 'Не работает подтверждение заказа. Требуется назначить команду.',
  },
];

function inbox(projectId) {
  const { accountId } = getCurrentUser();
  return demoNotifications.filter(item => item.recipientId === accountId && item.projectId === projectId);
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
