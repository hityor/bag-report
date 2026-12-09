import { teams } from '../data/demo-data.js';
import { ticketHistory } from '../data/ticket-store.js';
import { getDeveloperName } from '../data/session.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, dateTimeFormat } from '../ui.js';
import { renderAttachment } from './attachment.js';

function describeEvent(event) {
  if (event.type === 'TICKET_CREATED') return ['Создан баг-репорт', ''];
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

function renderEvent(event, [title, description]) {
  const item = cloneTemplate('history-event-template').firstElementChild;
  if (event.id) item.id = 'event-' + event.id;
  item.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(event.createdAt));
  item.querySelector('[data-event-title]').textContent = event.actorName ? title + ' · ' + event.actorName : title;
  item.querySelector('[data-event-description]').textContent = description;
  if (event.attachment) item.append(renderAttachment(event.attachment));
  for (const file of event.attachments ?? []) item.append(renderAttachment(file));
  return item;
}

export function renderTicketHistory(panel, ticket) {
  const items = document.createDocumentFragment();
  for (const event of ticketHistory(ticket)) {
    const content = describeEvent(event);
    if (content) items.append(renderEvent(event, content));
  }
  panel.querySelector('[data-history-events]').replaceChildren(items);
}

function describeServerEvent({ type, changes }, names, teamNameFor) {
  switch (type) {
    case 'TEAM_ASSIGNED': return [changes.previousTeamId ? 'Сменена команда' : 'Назначена команда', teamNameFor(changes.teamId)];
    case 'DEADLINE_SET': return ['Установлен дедлайн', formatDeadline(changes.deadline)];
    case 'DEVELOPER_ASSIGNED': return ['Назначены исполнители', (changes.developerIds ?? []).map(id => names.get(id)).filter(Boolean).join(', ')];
    case 'HANDED_OFF': return ['Передано на проверку', 'Версия ' + changes.ReleaseVersion];
    case 'REVIEW_RECORDED': return [
      changes.passed ? 'Баг закрыт' : 'Возвращено на доработку', changes.details ?? '',
    ];
    default: return ['Обновлён тикет', ''];
  }
}

export function renderServerTicketHistory(panel, { events, reports }, people, teamNameFor) {
  const names = new Map(people.map(person => [person.id, person.firstName + ' ' + person.lastName]));
  const checks = new Map(reports.map(report => [report.verification?.id, report.verification]));
  const history = panel.querySelector('[data-history-events]');
  if (!events.length) {
    history.textContent = 'Изменений пока нет.';
    return;
  }
  history.replaceChildren(...events.map(event => renderEvent({
    id: event.id, createdAt: event.occurredAt, actorName: names.get(event.actorId),
    attachments: checks.get(event.changes.verificationId)?.attachments,
  }, describeServerEvent(event, names, teamNameFor))));
}
