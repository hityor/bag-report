import { listNotifications, markAllNotificationsRead, markNotificationRead } from '../data/notification-store.js';
import { cloneTemplate, dateTimeFormat, ticketHref } from '../ui.js';

export function mountNotifications(root, projectId, projectName) {
  const view = cloneTemplate('notifications-template');
  const list = view.querySelector('.notification-list');
  const filters = view.querySelectorAll('[data-filter]');
  const count = view.querySelector('[data-unread-count]');
  const readAll = view.querySelector('[data-read-all]');
  const empty = view.querySelector('[data-feed-empty]');
  const status = view.querySelector('[role="status"]');
  const error = view.querySelector('[role="alert"]');
  let filter = history.state?.notificationFilter === 'unread' ? 'unread' : 'all';

  view.querySelector('.page-heading p').textContent = 'Ваши события по тикетам ' + projectName;
  empty.querySelector('a').href = '#project/' + encodeURIComponent(projectId);

  function renderItem(item) {
    const row = cloneTemplate('notification-template');
    const link = row.querySelector('a');
    const time = row.querySelector('time');
    link.href = ticketHref(item.ticketNumber, item);
    const action = item.commentId ? 'К комментарию' : 'К событию';
    row.querySelector('.notification-action').textContent = action;
    link.classList.toggle('is-unread', !item.readAt);
    link.setAttribute('aria-label', [item.readAt ? 'Прочитано' : 'Не прочитано', item.title, item.body, action].join('. '));
    row.querySelector('strong').textContent = item.title;
    row.querySelector('[data-body]').textContent = item.body;
    time.dateTime = item.createdAt;
    time.textContent = dateTimeFormat.format(new Date(item.createdAt));

    function openItem(event) {
      if (event.type === 'auxclick' && event.button !== 1) return;
      try {
        markNotificationRead(projectId, item.id);
        // A link opened in another tab leaves this feed visible.
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.button === 1) {
          setTimeout(() => { if (list.isConnected) render(); }, 0);
        }
      } catch {
        event.preventDefault();
        error.textContent = 'Не удалось сохранить отметку о прочтении. Попробуйте ещё раз.';
      }
    }
    link.addEventListener('click', openItem);
    link.addEventListener('auxclick', openItem);
    return row;
  }

  function render() {
    for (const button of filters) button.setAttribute('aria-pressed', String(button.dataset.filter === filter));
    let notifications;
    try {
      notifications = listNotifications(projectId);
    } catch {
      error.textContent = 'Не удалось загрузить уведомления. Проверьте доступ к хранилищу браузера.';
      list.replaceChildren();
      count.textContent = '';
      empty.hidden = true;
      readAll.disabled = true;
      return;
    }
    error.textContent = '';
    const unread = notifications.filter(item => !item.readAt);
    const visible = filter === 'unread' ? unread : notifications;
    readAll.disabled = !unread.length;
    count.textContent = String(unread.length);
    list.replaceChildren(...visible.map(renderItem));
    empty.hidden = visible.length > 0;
    empty.querySelector('h3').textContent = notifications.length ? 'Непрочитанных уведомлений нет' : 'Новых событий пока нет';
    empty.querySelector('p').textContent = notifications.length
      ? 'Все события доступны во вкладке «Все уведомления».'
      : 'Здесь появятся уведомления по тикетам проекта.';
  }

  for (const button of filters) button.addEventListener('click', () => {
    filter = button.dataset.filter;
    history.replaceState({ ...history.state, notificationFilter: filter }, '');
    status.textContent = '';
    render();
  });
  readAll.addEventListener('click', () => {
    try {
      markAllNotificationsRead(projectId);
    } catch {
      render();
      error.textContent = 'Не удалось сохранить все отметки. Попробуйте ещё раз.';
      return;
    }
    render();
    status.textContent = 'Все уведомления отмечены прочитанными.';
  });
  render();
  document.title = 'Уведомления · Баг-трекер';
  root.replaceChildren(view);
  window.addEventListener('storage', render);
  return () => window.removeEventListener('storage', render);
}
