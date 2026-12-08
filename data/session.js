import { developers, reporter, teamLeads, teams } from './demo-data.js';

const tester = { name: reporter, role: 'tester', roleLabel: 'Тестировщик' };
const manager = { name: 'Алексей Ким', role: 'manager', roleLabel: 'Руководитель ПО', canRegisterSoftware: true };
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
const demoEmails = {
  tester: 'm.orlova', manager: 'a.kim', 'lead-frontend': 'a.petrova', 'lead-backend': 'o.volkov',
  'dev-ilya': 'i.sokolov', 'dev-darya': 'd.smirnova', 'dev-nikita': 'n.belov',
};
const profileKey = accountId => 'opp-bug-tracker:profile:v1:' + accountId;

export function getUser(accountId) {
  if (!Object.hasOwn(demoUsers, accountId)) return undefined;
  const base = demoUsers[accountId];
  const [firstName, lastName] = base.name.split(' ');
  let personal = { firstName, lastName, email: demoEmails[accountId] + '@example.com' };
  try {
    const saved = JSON.parse(localStorage.getItem(profileKey(accountId)));
    if (saved && Object.keys(personal).every(key => typeof saved[key] === 'string' && saved[key].trim())) {
      personal = { firstName: saved.firstName, lastName: saved.lastName, email: saved.email };
    }
  } catch {
    // Demo accounts also work when browser storage is unavailable.
  }
  return { ...base, ...personal, accountId, name: personal.firstName + ' ' + personal.lastName };
}

export function getDeveloperName(id) {
  return getUser('dev-' + id)?.name ?? id;
}

export function saveCurrentProfile({ firstName, lastName, email }) {
  const accountId = getDemoRole() ?? 'tester';
  localStorage.setItem(profileKey(accountId), JSON.stringify({ firstName, lastName, email }));
  return getUser(accountId);
}

export function getDemoRole() {
  if (!localHosts.includes(location.hostname)) return null;
  const role = new URLSearchParams(location.search).get('role');
  return Object.hasOwn(demoUsers, role) ? role : 'tester';
}

export function getDemoRoleOptions() {
  return Object.fromEntries(Object.entries(demoUsers).map(([id, user]) => {
    let label = user.roleLabel;
    if (user.role === 'lead') label += ` · ${teams[user.teamId]}`;
    if (user.role === 'developer') label += ` · ${getUser(id).name}`;
    return [id, label];
  }));
}

export function getCurrentUser() {
  // Temporary local preview until the backend provides the signed-in user.
  return getUser(getDemoRole() ?? 'tester');
}
