import { mountBackLink } from '../components/back-link.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, fillSelect, ticketHref } from '../ui.js';
import { mountNewTicket } from './new-ticket.js';
import { mountProfile } from './profile.js';
import { mountNewProject, mountProjects } from './projects.js';
import { mountProjectTickets } from './project-tickets.js';
import { ticketDetailView } from './ticket-detail.js';

function memberName(member) {
  return member.firstName + ' ' + member.lastName;
}

function mountServerTicket(root, ticket, projectName, created) {
  const view = ticketDetailView({ ...ticket, ...ticket.details }, projectName, memberName(ticket.reporter), created);
  view.querySelector('#discussion').remove();
  view.querySelector('.ticket-plan').remove();
  const plan = view.querySelector('.ticket-workflow');
  plan.querySelector('h2').textContent = 'План исправления';
  plan.querySelector('[data-team-details]').hidden = false;
  plan.querySelector('[data-workflow-team]').textContent = ticket.teamId ?? 'Не назначена';
  plan.querySelector('[data-workflow-developers]').textContent = ticket.assignees.map(memberName).join(', ') || 'Не назначены';
  plan.querySelector('[data-workflow-deadline]').textContent = formatDeadline(ticket.deadline);
  plan.querySelector('[data-result-details]').hidden = true;
  if (ticket.fixOrder) {
    plan.querySelector('[data-order-details]').hidden = false;
    plan.querySelector('[data-fix-order]').textContent = 'Ранг ' + ticket.fixOrder.rank + ' · ' + ticket.fixOrder.reason;
  }
  if (ticket.details.attachments.length) {
    const heading = document.createElement('h3');
    heading.textContent = 'Материалы';
    const files = document.createElement('ul');
    for (const file of ticket.details.attachments) {
      const item = document.createElement('li');
      item.textContent = file.fileName;
      files.append(item);
    }
    view.querySelector('article').append(heading, files);
  }
  root.replaceChildren(view);
}

export function startWorkspace(root, user, request, updateAccount) {
  const select = document.querySelector('#current-project');
  const account = document.querySelector('.account');
  const nav = document.querySelector('.sidebar-nav');
  nav.querySelector('[href="#notifications"]').hidden = true;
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
    const section = path.startsWith('projects') ? '#projects' : '#';
    for (const link of nav.querySelectorAll('a')) {
      const active = path !== 'profile' && link.getAttribute('href') === section;
      link.classList.toggle('active', active);
      link.ariaCurrent = active ? 'page' : null;
    }
  }

  async function render() {
    const current = ++revision;
    const path = location.hash.slice(1).split('?')[0];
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
        updateNav('projects');
        mountProjects(root, projects, user, createdProject);
        createdProject = undefined;
        return;
      } else if (path.startsWith('ticket/')) {
        const ticket = await request('/tickets/' + encodeURIComponent(path.slice(7)));
        if (current !== revision) return;
        selectProject(ticket.softwareId);
        mountServerTicket(root, ticket, names[ticket.softwareId] ?? ticket.softwareId, ticket.id === createdTicketId);
        createdTicketId = undefined;
      } else if (path === 'new' && user.roles.includes('Tester')) {
        changeFormProject = mountNewTicket(root, projectId, {
          projects: names, allowAttachments: false,
          onProjectChange(id) {
            selectProject(id);
            root.querySelector('.back-link').href = '#project/' + id;
          },
          save({ softwareId, title, description, expectedResult, actualResult, reproductionSteps, priority }) {
            return request('/tickets', { method: 'POST', body: {
              softwareId, title, details: { description, expectedResult, actualResult, reproductionSteps, priority },
            } });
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
        mountProjectTickets(root, project, user, request);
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
