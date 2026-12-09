import { priorities, statuses } from './data/demo-data.js';
import { projectOptions } from './data/project-store.js';

export const dateTimeFormat = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit',
  timeZone: 'Asia/Krasnoyarsk',
});

export function cloneTemplate(id) {
  return document.getElementById(id).content.cloneNode(true);
}

export function fillSelect(select, options, selected = '') {
  select.append(...Object.entries(options).map(([value, label]) => new Option(label, value)));
  select.value = selected;
}

export function projectSubtitle(projectId) {
  return `${projectOptions()[projectId]} · Веб-приложение`;
}

export function ticketHref(number, { eventId, commentId } = {}) {
  const path = `#ticket/${encodeURIComponent(number)}`;
  if (eventId) return path + '?event=' + encodeURIComponent(eventId);
  if (commentId) return path + '?comment=' + encodeURIComponent(commentId);
  return path;
}

function setBadge(badge, kind, value, labels) {
  badge.textContent = labels[value] ?? value;
  badge.className = Object.hasOwn(labels, value) ? `badge badge--${kind}-${value.toLowerCase()}` : 'badge';
}

export function fillTicketBadges(view, ticket) {
  setBadge(view.querySelector('[data-status]'), 'status', ticket.status, statuses);
  setBadge(view.querySelector('[data-priority]'), 'priority', ticket.priority, priorities);
}

export function setFieldError(field, message) {
  const error = field.form.querySelector(`#${field.getAttribute('aria-describedby')}`);
  error.textContent = message;
  error.hidden = !message;
  field.setAttribute('aria-invalid', String(Boolean(message)));
}
