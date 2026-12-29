import { mountBackLink } from '../components/back-link.js';
import { createAttachmentSubmit } from '../data/attachment-api.js';
import { cloneTemplate, fillSelect, ticketHref } from '../ui.js';
import { mountNewTicket } from './new-ticket.js';
import { mountServerNotifications } from './notifications.js';
import { mountProfile } from './profile.js';
import { mountNewProject, mountProjects } from './projects.js';
import { mountProjectTickets } from './project-tickets.js';
import { mountServerTicket } from './server-ticket.js';

function memberName(member) {
  return member.firstName + ' ' + member.lastName;
}

export function startWorkspace(root, user, request, updateAccount) {
  const select = document.querySelector('#current-project');
  const account = document.querySelector('.account');
  const nav = document.querySelector('.sidebar-nav');
  const ticketLists = new Map();
  let projectId;
  let changeFormProject;
  let createdProject;
  let createdTicketId;
  let revision = 0;

  function selectProject(id) {
    projectId = id;
    select.value = id ?? '';
    history.replaceState({ ...history.state, projectId: id }, '');
  }

  function updateNav(path) {
    account.ariaCurrent = path === 'profile' ? 'page' : null;
    const section = path === 'notifications' ? '#notifications' : path.startsWith('projects') ? '#projects' : '#';
    for (const link of nav.querySelectorAll('a')) {
      const active = path !== 'profile' && link.getAttribute('href') === section;
      link.classList.toggle('active', active);
      link.ariaCurrent = active ? 'page' : null;
    }
  }

  function loadTeams(project) {
    return project?.teamIds.length ? request('/software/' + encodeURIComponent(project.id) + '/teams') : [];
  }

  async function render() {
    const current = ++revision;
    const [path, query] = location.hash.slice(1).split('?');
    changeFormProject = null;
    select.disabled = true;
    root.textContent = 'Загрузка…';
    updateNav(path);
    try {
      if (path === 'profile') {
        document.querySelector('.topbar').hidden = true;
        mountProfile(root, user, {
          team: user.teamIds.length ? 'Назначено команд: ' + user.teamIds.length : undefined,
          async save(values) {
            await request('/profile', { method: 'PUT', body: values });
            Object.assign(user, values);
            updateAccount(user);
            return user;
          },
        });
        return;
      }
      if (path === 'notifications') {
        document.querySelector('.topbar').hidden = true;
        mountServerNotifications(root, request);
        return;
      }
      const projects = await request('/software');
      if (current !== revision) return;
      const names = Object.fromEntries(projects.map(project => [project.id, project.name]));
      const selected = path.startsWith('project/') ? path.slice(8) : history.state?.projectId ?? projectId;
      const project = projects.find(item => item.id === selected) ?? projects[0];
      select.replaceChildren();
      selectProject(project?.id);
      fillSelect(select, names, projectId);
      select.disabled = !project;
      document.querySelector('.topbar').hidden = !project;
      // ProfileView lacks the registration flag. The API decides for a manager without an existing project.
      user.canRegisterSoftware = user.roles.includes('SoftwareManager') &&
        (projects.find(item => item.manager.id === user.employeeId)?.manager.canRegisterSoftware ?? true);

      if (path === 'projects/new' && user.canRegisterSoftware) {
        mountNewProject(root, { name: memberName(user) }, result => {
          createdProject = result;
          projectId = result.id;
          location.hash = 'projects';
        }, {
          timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC',
          save: ({ name, description, timeZone }) => request('/software', { method: 'POST', body: { name, description, timeZone } }),
        });
      } else if (path === 'projects' || path === 'projects/new' || (!project && !path.startsWith('ticket/'))) {
        const withTeams = await Promise.all(projects.map(async item => ({ ...item, teams: await loadTeams(item) })));
        if (current !== revision) return;
        updateNav('projects');
        mountProjects(root, withTeams, createdProject);
        createdProject = undefined;
        return;
      } else if (path.startsWith('ticket/')) {
        const ticket = await request('/tickets/' + encodeURIComponent(path.slice(7)));
        if (current !== revision) return;
        const ticketProject = projects.find(item => item.id === ticket.softwareId);
        const teams = await loadTeams(ticketProject);
        if (current !== revision) return;
        selectProject(ticket.softwareId);
        mountServerTicket(root, ticket, ticketProject, {
          teams, created: ticket.id === createdTicketId, user, request, target: new URLSearchParams(query), reload: render,
        });
        createdTicketId = undefined;
      } else if (path === 'new' && user.roles.includes('Tester')) {
        const submitWithAttachment = createAttachmentSubmit(request);
        changeFormProject = mountNewTicket(root, projectId, {
          projects: names, readFile: file => file,
          onProjectChange(id) {
            selectProject(id);
            root.querySelector('.back-link').href = '#project/' + id;
          },
          save({ softwareId, title, attachment, ...details }) {
            return submitWithAttachment(softwareId, attachment, attachments => request('/tickets', {
              method: 'POST', body: { softwareId, title, details: { ...details, attachments } },
            }));
          },
          onCreated(ticket) {
            createdTicketId = ticket.id;
            location.hash = ticketHref(ticket.id);
          },
        });
      } else {
        if (path !== '' && path !== 'project/' + projectId) {
          history.replaceState(history.state, '', '#project/' + projectId);
        }
        const teams = await loadTeams(project);
        if (current !== revision) return;
        if (!ticketLists.has(project.id)) ticketLists.set(project.id, {});
        mountProjectTickets(root, project, teams, user, request, ticketLists.get(project.id));
        return;
      }
      mountBackLink(root, projectId);
    } catch (cause) {
      if (current !== revision || cause.status === 401) return;
      const view = cloneTemplate('workspace-error-template');
      if (path.startsWith('ticket/') && cause.status === 404) view.querySelector('h1').textContent = 'Тикет не найден';
      view.querySelector('[role="alert"]').textContent = cause.message;
      view.querySelector('button').onclick = render;
      root.replaceChildren(view);
    }
  }

  select.addEventListener('change', () => {
    if (changeFormProject) changeFormProject(select.value);
    else location.hash = 'project/' + select.value;
  });
  window.addEventListener('hashchange', render);
  render();
}
