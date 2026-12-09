import { isAllowedDeadline } from '../dates.js';
import { demoTickets, getProjectTeams, getTeamDevelopers, reporter } from './demo-data.js';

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

export function ticketHistory(ticket) {
  const fixture = demoTickets.find(item => item.number === ticket.number);
  const creation = {
    id: ticket.number.toLowerCase() + '-created', type: 'TICKET_CREATED',
    actorName: ticket.reporterName ?? reporter, createdAt: ticket.createdAt,
    recipientIds: !fixture || fixture.notifyOnCreation ? ['manager'] : [],
  };
  return [creation, ...(fixture?.initialHistory ?? []), ...(ticket.history ?? [])];
}

function teamRecipients(ticket, allMembers = false) {
  if (!ticket.teamId) return [];
  const ids = allMembers ? Object.keys(getTeamDevelopers(ticket.teamId)) : ticket.assignees ?? [];
  return ['lead-' + ticket.teamId, ...ids.map(id => 'dev-' + id)];
}

function eventRecipients(ticket, event) {
  switch (event.type) {
    case 'TEAM_ASSIGNED': return ['lead-' + event.teamId];
    case 'DEVELOPER_ASSIGNED': return ['dev-' + event.developerId];
    case 'DEADLINE_SET':
    case 'FIX_ORDER_SET': return teamRecipients(ticket);
    case 'HANDED_OFF': return [ticket.reporterId ?? 'tester'];
    case 'PROBLEM_REPORTED': return ['manager'];
    case 'REVIEW_RECORDED': return teamRecipients(ticket, event.outcome === 'CLOSED');
    default: return [];
  }
}

export function createTicket(details) {
  const created = readArray(ticketStorageKey);
  const numbers = [...created, ...demoTickets].map(ticket => Number(ticket.number.slice('BUG-'.length)));
  const next = String(Math.max(...numbers) + 1).padStart(3, '0');
  const ticket = { ...details, number: `BUG-${next}`, status: 'NEW', createdAt: new Date().toISOString() };
  localStorage.setItem(ticketStorageKey, JSON.stringify([ticket, ...created]));
  return ticket;
}

function updateTicket(number, user, changeTicket) {
  const saved = readArray(ticketStorageKey);
  const index = saved.findIndex(ticket => ticket.number === number);
  const ticket = index === -1 ? demoTickets.find(item => item.number === number) : saved[index];
  if (!ticket) throw new Error('Тикет не найден.');
  if (ticket.status === 'CLOSED') throw new Error('Закрытый тикет недоступен для изменения.');

  const change = changeTicket(ticket);
  if (!change) return ticket;
  const updated = { ...ticket, ...change.fields };
  const event = {
    ...change.event, id: crypto.randomUUID(), actorName: user.name, createdAt: new Date().toISOString(),
    recipientIds: eventRecipients(updated, change.event).filter(id => id !== user.accountId),
  };
  updated.history = [...(ticket.history ?? []), event];
  if (index === -1) saved.push(updated);
  else saved[index] = updated;
  localStorage.setItem(ticketStorageKey, JSON.stringify(saved));
  return updated;
}

