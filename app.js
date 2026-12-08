import { software } from './data/demo-data.js';
import { getCurrentUser, getDemoRole, getDemoRoleOptions } from './data/session.js';
import { getTicket } from './data/ticket-store.js';
import { mountNewTicket } from './screens/new-ticket.js';
import { mountProfile } from './screens/profile.js';
import { mountTicketDetail, mountTicketNotFound } from './screens/ticket-detail.js';
import { createTicketList } from './screens/ticket-list.js';
import { fillSelect, ticketHref } from './ui.js';

const app = document.querySelector('#app');
const projectSelect = document.querySelector('#current-project');
const globalSearch = document.querySelector('#global-search');
const searchInput = globalSearch.querySelector('input');
const ticketList = createTicketList(query => { searchInput.value = query; });
const demoRoleSelect = document.querySelector('#demo-role');

let projectId = 'campus';
let registeredTicketNumber;

function ticketFromPath(path) {
  let number;
  try {
    number = decodeURIComponent(path.slice('ticket/'.length));
  } catch {
    return undefined;
  }
  return getTicket(number);
}

function onTicketCreated(ticket) {
  ticketList.reset();
  registeredTicketNumber = ticket.number;
  location.hash = ticketHref(ticket.number);
}

function updateAccount(currentUser) {
  document.querySelector('[data-account-name]').textContent = currentUser.name;
  document.querySelector('[data-account-role]').textContent = currentUser.roleLabel;
  if (getDemoRole()) {
    demoRoleSelect.replaceChildren();
    fillSelect(demoRoleSelect, getDemoRoleOptions(), currentUser.accountId);
  }
}

function renderRoute() {
  ticketList.unmount();
  const currentUser = getCurrentUser();
  const canCreateTicket = currentUser.role === 'tester';
  updateAccount(currentUser);
  const path = location.hash.slice(1);
  const profileActive = path === 'profile';
  const ticketsLink = document.querySelector('.sidebar-nav a[href="#"]');
  ticketsLink.classList.toggle('active', !profileActive);
  ticketsLink.ariaCurrent = profileActive ? null : 'page';
  document.querySelector('.account').ariaCurrent = profileActive ? 'page' : null;

  if (profileActive) {
    mountProfile(app, projectId, currentUser, updateAccount);
    return;
  }

  if (path === 'new') {
    if (canCreateTicket) {
      mountNewTicket(app, projectId, onTicketCreated, currentUser.name);
      return;
    }
    history.replaceState(null, '', '#');
  }

  if (path.startsWith('ticket/')) {
    const ticket = ticketFromPath(path);
    if (!ticket) {
      mountTicketNotFound(app, projectId);
      return;
    }

    projectId = ticket.softwareId;
    projectSelect.value = projectId;
    mountTicketDetail(app, ticket, {
      user: currentUser,
      showRegistration: ticket.number === registeredTicketNumber,
    });
    return;
  }

  ticketList.mount(app, projectId, canCreateTicket);
}

function goToList() {
  if (location.hash.length > 1) location.hash = '';
  else renderRoute();
}

fillSelect(projectSelect, software, projectId);
const demoRole = getDemoRole();
if (demoRole) {
  demoRoleSelect.closest('label').hidden = false;
  demoRoleSelect.addEventListener('change', () => {
    const url = new URL(location.href);
    if (demoRoleSelect.value === 'tester') url.searchParams.delete('role');
    else url.searchParams.set('role', demoRoleSelect.value);
    history.replaceState(null, '', url);
    registeredTicketNumber = undefined;
    renderRoute();
  });
  window.addEventListener('popstate', () => {
    if (demoRoleSelect.value !== getDemoRole()) renderRoute();
  });
}
projectSelect.addEventListener('change', () => {
  projectId = projectSelect.value;
  ticketList.reset();
  if (location.hash === '#profile') renderRoute();
  else goToList();
});

document.querySelector('#projects-button').addEventListener('click', () => {
  if (typeof projectSelect.showPicker === 'function') projectSelect.showPicker();
  else projectSelect.focus();
});

globalSearch.addEventListener('submit', event => {
  event.preventDefault();
  if (location.hash.length > 1) goToList();
});
searchInput.addEventListener('input', () => ticketList.setQuery(searchInput.value));

window.addEventListener('hashchange', () => {
  renderRoute();
  const heading = app.querySelector('h1');
  heading.tabIndex = -1;
  heading.focus();
  window.scrollTo(0, 0);
});

renderRoute();
