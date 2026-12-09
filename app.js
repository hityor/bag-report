import { listProjects, projectOptions } from './data/project-store.js';
import { mountBackLink } from './components/back-link.js';
import { getProjectTeams } from './data/demo-data.js';
import { getCurrentUser, getDemoRole, getDemoRoleOptions, getUser, saveCurrentProfile } from './data/session.js';
import { createTicket, getTicket } from './data/ticket-store.js';
import { mountNewTicket } from './screens/new-ticket.js';
import { mountNotifications } from './screens/notifications.js';
import { mountProfile } from './screens/profile.js';
import { mountNewProject, mountProjects } from './screens/projects.js';
import { mountTicketDetail, mountTicketNotFound } from './screens/ticket-detail.js';
import { createTicketList } from './screens/ticket-list.js';
import { fillSelect, ticketHref } from './ui.js';

const app = document.querySelector('#app');
const projectSelect = document.querySelector('#current-project');
const ticketList = createTicketList();
const demoRoleSelect = document.querySelector('#demo-role');

let projectId = 'campus';
let registeredTicketNumber;
let createdProject;
let pendingLink;
let unmountNotifications;
let updateTicketFormProject;

function rememberProject(id) {
  if (projectId !== id) ticketList.reset();
  projectId = id;
  projectSelect.value = id;
  if (history.state?.projectId !== id) history.replaceState({ ...history.state, projectId: id }, '');
}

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
  updateTicketFormProject = undefined;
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
  const [ticketPath, search] = path.split('?');
  const isTicket = path.startsWith('ticket/');
  const ticket = isTicket ? ticketFromPath(ticketPath) : undefined;
  let selected = history.state?.projectId ?? history.state?.notificationProject ?? projectId;
  if (path.startsWith('project/')) selected = path.slice('project/'.length);
  if (ticket && Object.hasOwn(options, ticket.softwareId)) selected = ticket.softwareId;
  if (!Object.hasOwn(options, selected)) {
    selected = projects[0].id;
    if (path.startsWith('project/')) history.replaceState(null, '', '#project/' + selected);
  }
  projectSelect.replaceChildren();
  fillSelect(projectSelect, options, selected);
  rememberProject(selected);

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
    const team = getProjectTeams(projectId)[currentUser.teamId];
    mountProfile(app, currentUser, {
      projectName: options[projectId], team,
      leadName: team && getUser('lead-' + currentUser.teamId).name,
      save: saveCurrentProfile, onSaved: updateAccount,
    });
    return;
  }

  if (path === 'new') {
    if (canCreateTicket) {
      updateTicketFormProject = mountNewTicket(app, projectId, {
        projects: options,
        save: draft => createTicket({ ...draft, reporterName: currentUser.name, reporterId: currentUser.accountId }),
        onCreated: onTicketCreated,
        onProjectChange(id) {
          rememberProject(id);
          app.querySelector('.back-link').remove();
          mountBackLink(app, id);
        },
      });
      return;
    }
    history.replaceState(history.state, '', '#');
  }

  if (isTicket) {
    if (!ticket || !Object.hasOwn(options, ticket.softwareId)) {
      mountTicketNotFound(app, projectId);
      return;
    }

    return mountTicketDetail(app, ticket, {
      user: currentUser,
      showRegistration: ticket.number === registeredTicketNumber,
      target: new URLSearchParams(search),
    });
  }

  ticketList.mount(app, projectId, canCreateTicket, currentUser.canRegisterSoftware);
}

function goToList(id = projectId) {
  if (location.hash !== '#project/' + id) location.hash = 'project/' + id;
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
  if (updateTicketFormProject) {
    updateTicketFormProject(projectSelect.value);
  } else if (location.hash === '#notifications' || location.hash === '#profile') {
    rememberProject(projectSelect.value);
    renderRoute();
  } else goToList(projectSelect.value);
});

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
