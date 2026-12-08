import { priorities, statuses, teams } from '../data/demo-data.js';
import { listTickets } from '../data/ticket-store.js';
import { cloneTemplate, fillSelect, fillTicketBadges, projectSubtitle, ticketHref } from '../ui.js';

const pageSize = 5;
const priorityOrder = Object.keys(priorities);
const emptyFilters = { query: '', status: '', priority: '', teamId: '' };
const plural = new Intl.PluralRules('ru-RU');
const ticketNouns = { one: 'тикет', few: 'тикета', many: 'тикетов' };
const deadlineFormat = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'Asia/Krasnoyarsk',
});

function renderRow(ticket) {
  const row = cloneTemplate('ticket-row-template').firstElementChild;
  const link = row.querySelector('a');
  link.href = ticketHref(ticket.number);
  link.textContent = ticket.number + '\u00a0 ' + ticket.title;
  if (ticket.fixOrder) {
    const rankLabel = row.querySelector('[data-fix-rank]');
    rankLabel.textContent = `Ранг ${ticket.fixOrder.rank}`;
    rankLabel.hidden = false;
  }

  fillTicketBadges(row, ticket);
  row.querySelector('[data-team]').textContent = teams[ticket.teamId] ?? 'Не назначена';
  row.querySelector('[data-deadline]').textContent = ticket.deadline
    ? deadlineFormat.format(new Date(ticket.deadline)).replaceAll('.', '').replace(/ г$/, '')
    : '—';
  return row;
}

function compareFixOrder(a, b) {
  if (!a.fixOrder && !b.fixOrder) return 0;
  if (!a.fixOrder) return 1;
  if (!b.fixOrder) return -1;
  return a.fixOrder.rank - b.fixOrder.rank
    || priorityOrder.indexOf(a.priority) - priorityOrder.indexOf(b.priority)
    || Date.parse(a.createdAt) - Date.parse(b.createdAt)
    || a.number.localeCompare(b.number, 'ru', { numeric: true });
}

function filterTickets(tickets, filters) {
  const query = filters.query.trim().toLocaleLowerCase('ru');
  return tickets.filter(ticket => {
    const title = (ticket.number + ' ' + ticket.title).toLocaleLowerCase('ru');
    return title.includes(query)
      && (!filters.status || ticket.status === filters.status)
      && (!filters.priority || ticket.priority === filters.priority)
      && (!filters.teamId || (ticket.teamId ?? 'unassigned') === filters.teamId);
  });
}

export function createTicketList(onQueryChange) {
  let filters = { ...emptyFilters };
  let page = 0;
  let refreshQuery;

  function reset() {
    filters = { ...emptyFilters };
    page = 0;
    onQueryChange('');
  }

  function setQuery(query) {
    filters.query = query;
    page = 0;
    refreshQuery?.();
  }

  function mount(root, projectId, canCreateTicket, canRegisterSoftware) {
    const view = cloneTemplate('ticket-list-template');
    const form = view.querySelector('.filters');
    const queryInput = form.elements.namedItem('query');
    const rows = view.querySelector('tbody');
    const empty = view.querySelector('.empty');
    const noTickets = view.querySelector('#no-tickets');
    const noResults = view.querySelector('#no-results');
    const resultCount = view.querySelector('#result-count');
    const previousPage = view.querySelector('#previous-page');
    const nextPage = view.querySelector('#next-page');
    const totalTickets = view.querySelector('[data-total-tickets]');
    const unassignedTickets = view.querySelector('[data-unassigned-tickets]');
    const readyTickets = view.querySelector('[data-ready-tickets]');
    for (const action of view.querySelectorAll('[data-tester-action]')) action.hidden = !canCreateTicket;
    view.querySelector('[data-register-project]').hidden = !canRegisterSoftware;

    function updateResults() {
      const projectTickets = listTickets().filter(ticket => ticket.softwareId === projectId);
      const tickets = filterTickets(projectTickets, filters).sort(compareFixOrder);
      page = Math.min(page, Math.max(0, Math.ceil(tickets.length / pageSize) - 1));
      const visible = tickets.slice(page * pageSize, (page + 1) * pageSize);
      const total = projectTickets.length;
      const unassigned = projectTickets.filter(ticket => !ticket.teamId).length;
      const ready = projectTickets.filter(ticket => ticket.status === 'READY_FOR_REVIEW').length;

      totalTickets.textContent = total + ' ' + ticketNouns[plural.select(total)];
      unassignedTickets.textContent = unassigned + ' без команды';
      readyTickets.textContent = ready + (plural.select(ready) === 'one' ? ' готов' : ' готовы') + ' к проверке';
      rows.replaceChildren(...visible.map(renderRow));
      empty.hidden = tickets.length > 0;
      noTickets.hidden = total > 0;
      noResults.hidden = total === 0;
      resultCount.textContent = 'Показано ' + visible.length + ' из ' + tickets.length + ' тикетов';
      previousPage.disabled = page === 0;
      nextPage.disabled = (page + 1) * pageSize >= tickets.length;
    }

    view.querySelector('.page-heading p').textContent = projectSubtitle(projectId);
    queryInput.value = filters.query;
    fillSelect(form.elements.namedItem('status'), statuses, filters.status);
    fillSelect(form.elements.namedItem('priority'), priorities, filters.priority);
    fillSelect(form.elements.namedItem('teamId'), { ...teams, unassigned: 'Не назначена' }, filters.teamId);

    form.addEventListener('submit', event => event.preventDefault());
    form.addEventListener('input', event => {
      const { name, value } = event.target;
      filters[name] = value;
      if (name === 'query') onQueryChange(value);
      page = 0;
      updateResults();
    });
    view.querySelector('#reset-filters').addEventListener('click', () => {
      reset();
      form.reset();
      updateResults();
      queryInput.focus();
    });
    previousPage.addEventListener('click', () => {
      page -= 1;
      updateResults();
    });
    nextPage.addEventListener('click', () => {
      page += 1;
      updateResults();
    });

    refreshQuery = () => {
      queryInput.value = filters.query;
      updateResults();
    };
    updateResults();
    document.title = 'Тикеты · Баг-трекер';
    root.replaceChildren(view);
  }

  function unmount() {
    refreshQuery = undefined;
  }

  return { mount, unmount, reset, setQuery };
}
