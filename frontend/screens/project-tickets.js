import { priorities, statuses } from '../data/demo-data.js';
import { cloneTemplate, fillSelect } from '../ui.js';
import { renderTicketRow } from './ticket-list.js';

const pageSize = 5;

export function mountProjectTickets(root, project, teams, user, request, state = {}) {
  const view = cloneTemplate('ticket-list-template');
  const form = view.querySelector('.filters');
  const previous = view.querySelector('#previous-page');
  const next = view.querySelector('#next-page');
  const count = view.querySelector('#result-count');
  const rows = view.querySelector('tbody');
  const empty = view.querySelector('.empty');
  const noResults = view.querySelector('#no-results');
  const noTickets = view.querySelector('#no-tickets');
  const retry = view.querySelector('[data-list-retry]');
  const teamNames = Object.fromEntries(teams.map(team => [team.id, team.name]));
  let page = 1;
  let nextRows;
  let revision = 0;
  let debounce;

  view.querySelector('.page-heading p').textContent = project.name;
  const canCreateTicket = user.roles.includes('Tester');
  view.querySelector('.list-toolbar').hidden = !canCreateTicket;
  for (const action of view.querySelectorAll('[data-tester-action]')) action.hidden = !canCreateTicket;
  for (const pill of view.querySelectorAll('.summary-pill')) pill.hidden = true;
  fillSelect(form.elements.status, statuses);
  fillSelect(form.elements.priority, priorities);
  fillSelect(form.elements.teamId, teamNames);
  form.elements.teamId.closest('label').hidden = !teams.length;
  for (const [name, value] of Object.entries(state.filters ?? {})) {
    const field = form.elements.namedItem(name);
    field.value = value;
    if (field.selectedIndex === -1) field.value = '';
  }

  function load(wanted = 1, cachedRows, delay = 0) {
    state.filters = Object.fromEntries(new FormData(form));
    state.page = wanted;
    const current = ++revision;
    clearTimeout(debounce);
    previous.disabled = next.disabled = true;
    retry.hidden = empty.hidden = true;
    rows.replaceChildren();
    count.textContent = 'Загрузка тикетов…';

    async function fetchPage() {
      if (!form.isConnected) return;
      const query = new URLSearchParams({ softwareId: project.id, pageSize });
      const search = form.elements.query.value.trim();
      if (search) query.set('search', search);
      for (const key of ['status', 'priority', 'teamId']) {
        if (form.elements[key].value) query.set(key, form.elements[key].value);
      }
      const filtered = query.size > 2;
      function getPage(number) {
        query.set('page', number);
        return request('/tickets?' + query);
      }
      try {
        const tickets = cachedRows ?? await getPage(wanted);
        if (current !== revision || !form.isConnected) return;
        if (wanted > 1 && !tickets.length) {
          load(wanted - 1);
          return;
        }
        page = wanted;
        nextRows = undefined;
        rows.replaceChildren(...tickets.map(ticket => renderTicketRow({ ...ticket, priority: ticket.details.priority }, teamNames)));
        empty.hidden = tickets.length > 0;
        noResults.hidden = !filtered;
        noTickets.hidden = filtered;
        count.textContent = 'Страница ' + page + ' · Тикетов на странице: ' + tickets.length;
        previous.disabled = page === 1;
        if (tickets.length === pageSize) {
          // The API has no total. Cache the next page when possible, or fetch it on click.
          try {
            const following = await getPage(wanted + 1);
            if (current !== revision || !form.isConnected) return;
            nextRows = following;
            next.disabled = !following.length;
          } catch {
            if (current === revision && form.isConnected) next.disabled = false;
          }
        }
      } catch (cause) {
        if (current !== revision || !form.isConnected) return;
        count.textContent = cause.message;
        retry.hidden = false;
        retry.onclick = () => load(wanted);
      }
    }
    debounce = setTimeout(fetchPage, delay);
  }
  form.addEventListener('submit', event => event.preventDefault());
  form.addEventListener('input', event => load(1, undefined, event.target.name === 'query' ? 200 : 0));
  view.querySelector('#reset-filters').onclick = () => {
    form.reset();
    load();
    form.elements.query.focus();
  };
  previous.onclick = () => load(page - 1);
  next.onclick = () => load(page + 1, nextRows);
  document.title = 'Тикеты · Баг-трекер';
  root.replaceChildren(view);
  load(state.page ?? 1);
}
