import { developers, reporter, teamLeads, teams } from './demo-data.js';

const tester = { name: reporter, role: 'tester', roleLabel: 'Тестировщик' };
const manager = { name: 'Алексей Ким', role: 'manager', roleLabel: 'Руководитель ПО' };
const localHosts = ['localhost', '127.0.0.1', '[::1]'];
const demoUsers = {
  tester,
  manager,
  ...Object.fromEntries(Object.entries(teamLeads).map(([teamId, name]) => [
    `lead-${teamId}`, { name, teamId, role: 'lead', roleLabel: 'Тимлид' },
  ])),
  ...Object.fromEntries(Object.entries(developers).map(([id, developer]) => [
    `dev-${id}`, { ...developer, id, role: 'developer', roleLabel: 'Разработчик' },
  ])),
};

export function getDemoRole() {
  if (!localHosts.includes(location.hostname)) return null;
  const role = new URLSearchParams(location.search).get('role');
  return Object.hasOwn(demoUsers, role) ? role : 'tester';
}

export function getDemoRoleOptions() {
  return Object.fromEntries(Object.entries(demoUsers).map(([id, user]) => {
    let label = user.roleLabel;
    if (user.role === 'lead') label += ` · ${teams[user.teamId]}`;
    if (user.role === 'developer') label += ` · ${user.name}`;
    return [id, label];
  }));
}

export function getCurrentUser() {
  // Temporary local preview until the backend provides the signed-in user.
  return demoUsers[getDemoRole()] ?? tester;
}
