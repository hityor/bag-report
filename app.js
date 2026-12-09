import { listProjects, projectOptions } from './data/project-store.js';
import { mountBackLink } from './components/back-link.js';
import { getCurrentUser, getDemoRole, getDemoRoleOptions } from './data/session.js';
import { getTicket } from './data/ticket-store.js';
import { mountNewTicket } from './screens/new-ticket.js';
import { mountNotifications } from './screens/notifications.js';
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
let pendingLink;
let unmountNotifications;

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
  const target = renderScreen();
  mountBackLink(app, projectId);
  if (target) {
    target.tabIndex = -1;
    target.focus({ preventScroll: true });
    target.scrollIntoView({ block: 'center' });
  }
  return target;
}

function renderScreen() {
  unmountNotifications?.();
  unmountNotifications = undefined;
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
  if (path === 'notifications' && history.state?.notificationProject) selected = history.state.notificationProject;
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
  let activeLink = '#';
  if (projectsActive) activeLink = '#projects';
  if (path === 'notifications') activeLink = '#notifications';
  for (const link of document.querySelectorAll('.sidebar-nav a')) {
    const active = !profileActive && link.getAttribute('href') === activeLink;
    link.classList.toggle('active', active);
    link.ariaCurrent = active ? 'page' : null;
  }
  document.querySelector('.account').ariaCurrent = profileActive ? 'page' : null;

  if (path === 'notifications') {
    history.replaceState({ ...history.state, notificationProject: projectId }, '');
    unmountNotifications = mountNotifications(app, projectId, options[projectId]);
    return;
  }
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
      mountNewTicket(app, projectId, onTicketCreated, currentUser);
      return;
    }
    history.replaceState(null, '', '#');
  }

  if (path.startsWith('ticket/')) {
    const [ticketPath, search] = path.split('?');
    const ticket = ticketFromPath(ticketPath);
    if (!ticket || !Object.hasOwn(options, ticket.softwareId)) {
      mountTicketNotFound(app, projectId);
      return;
    }

    projectId = ticket.softwareId;
    projectSelect.value = projectId;
    return mountTicketDetail(app, ticket, {
      user: currentUser,
      showRegistration: ticket.number === registeredTicketNumber,
      target: new URLSearchParams(search),
    });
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
    history.replaceState(history.state, '', url);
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
  if (location.hash === '#notifications') {
    history.replaceState({ ...history.state, notificationProject: projectId }, '');
    renderRoute();
  } else if (location.hash === '#profile') renderRoute();
  else goToList();
});

globalSearch.addEventListener('submit', event => {
  event.preventDefault();
  if (location.hash.length > 1) goToList();
});
searchInput.addEventListener('input', () => ticketList.setQuery(searchInput.value));

// Remember only links followed inside this app. A direct URL gets a local fallback.
document.addEventListener('click', event => {
  const link = event.target.closest('a[href^="#"]');
  if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
  if (location.hash === '#new' || location.hash === '#projects/new' || link.href === location.href) return;
  pendingLink = { source: location.href, destination: link.href };
});

window.addEventListener('hashchange', event => {
  if (pendingLink?.source === event.oldURL && pendingLink.destination === event.newURL) {
    const source = new URL(event.oldURL);
    history.replaceState({ ...history.state, backFrom: { hash: source.hash || '#', search: source.search } }, '');
  }
  pendingLink = undefined;
  if (renderRoute()) return;
  const heading = app.querySelector('h1');
  heading.tabIndex = -1;
  heading.focus();
  window.scrollTo(0, 0);
});

renderRoute();
