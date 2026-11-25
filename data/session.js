import { reporter } from './demo-data.js';

const tester = { name: reporter, role: 'tester', roleLabel: 'Тестировщик' };
const manager = { name: 'Алексей Ким', role: 'manager', roleLabel: 'Руководитель ПО' };
const localHosts = ['localhost', '127.0.0.1', '[::1]'];

export function getCurrentUser() {
  // Temporary local preview until the backend provides the signed-in user.
  const localRole = new URLSearchParams(location.search).get('role');
  return localHosts.includes(location.hostname) && localRole === 'manager' ? manager : tester;
}
