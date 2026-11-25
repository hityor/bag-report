import { demoTickets } from './demo-data.js';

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
  return [...readArray(ticketStorageKey), ...demoTickets];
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

export function listComments(number) {
  return readArray(`${commentStorageKey}:${number}`);
}

export function addComment(number, comment) {
  localStorage.setItem(`${commentStorageKey}:${number}`, JSON.stringify([...listComments(number), comment]));
}
