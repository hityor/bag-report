let csrf;

class ApiError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

const messages = {
  400: 'Сервер отклонил запрос. Обновите страницу и попробуйте снова.',
  401: 'Сессия завершена. Войдите снова.',
  403: 'У вас нет прав для этого действия.',
  413: 'Файл больше 1 МиБ.',
  429: 'Слишком много запросов. Попробуйте позже.',
  507: 'Хранилище вложений заполнено.',
};

async function send(path, options) {
  let response;
  try {
    response = await fetch('/api' + path, { credentials: 'same-origin', cache: 'no-store', ...options });
  } catch {
    throw new Error('Нет связи с сервером. Проверьте подключение.');
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    const fallback = response.status === 429 && path === '/auth/login'
      ? 'Слишком много попыток входа. Попробуйте через минуту.' : messages[response.status];
    const message = problem?.detail || Object.values(problem?.errors ?? {}).flat().join(' ') ||
      problem?.title || fallback || 'Не удалось выполнить запрос. Проверьте, запущен ли API.';
    throw new ApiError(response.status, message);
  }
  return response.status === 204 ? null : response.json();
}

export async function api(path, { method = 'GET', body, file } = {}) {
  const headers = { Accept: 'application/json' };
  if (method !== 'GET') {
    csrf ??= await send('/auth/csrf', { headers });
    headers[csrf.headerName] = csrf.token;
  }
  if (file) headers['Content-Type'] = file.type || 'application/octet-stream';
  else if (body !== undefined) headers['Content-Type'] = 'application/json';
  return send(path, { method, headers, body: file ?? JSON.stringify(body) });
}

export async function login(loginName, password) {
  csrf = undefined;
  const result = await api('/auth/login', { method: 'POST', body: { login: loginName, password } });
  csrf = result.csrf;
}

export async function logout() {
  await api('/auth/logout', { method: 'POST' });
  csrf = undefined;
}
