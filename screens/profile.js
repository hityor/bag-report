import { getProjectTeams } from '../data/demo-data.js';
import { projectOptions } from '../data/project-store.js';
import { getUser, saveCurrentProfile } from '../data/session.js';
import { cloneTemplate, projectSubtitle, setFieldError } from '../ui.js';

export function mountProfile(root, projectId, user, onSaved) {
  const view = cloneTemplate('profile-template');
  const form = view.querySelector('form');
  const fields = Array.from(form.querySelectorAll('input'));
  const status = view.querySelector('[data-profile-status]');
  const saveError = form.querySelector('[data-save-error]');
  const team = getProjectTeams(projectId)[user.teamId];
  const lead = view.querySelector('[data-profile-lead]');

  document.title = 'Профиль · Баг-трекер';
  view.querySelector('.page-heading p').textContent = projectSubtitle(projectId);
  view.querySelector('[data-profile-role-label]').textContent = 'Роль в ' + projectOptions()[projectId];
  view.querySelector('[data-profile-role]').textContent = user.roleLabel;
  view.querySelector('[data-profile-team]').textContent = team ?? 'Команда не назначена';
  view.querySelector('[data-profile-lead-row]').hidden = !team;
  if (team) lead.textContent = getUser('lead-' + user.teamId).name;
  for (const field of fields) field.defaultValue = user[field.name];

  form.addEventListener('reset', () => {
    for (const field of fields) setFieldError(field, '');
    status.textContent = '';
    saveError.hidden = true;
  });
  form.addEventListener('input', event => {
    setFieldError(event.target, '');
    status.textContent = '';
    saveError.hidden = true;
  });
  form.addEventListener('submit', event => {
    event.preventDefault();
    status.textContent = '';
    saveError.hidden = true;
    const missing = { firstName: 'Введите имя.', lastName: 'Введите фамилию.', email: 'Введите электронную почту.' };
    let firstInvalid;
    for (const field of fields) {
      field.value = field.value.trim();
      let message = field.value ? '' : missing[field.name];
      if (field.validity.typeMismatch) message = 'Введите корректный адрес электронной почты.';
      setFieldError(field, message);
      if (message) firstInvalid ??= field;
    }
    if (firstInvalid) {
      firstInvalid.focus();
      return;
    }
    let updated;
    try {
      updated = saveCurrentProfile(Object.fromEntries(new FormData(form)));
    } catch {
      saveError.textContent = 'Не удалось сохранить профиль в браузере. Попробуйте ещё раз.';
      saveError.hidden = false;
      return;
    }
    for (const field of fields) field.defaultValue = updated[field.name];
    if (team && updated.role === 'lead') lead.textContent = updated.name;
    onSaved(updated);
    status.textContent = 'Личные данные сохранены.';
  });
  root.replaceChildren(view);
}
