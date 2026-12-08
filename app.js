import { listProjects, projectOptions } from './data/project-store.js';
import { getCurrentUser, getDemoRole, getDemoRoleOptions } from './data/session.js';
import { getTicket } from './data/ticket-store.js';
import { mountNewTicket } from './screens/new-ticket.js';
import { mountProfile } from './screens/profile.js';
import { mountNewProject, mountProjects } from './screens/projects.js';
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
let createdProject;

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
  const projects = listProjects(currentUser);
  const options = projectOptions(projects);
  let path = location.hash.slice(1);
  if (path === 'projects/new' && !currentUser.canRegisterSoftware) {
    history.replaceState(null, '', '#projects');
    path = 'projects';
  }
  let selected = projectId;
  if (path.startsWith('project/')) selected = path.slice('project/'.length);
  if (!Object.hasOwn(options, selected)) {
    selected = projects[0].id;
    if (path.startsWith('project/')) history.replaceState(null, '', '#project/' + selected);
  }
  if (selected !== projectId) ticketList.reset();
  projectId = selected;
  projectSelect.replaceChildren();
  fillSelect(projectSelect, options, projectId);

  const profileActive = path === 'profile';
  const projectsActive = path === 'projects' || path === 'projects/new';
  const ticketsLink = document.querySelector('.sidebar-nav a[href="#"]');
  const projectsLink = document.querySelector('.sidebar-nav a[href="#projects"]');
  ticketsLink.classList.toggle('active', !profileActive && !projectsActive);
  ticketsLink.ariaCurrent = profileActive || projectsActive ? null : 'page';
  projectsLink.classList.toggle('active', projectsActive);
  projectsLink.ariaCurrent = projectsActive ? 'page' : null;
  document.querySelector('.account').ariaCurrent = profileActive ? 'page' : null;

  if (path === 'projects/new') {
    mountNewProject(app, currentUser, project => {
      createdProject = project;
      projectId = project.id;
      ticketList.reset();
      location.hash = 'projects';
    });
    return;
  }
  if (path === 'projects') {
    mountProjects(app, projects, currentUser, createdProject);
    createdProject = undefined;
    return;
  }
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
    if (!ticket || !Object.hasOwn(options, ticket.softwareId)) {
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

  ticketList.mount(app, projectId, canCreateTicket, currentUser.canRegisterSoftware);
}

function goToList() {
  if (location.hash !== '#project/' + projectId) location.hash = 'project/' + projectId;
  else renderRoute();
}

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
