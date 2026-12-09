import { getProjectTeams, getTeamDevelopers } from '../data/demo-data.js';
import { registerProject } from '../data/project-store.js';
import { getDeveloperName, getUser } from '../data/session.js';
import { cloneTemplate, setFieldError } from '../ui.js';

function renderTeam(name, leadName, developerNames) {
  const team = document.createElement('section');
  const heading = document.createElement('h4');
  const lead = document.createElement('p');
  const members = document.createElement('p');
  heading.textContent = name;
  lead.textContent = 'Тимлид: ' + leadName;
  members.textContent = developerNames.length ? 'Разработчики: ' + developerNames.join(', ') : 'Разработчиков пока нет.';
  team.append(heading, lead, members);
  return team;
}

const memberName = member => member.firstName + ' ' + member.lastName;

export function mountProjects(root, projects, user, createdProject) {
  const view = cloneTemplate('projects-template');
  view.querySelector('[data-register-project]').hidden = !user.canRegisterSoftware;
  const list = view.querySelector('.project-list');
  if (!projects.length) list.textContent = 'У вас пока нет доступных проектов.';
  for (const project of projects) {
    const card = cloneTemplate('project-card-template');
    card.querySelector('h3').textContent = project.name;
    const description = card.querySelector('[data-project-description]');
    description.textContent = project.description;
    description.hidden = !project.description;
    const manager = project.manager;
    const managerName = manager ? memberName(manager) : getUser(project.managerId).name;
    card.querySelector('[data-project-manager]').textContent = 'Руководитель: ' + managerName;
    card.querySelector('[data-project-tickets]').href = '#project/' + encodeURIComponent(project.id);
    const teamList = card.querySelector('.project-teams');
    if (project.teams) {
      for (const team of project.teams) {
        teamList.append(renderTeam(team.name, memberName(team.lead), team.developers.map(memberName)));
      }
    } else {
      for (const [id, name] of Object.entries(getProjectTeams(project.id))) {
        teamList.append(renderTeam(name, getUser('lead-' + id).name, Object.keys(getTeamDevelopers(id)).map(getDeveloperName)));
      }
    }
    if (!teamList.childElementCount) teamList.textContent = 'Команды пока не назначены.';
    list.append(card);
  }
  if (createdProject) view.querySelector('[role="status"]').textContent = `ПО «${createdProject.name}» зарегистрировано.`;
  document.title = 'Проекты / ПО · Баг-трекер';
  root.replaceChildren(view);
}

export function mountNewProject(root, user, onCreated, { save = registerProject, timeZone } = {}) {
  const view = cloneTemplate('new-project-template');
  const form = view.querySelector('form');
  const name = form.elements.namedItem('name');
  const submit = form.querySelector('[type="submit"]');
  const error = form.querySelector('[data-save-error]');
  form.elements.namedItem('manager').value = user.name;
  const zone = form.elements.timeZone;
  zone.closest('label').hidden = !timeZone;
  zone.disabled = !timeZone;
  zone.value = timeZone ?? '';
  name.addEventListener('input', () => setFieldError(name, ''));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (submit.disabled) return;
    error.hidden = true;
    if (!name.value.trim()) {
      setFieldError(name, 'Введите название ПО.');
      name.focus();
      return;
    }
    submit.disabled = true;
    try {
      const project = await save(Object.fromEntries(new FormData(form)));
      if (form.isConnected) onCreated(project);
    } catch (cause) {
      error.textContent = cause instanceof DOMException ? 'Не удалось сохранить ПО в браузере.' : cause.message;
      error.hidden = false;
      submit.disabled = false;
    }
  });
  document.title = 'Добавление ПО · Баг-трекер';
  root.replaceChildren(view);
}
