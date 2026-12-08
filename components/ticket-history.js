import { reporter, teams } from '../data/demo-data.js';
import { getDeveloperName } from '../data/session.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, dateTimeFormat } from '../ui.js';
import { renderAttachment } from './attachment.js';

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
  if (event.type === 'FIX_ORDER_SET') {
    const rank = event.previousRank && event.previousRank !== event.rank
      ? `Ранг ${event.previousRank} → ${event.rank}` : `Ранг ${event.rank}`;
    return ['Сохранена очерёдность исправления', rank + '\n' + event.reason];
  }
  if (event.type === 'DEVELOPER_ASSIGNED') {
    const next = getDeveloperName(event.developerId);
    const previous = event.previousAssignees.map(getDeveloperName).join(', ');
    return previous ? ['Сменён исполнитель', `${previous} → ${next}`] : ['Назначен исполнитель', next];
  }
  if (event.type === 'HANDED_OFF') {
    return ['Передано на проверку', [`Версия ${event.version}`, event.summary, ...event.links].join('\n')];
  }
  if (event.type === 'PROBLEM_REPORTED') {
    return event.outcome === 'FAILED'
      ? ['Не удалось исправить', event.reason]
      : ['Заявлена задержка', event.reason + '\nПредложенный срок: ' + formatDeadline(event.proposedDate)];
  }
  if (event.type === 'REVIEW_RECORDED') {
    const title = event.outcome === 'CLOSED' ? 'Баг закрыт' : 'Возвращено на доработку';
    const details = [event.version && `Версия ${event.version}`, event.note];
    return [title, details.filter(Boolean).join('\n')];
  }
  return null;
}

export function renderTicketHistory(panel, ticket) {
  panel.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(ticket.createdAt));
  panel.querySelector('[data-history-entry]').textContent = `Создан баг-репорт · ${ticket.reporterName ?? reporter}`;

  const items = document.createDocumentFragment();
  for (const event of ticket.history ?? []) {
    const content = describeEvent(event);
    if (!content) continue;

    const [title, description] = content;
    const item = cloneTemplate('history-event-template').firstElementChild;
    item.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(event.createdAt));
    item.querySelector('[data-event-title]').textContent = `${title} · ${event.actorName}`;
    item.querySelector('[data-event-description]').textContent = description;
    if (event.attachment) item.append(renderAttachment(event.attachment));
    items.append(item);
  }
  panel.querySelector('[data-history-events]').replaceChildren(items);
}
