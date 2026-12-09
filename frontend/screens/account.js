import { api, logout } from '../data/api.js';
import { cloneTemplate } from '../ui.js';
import { startWorkspace } from './workspace.js';

const roleLabels = {
  Tester: 'Тестировщик',
  Developer: 'Разработчик',
  TeamLead: 'Тимлид',
  SoftwareManager: 'Руководитель ПО',
};

export function startSession() {
  const root = document.querySelector('#app');
  const logoutButton = document.querySelector('.logout');
  const logoutError = document.querySelector('.logout-error');
  const accountName = document.querySelector('[data-account-name]');
  const accountRole = document.querySelector('[data-account-role]');

  function showLogin(expired = false, destination = location.hash) {
    location.replace('./login.html' + (expired ? '?expired=1' : '') + destination);
  }

  async function sessionRequest(path, options) {
    try {
      return await api(path, options);
    } catch (cause) {
      if (cause.status === 401) showLogin(true);
      throw cause;
    }
  }

  function updateAccount(profile) {
    accountName.textContent = profile.firstName + ' ' + profile.lastName;
    accountRole.textContent = profile.roleLabel;
  }

  async function loadProfile() {
    document.body.classList.add('session-page');
    root.textContent = 'Загрузка профиля…';
    let profile;
    try {
      profile = await api('/profile');
    } catch (cause) {
      if (cause.status === 401) {
        showLogin();
        return;
      }
      const view = cloneTemplate('session-error-template');
      view.querySelector('[role="alert"]').textContent = cause.message;
      view.querySelector('button').addEventListener('click', loadProfile);
      root.replaceChildren(view);
      return;
    }
    profile.roleLabel = profile.roles.map(role => roleLabels[role] ?? role).join(', ');
    updateAccount(profile);
    startWorkspace(root, profile, sessionRequest, updateAccount);
    document.body.classList.remove('session-page');
    logoutButton.hidden = false;
  }

  logoutButton.addEventListener('click', async () => {
    logoutButton.disabled = true;
    logoutError.hidden = true;
    try {
      await logout();
      showLogin(false, '');
    } catch (cause) {
      if (cause.status === 401) showLogin();
      else {
        logoutError.textContent = cause.message;
        logoutError.hidden = false;
      }
    } finally {
      logoutButton.disabled = false;
    }
  });
  window.addEventListener('pageshow', event => { if (event.persisted) location.reload(); });
  loadProfile();
}
