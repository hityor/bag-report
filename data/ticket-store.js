import { isAllowedDeadline } from '../dates.js';
import { demoTickets, getProjectTeams, getTeamDevelopers } from './demo-data.js';

const ticketStorageKey = 'opp-bug-tracker:tickets:v1';
const commentStorageKey = 'opp-bug-tracker:comments:v1';

function readArray(key) {
  try {
    const value = JSON.parse(localStorage.getItem(key));
    return Array.isArray(value) ? value : [];
  } catch {
    return [];
  }
}

export function listTickets() {
  const saved = new Map(readArray(ticketStorageKey).map(ticket => [ticket.number, ticket]));
  const fixtures = demoTickets.map(ticket => {
    const updated = saved.get(ticket.number);
    saved.delete(ticket.number);
    return updated ?? ticket;
  });
  return [...saved.values(), ...fixtures];
}

export function getTicket(number) {
  return listTickets().find(ticket => ticket.number === number);
}

export function createTicket(details) {
  const created = readArray(ticketStorageKey);
  const numbers = [...created, ...demoTickets].map(ticket => Number(ticket.number.slice('BUG-'.length)));
  const next = String(Math.max(...numbers) + 1).padStart(3, '0');
  const ticket = { ...details, number: `BUG-${next}`, status: 'NEW', createdAt: new Date().toISOString() };
  localStorage.setItem(ticketStorageKey, JSON.stringify([ticket, ...created]));
  return ticket;
}

function updateTicket(number, actorName, changeTicket) {
  const saved = readArray(ticketStorageKey);
  const index = saved.findIndex(ticket => ticket.number === number);
  const ticket = index === -1 ? demoTickets.find(item => item.number === number) : saved[index];
  if (!ticket) throw new Error('Тикет не найден.');
  if (ticket.status === 'CLOSED') throw new Error('Закрытый тикет недоступен для изменения.');

  const change = changeTicket(ticket);
  if (!change) return ticket;
  const event = { ...change.event, actorName, createdAt: new Date().toISOString() };
  const updated = { ...ticket, ...change.fields, history: [...(ticket.history ?? []), event] };
  if (index === -1) saved.push(updated);
  else saved[index] = updated;
  localStorage.setItem(ticketStorageKey, JSON.stringify(saved));
  return updated;
}

export function assignTeam(number, teamId, actorName) {
  return updateTicket(number, actorName, ticket => {
    if (!Object.hasOwn(getProjectTeams(ticket.softwareId), teamId)) {
      throw new Error('Выберите команду, которая участвует в этом проекте.');
    }
    if (ticket.teamId === teamId) return null;

    return {
      fields: { teamId, status: 'TEAM_ASSIGNED', assignees: [], currentReview: null },
      event: { type: 'TEAM_ASSIGNED', teamId, previousTeamId: ticket.teamId },
    };
  });
}

export function setDeadline(number, deadline, actorName) {
  return updateTicket(number, actorName, ticket => {
    if (!isAllowedDeadline(deadline)) throw new Error('Укажите сегодняшнюю или более позднюю дату.');
    if (ticket.deadline === deadline) return null;

    return {
      fields: { deadline },
      event: { type: 'DEADLINE_SET', deadline, previousDeadline: ticket.deadline },
    };
  });
}

const teamWorkStatuses = ['TEAM_ASSIGNED', 'IN_PROGRESS', 'REWORK', 'DELAYED', 'FAILED'];

export function getWorkflowActions(ticket, user) {
  const ownTeam = user.role === 'lead' && ticket.teamId && ticket.teamId === user.teamId;
  const canAssign = Boolean(ownTeam && teamWorkStatuses.includes(ticket.status));
  return {
    canAssign,
    canHandoff: canAssign && ticket.status !== 'TEAM_ASSIGNED' && Boolean(ticket.assignees?.length),
    canReview: user.role === 'tester' && ticket.status === 'READY_FOR_REVIEW',
  };
}

export function assignDeveloper(number, developerId, user) {
  return updateTicket(number, user.name, ticket => {
    if (!getWorkflowActions(ticket, user).canAssign || !Object.hasOwn(getTeamDevelopers(ticket.teamId), developerId)) {
      throw new Error('Назначить можно только разработчика ответственной команды.');
    }
    const previousAssignees = ticket.assignees ?? [];
    if (previousAssignees.length === 1 && previousAssignees[0] === developerId) return null;

    return {
      fields: {
        assignees: [developerId],
        status: ticket.status === 'TEAM_ASSIGNED' ? 'IN_PROGRESS' : ticket.status,
      },
      event: { type: 'DEVELOPER_ASSIGNED', developerId, previousAssignees },
    };
  });
}

function parseLinks(value) {
  return value.trim().split(/\s+/);
}

export function getHandoffErrors({ version, links, summary }) {
  const errors = {};
  if (!version.trim()) errors.version = 'Укажите версию ПО.';
  if (!links.trim()) errors.links = 'Добавьте хотя бы одну ссылку на коммит или MR.';
  else if (!parseLinks(links).every(link => /^https?:\/\//i.test(link) && URL.canParse(link))) {
    errors.links = 'Укажите полные ссылки, начинающиеся с https:// или http://.';
  }
  if (!summary.trim()) errors.summary = 'Опишите, что исправлено.';
  return errors;
}

export function handoffForReview(number, details, user) {
  return updateTicket(number, user.name, ticket => {
    if (!getWorkflowActions(ticket, user).canHandoff) throw new Error('Тикет недоступен для передачи на проверку.');
    if (Object.keys(getHandoffErrors(details)).length) throw new Error('Заполните сведения об исправлении.');

    const currentReview = {
      version: details.version.trim(),
      links: parseLinks(details.links),
      summary: details.summary.trim(),
      submittedAt: new Date().toISOString(),
    };
    return {
      fields: { status: 'READY_FOR_REVIEW', currentReview },
      event: { type: 'HANDED_OFF', ...currentReview },
    };
  });
}

export function recordReview(number, { outcome, note, attachment, expectedSubmission }, user) {
  return updateTicket(number, user.name, ticket => {
    if (!getWorkflowActions(ticket, user).canReview || !['CLOSED', 'REWORK'].includes(outcome)) {
      throw new Error('Для тикета недоступна запись результата проверки.');
    }
    if (ticket.currentReview?.submittedAt !== expectedSubmission) {
      throw new Error('На проверку передано новое исправление. Обновите карточку тикета.');
    }
    if (outcome === 'REWORK' && !note.trim()) throw new Error('Опишите оставшуюся ошибку.');

    return {
      fields: { status: outcome },
      event: { type: 'REVIEW_RECORDED', outcome, version: ticket.currentReview?.version, note: note.trim(), attachment },
    };
  });
}

export function listComments(number) {
  return readArray(`${commentStorageKey}:${number}`);
}

export function addComment(number, comment) {
  localStorage.setItem(`${commentStorageKey}:${number}`, JSON.stringify([...listComments(number), comment]));
}
