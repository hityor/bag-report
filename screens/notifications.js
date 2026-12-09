import { listNotifications, markAllNotificationsRead, markNotificationRead } from '../data/notification-store.js';
import { cloneTemplate, dateTimeFormat, ticketHref } from '../ui.js';

export function mountNotifications(root, projectId, projectName) {
  const refresh = mountFeed(root, {
    subtitle: 'Ваши события по тикетам ' + projectName,
    ticketListHref: '#project/' + encodeURIComponent(projectId),
    emptyMessage: 'Здесь появятся уведомления по тикетам проекта.',
    load(filter) {
      try {
        const all = listNotifications(projectId);
        const unread = all.filter(item => !item.readAt);
        return { items: filter === 'unread' ? unread : all, unreadCount: unread.length };
      } catch {
        throw new Error('Не удалось загрузить уведомления. Проверьте доступ к хранилищу браузера.');
      }
    },
    markRead: id => markNotificationRead(projectId, id),
    markAllRead: () => markAllNotificationsRead(projectId),
  });
  const onStorage = () => refresh();
  window.addEventListener('storage', onStorage);
  return () => window.removeEventListener('storage', onStorage);
}

export function mountServerNotifications(root, request) {
  const pageSize = 20;
  mountFeed(root, {
    subtitle: 'Ваши события по всем проектам',
    ticketListHref: '#',
    emptyMessage: 'Здесь появятся уведомления по вашим тикетам.',
    async load(filter, page) {
      const query = new URLSearchParams({ page, pageSize });
      if (filter === 'unread') query.set('isRead', 'false');
      const items = await request('/notifications?' + query);
      return {
        hasMore: items.length === pageSize,
        items: items.map(item => ({
          ...item, eventId: item.targetEventId, commentId: item.targetCommentId,
        })),
      };
    },
    markRead: id => request('/notifications/' + encodeURIComponent(id) + '/read', { method: 'PUT' }),
    markAllRead: () => request('/notifications/read', { method: 'PUT' }),
  });
}

function mountFeed(root, source) {
  const view = cloneTemplate('notifications-template');
  const list = view.querySelector('.notification-list');
  const filters = view.querySelectorAll('[data-filter]');
  const count = view.querySelector('[data-unread-count]');
  const readAll = view.querySelector('[data-read-all]');
  const empty = view.querySelector('[data-feed-empty]');
  const more = view.querySelector('[data-feed-more]');
  const retry = view.querySelector('[data-feed-retry]');
  const status = view.querySelector('[role="status"]');
  const error = view.querySelector('[role="alert"]');
  const pending = new Set();
  let filter = history.state?.notificationFilter === 'unread' ? 'unread' : 'all';
  let notifications = new Map();
  let page = 1;
  let revision = 0;
  let canMarkAll = false;
  let markingAll = false;

  view.querySelector('.page-heading p').textContent = source.subtitle;
  empty.querySelector('a').href = source.ticketListHref;

  function renderItem(item) {
    const row = cloneTemplate('notification-template');
    const link = row.querySelector('a');
    const time = row.querySelector('time');
    link.href = ticketHref(item.ticketId ?? item.ticketNumber, item);
    const action = item.commentId ? 'К комментарию' : item.eventId ? 'К событию' : 'Открыть тикет';
    row.querySelector('.notification-action').textContent = action;
    link.classList.toggle('is-unread', !item.readAt);
    link.setAttribute('aria-label', [item.readAt ? 'Прочитано' : 'Не прочитано', item.title, item.body, action].join('. '));
    row.querySelector('strong').textContent = item.title;
    row.querySelector('[data-body]').textContent = item.body;
    time.dateTime = item.createdAt;
    time.textContent = dateTimeFormat.format(new Date(item.createdAt));

    async function openItem(event) {
      if (item.readAt || (event.type === 'auxclick' && event.button !== 1)) return;
      const opensSeparately = event.ctrlKey || event.metaKey || event.shiftKey || event.button === 1;
      if (!opensSeparately) event.preventDefault();
      if (pending.has(item.id)) return;

      pending.add(item.id);
      error.textContent = '';
      try {
        await source.markRead(item.id);
        if (!list.isConnected) return;
        if (opensSeparately) refresh();
        else location.hash = link.hash;
      } catch (cause) {
        if (list.isConnected && cause.status !== 401) {
          error.textContent = 'Не удалось сохранить отметку о прочтении. Попробуйте ещё раз.';
        }
      } finally {
        pending.delete(item.id);
      }
    }

    link.addEventListener('click', openItem);
    link.addEventListener('auxclick', openItem);
    return row;
  }

  async function refresh(wanted = 1) {
    const current = ++revision;
    for (const button of filters) button.setAttribute('aria-pressed', String(button.dataset.filter === filter));
    error.textContent = '';
    retry.hidden = true;
    more.hidden = true;
    readAll.disabled = true;
    if (wanted === 1) {
      canMarkAll = false;
      notifications = new Map();
      list.replaceChildren();
      empty.hidden = true;
      count.textContent = '';
    }
    status.textContent = 'Загрузка уведомлений…';
    try {
      const { items, hasMore, unreadCount } = await source.load(filter, wanted);
      if (current !== revision || !list.isConnected) return false;
      page = wanted;
      for (const item of items) notifications.set(item.id, item);
      const visible = [...notifications.values()];
      canMarkAll = (unreadCount ?? visible.filter(item => !item.readAt).length) > 0 || Boolean(hasMore);
      readAll.disabled = markingAll || !canMarkAll;
      count.textContent = unreadCount ?? '';
      list.replaceChildren(...visible.map(renderItem));
      more.hidden = !hasMore;
      empty.hidden = visible.length > 0;
      empty.querySelector('h3').textContent = filter === 'unread' ? 'Непрочитанных уведомлений нет' : 'Новых событий пока нет';
      empty.querySelector('p').textContent = filter === 'unread'
        ? 'Все события доступны во вкладке «Все уведомления».'
        : source.emptyMessage;
      status.textContent = '';
      return true;
    } catch (cause) {
      if (current !== revision || !list.isConnected || cause.status === 401) return false;
      status.textContent = '';
      error.textContent = cause.message;
      retry.hidden = false;
      retry.onclick = () => refresh(wanted);
      readAll.disabled = markingAll || !canMarkAll;
      return false;
    }
  }

  for (const button of filters) button.addEventListener('click', () => {
    filter = button.dataset.filter;
    history.replaceState({ ...history.state, notificationFilter: filter }, '');
    refresh();
  });
  more.addEventListener('click', () => refresh(page + 1));
  readAll.addEventListener('click', async () => {
    if (markingAll) return;
    markingAll = readAll.disabled = true;
    error.textContent = status.textContent = '';
    try {
      await source.markAllRead();
      if (list.isConnected && await refresh()) status.textContent = 'Все уведомления отмечены прочитанными.';
    } catch (cause) {
      if (list.isConnected && cause.status !== 401) {
        error.textContent = 'Не удалось сохранить все отметки. Попробуйте ещё раз.';
      }
    } finally {
      markingAll = false;
      readAll.disabled = !canMarkAll;
    }
  });

  document.title = 'Уведомления · Баг-трекер';
  root.replaceChildren(view);
  refresh();
  return refresh;
}
