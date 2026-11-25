import { reporter, teams } from '../data/demo-data.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, dateTimeFormat } from '../ui.js';

function describeEvent(event) {
  if (event.type === 'TEAM_ASSIGNED') {
    return event.previousTeamId
      ? ['Сменена команда', `${teams[event.previousTeamId]} → ${teams[event.teamId]}`]
      : ['Назначена команда', teams[event.teamId]];
  }
  if (event.type === 'DEADLINE_SET') {
    const next = formatDeadline(event.deadline);
    return event.previousDeadline
      ? ['Изменён дедлайн', `${formatDeadline(event.previousDeadline)} → ${next}`]
      : ['Установлен дедлайн', next];
  }
  return null;
}

export function renderTicketHistory(panel, ticket) {
  panel.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(ticket.createdAt));
  panel.querySelector('[data-history-entry]').textContent = `Создан баг-репорт · ${reporter}`;

  const items = document.createDocumentFragment();
  for (const event of ticket.history ?? []) {
    const content = describeEvent(event);
    if (!content) continue;

    const [title, description] = content;
    const item = cloneTemplate('history-event-template');
    item.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(event.createdAt));
    item.querySelector('[data-event-title]').textContent = `${title} · ${event.actorName}`;
    item.querySelector('[data-event-description]').textContent = description;
    items.append(item);
  }
  panel.querySelector('[data-history-events]').replaceChildren(items);
}
