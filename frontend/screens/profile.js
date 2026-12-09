import { cloneTemplate, setFieldError } from '../ui.js';

export function mountProfile(root, user, { projectName, team, leadName, save, onSaved }) {
  const view = cloneTemplate('profile-template');
  const form = view.querySelector('form');
  const fields = Array.from(form.querySelectorAll('input'));
  const status = view.querySelector('[data-profile-status]');
  const saveError = form.querySelector('[data-save-error]');
  const lead = view.querySelector('[data-profile-lead]');

  document.title = 'Профиль · Баг-трекер';
  const subtitle = view.querySelector('.page-heading p');
  if (projectName) subtitle.textContent = projectName + ' · Веб-приложение';
  else subtitle.hidden = true;
  view.querySelector('[data-profile-role-label]').textContent = projectName ? 'Роль в ' + projectName : 'Роль';
  view.querySelector('[data-profile-role]').textContent = user.roleLabel;
  view.querySelector('[data-profile-team]').textContent = team ?? 'Команда не назначена';
  view.querySelector('[data-profile-lead-row]').hidden = !leadName;
  if (leadName) lead.textContent = leadName;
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
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (form.querySelector('[type="submit"]').disabled) return;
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
    const values = Object.fromEntries(new FormData(form));
    for (const control of form.elements) control.disabled = true;
    try {
      const updated = await save(values);
      if (!form.isConnected) return;
      for (const field of fields) field.defaultValue = field.value = updated[field.name];
      if (leadName && updated.role === 'lead') lead.textContent = updated.name;
      onSaved?.(updated);
      status.textContent = 'Личные данные сохранены.';
    } catch (error) {
      saveError.textContent = error instanceof DOMException ? 'Не удалось сохранить профиль в браузере.' : error.message;
      saveError.hidden = false;
    } finally {
      for (const control of form.elements) control.disabled = false;
    }
  });
  root.replaceChildren(view);
}