export function assignTeam(number, teamId, user) {
  return updateTicket(number, user, ticket => {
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

export function setDeadline(number, deadline, user) {
  return updateTicket(number, user, ticket => {
    if (!isAllowedDeadline(deadline)) throw new Error('Укажите сегодняшнюю или более позднюю дату.');
    if (ticket.deadline === deadline) return null;

    return {
      fields: { deadline },
      event: { type: 'DEADLINE_SET', deadline, previousDeadline: ticket.deadline },
    };
  });
}

export function getFixOrderErrors({ rank, reason }) {
  const errors = {};
  if (!Number.isSafeInteger(rank) || rank < 1) errors.rank = 'Введите целое число больше нуля.';
  if (!reason?.trim()) errors.reason = 'Укажите основание для такого порядка.';
  return errors;
}

export function setFixOrder(number, { rank, reason }, user) {
  return updateTicket(number, user, ticket => {
    if (user.role !== 'manager') throw new Error('Порядок исправления задаёт руководитель ПО.');
    const errors = Object.values(getFixOrderErrors({ rank, reason }));
    if (errors.length) throw new Error(errors[0]);
    const fixOrder = { rank, reason: reason.trim() };
    const previous = ticket.fixOrder;
    if (previous?.rank === rank && previous.reason === fixOrder.reason) return null;
    return {
      fields: { fixOrder },
      event: { type: 'FIX_ORDER_SET', ...fixOrder, previousRank: previous?.rank },
    };
  });
}

export const teamWorkStatuses = ['TEAM_ASSIGNED', 'IN_PROGRESS', 'REWORK', 'DELAYED', 'FAILED'];

export function getWorkflowActions(ticket, user) {
  const ownTeam = user.role === 'lead' && ticket.teamId && ticket.teamId === user.teamId;
  const canManageWork = Boolean(ownTeam && teamWorkStatuses.includes(ticket.status));
  return {
    canAssign: canManageWork,
    canReportProblem: canManageWork,
    canHandoff: canManageWork && ticket.status !== 'TEAM_ASSIGNED' && Boolean(ticket.assignees?.length),
    canReview: user.role === 'tester' && ticket.status === 'READY_FOR_REVIEW',
  };
}

export function getProblemErrors({ outcome, reason, proposedDate }, deadline, timeZone) {
  const errors = {};
  if (!reason?.trim()) errors.reason = 'Опишите причину.';
  if (outcome === 'DELAYED') {
    if (!isAllowedDeadline(proposedDate, timeZone)) errors.proposedDate = 'Укажите сегодняшнюю или более позднюю дату.';
    else if (deadline && proposedDate <= deadline) errors.proposedDate = 'Предложите дату позже действующего дедлайна.';
  }
  return errors;
}

export function reportProblem(number, details, user) {
  return updateTicket(number, user, ticket => {
    const { outcome, reason, proposedDate } = details;
    if (!getWorkflowActions(ticket, user).canReportProblem || !['DELAYED', 'FAILED'].includes(outcome)) {
      throw new Error('Для этого тикета недоступно изменение результата работы.');
    }
    const errors = Object.values(getProblemErrors(details, ticket.deadline));
    if (errors.length) throw new Error(errors[0]);

    const event = { type: 'PROBLEM_REPORTED', outcome, reason: reason.trim() };
    if (outcome === 'DELAYED') event.proposedDate = proposedDate;
    return { fields: { status: outcome, currentReview: null }, event };
  });
}

export function assignDeveloper(number, developerId, user) {
  return updateTicket(number, user, ticket => {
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

export function parseLinks(value) {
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
  return updateTicket(number, user, ticket => {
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
  return updateTicket(number, user, ticket => {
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

export function commentRecipients(ticket, user) {
  return [ticket.reporterId ?? 'tester', 'manager', ...teamRecipients(ticket)].filter(id => id !== user.accountId);
}

export function listComments(ticket) {
  const saved = readArray(`${commentStorageKey}:${ticket.number}`);
  return [...(ticket.comments ?? []), ...saved].map((comment, index) => ({
    ...comment, id: comment.id ?? 'legacy-' + index,
    authorId: comment.authorId ?? (!comment.authorRole || comment.authorRole === 'тестировщик' ? 'tester' : null),
  }));
}

export function addComment(number, { text, attachment, recipientId, replyToId }, user) {
  const ticket = getTicket(number);
  if (!ticket) throw new Error('Тикет не найден.');
  if (replyToId) {
    const parent = listComments(ticket).find(comment => comment.id === replyToId);
    if (!parent?.authorId || parent.authorId === user.accountId) throw new Error('Ответ недоступен.');
    recipientId = parent.authorId;
  } else if (recipientId && !commentRecipients(ticket, user).includes(recipientId)) {
    throw new Error('Получатель изменился. Снова выберите участника тикета.');
  }
  const comment = {
    id: crypto.randomUUID(), text, attachment, recipientId, replyToId,
    authorId: user.accountId, authorName: user.name, authorRole: user.roleLabel.toLocaleLowerCase('ru'),
    createdAt: new Date().toISOString(),
  };
  const key = `${commentStorageKey}:${number}`;
  localStorage.setItem(key, JSON.stringify([...readArray(key), comment]));
}
