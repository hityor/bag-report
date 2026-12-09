import { login } from '../data/api.js';

const form = document.querySelector('form');
const password = form.elements.password;
const toggle = form.querySelector('[aria-controls="login-password"]');
const submit = form.querySelector('[type="submit"]');
const error = form.querySelector('[role="alert"]');

if (new URLSearchParams(location.search).has('expired')) {
  error.textContent = 'Сессия завершена. Войдите снова.';
  error.hidden = false;
}
toggle.addEventListener('click', () => {
  const show = password.type === 'password';
  password.type = show ? 'text' : 'password';
  toggle.textContent = show ? 'Скрыть' : 'Показать';
  toggle.setAttribute('aria-label', toggle.textContent + ' пароль');
});

form.addEventListener('submit', async event => {
  event.preventDefault();
  if (submit.disabled) return;
  submit.disabled = true;
  error.hidden = true;
  try {
    await login(form.elements.login.value.trim(), password.value);
    form.reset();
    const destination = new URL('./', location.href);
    if (!import.meta.env?.MODE) destination.search = '?live=1';
    destination.hash = location.hash;
    location.replace(destination);
  } catch (cause) {
    error.textContent = !import.meta.env?.MODE && [404, 501].includes(cause.status)
      ? 'Для входа запустите API и откройте интерфейс через npm run dev.' : cause.message;
    error.hidden = false;
    submit.disabled = false;
    password.focus();
  }
});
submit.disabled = false;
