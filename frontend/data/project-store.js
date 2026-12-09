import { software } from './demo-data.js';
import { getCurrentUser } from './session.js';
import { listTickets } from './ticket-store.js';

const storagePrefix = 'opp-bug-tracker:project:v1:';
const defaultProjectIds = ['campus', 'portal'];
const demoProjects = Object.entries(software).map(([id, name]) => ({
  id, name, description: '', managerId: 'manager',
}));

export function listProjects(user = getCurrentUser()) {
  const saved = [];
  try {
    for (const key of Object.keys(localStorage)) {
      if (!key.startsWith(storagePrefix)) continue;
      const project = JSON.parse(localStorage.getItem(key));
      if (project?.managerId === user.accountId) saved.push(project);
    }
  } catch {
    // The built-in projects remain available when browser storage is blocked.
  }
  saved.sort((a, b) => b.createdAt.localeCompare(a.createdAt));
  const visibleDemoIds = new Set([...defaultProjectIds, ...listTickets().map(ticket => ticket.softwareId)]);
  return [...saved, ...demoProjects.filter(project => visibleDemoIds.has(project.id))];
}

export function projectOptions(projects = listProjects()) {
  return Object.fromEntries(projects.map(({ id, name }) => [id, name]));
}

export function registerProject({ name, description }) {
  const user = getCurrentUser();
  if (!user.canRegisterSoftware) throw new Error('Для регистрации ПО нужны права.');
  if (!name.trim()) throw new Error('Введите название ПО.');
  const project = {
    id: 'project-' + crypto.randomUUID(),
    name: name.trim(),
    description: description.trim(),
    managerId: user.accountId,
    createdAt: new Date().toISOString(),
  };
  localStorage.setItem(storagePrefix + project.id, JSON.stringify(project));
  return project;
}
