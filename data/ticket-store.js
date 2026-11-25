import { isAllowedDeadline } from '../dates.js';
import { demoTickets, getProjectTeams } from './demo-data.js';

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
  if (ticket.status === 'CLOSED') throw new Error('План закрытого тикета недоступен для изменения.');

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

export function listComments(number) {
  return readArray(`${commentStorageKey}:${number}`);
}

export function addComment(number, comment) {
  localStorage.setItem(`${commentStorageKey}:${number}`, JSON.stringify([...listComments(number), comment]));
}
