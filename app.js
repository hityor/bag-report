'use strict';

const app = document.querySelector('#app');
const projectSelect = document.querySelector('#current-project');
const globalSearch = document.querySelector('#global-search');
const searchInput = globalSearch.querySelector('input');
const filters = { query: '', status: '', priority: '', teamId: '' };
const pageSize = 5;
const plural = new Intl.PluralRules('ru-RU');
let projectId = 'campus';
let page = 0;
let registeredTicketNumber = null;

const deadlineFormat = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  timeZone: 'Asia/Krasnoyarsk',
});

const dateTimeFormat = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit',
  timeZone: 'Asia/Krasnoyarsk',
});
const timeFormat = new Intl.DateTimeFormat('ru-RU', {
  hour: '2-digit', minute: '2-digit', timeZone: 'Asia/Krasnoyarsk',
});

const htmlEntities = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  '"': '&quot;',
  "'": '&#39;',
};

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, character => htmlEntities[character]);
}

function optionTags(items, selected) {
  return Object.entries(items).map(([value, label]) =>
    `<option value="${escapeHtml(value)}"${value === selected ? ' selected' : ''}>${escapeHtml(label)}</option>`
  ).join('');
}

function badge(kind, value, label) {
  return `<span class="badge badge--${kind}-${escapeHtml(value.toLowerCase())}">${escapeHtml(label)}</span>`;
}

function renderHeading(title, subtitle) {
  return `<div class="page-heading"><h1>${escapeHtml(title)}</h1><p>${escapeHtml(subtitle)}</p></div>`;
}

function projectSubtitle(id) {
  return `${software[id]} · Веб-приложение`;
}

function ticketRow(ticket) {
  const deadline = ticket.deadline
    ? deadlineFormat.format(new Date(ticket.deadline)).replaceAll('.', '').replace(/ г$/, '')
    : '—';

  return `
    <tr>
      <td class="ticket-title"><a href="#ticket/${encodeURIComponent(ticket.number)}">${escapeHtml(ticket.number)}&nbsp; ${escapeHtml(ticket.title)}</a></td>
      <td>${badge('status', ticket.status, statuses[ticket.status])}</td>
      <td>${badge('priority', ticket.priority, priorities[ticket.priority])}</td>
      <td>${escapeHtml(teams[ticket.teamId] ?? 'Не назначена')}</td>
      <td>${escapeHtml(deadline)}</td>
    </tr>`;
}

function projectTickets() {
  return listTickets().filter(ticket => ticket.softwareId === projectId);
}

function updateResults() {
  const allTickets = projectTickets();
  const query = filters.query.trim().toLocaleLowerCase('ru');
  const tickets = allTickets.filter(ticket => {
    const title = `${ticket.number} ${ticket.title}`.toLocaleLowerCase('ru');
    return title.includes(query)
      && (!filters.status || ticket.status === filters.status)
      && (!filters.priority || ticket.priority === filters.priority)
      && (!filters.teamId || (ticket.teamId ?? 'unassigned') === filters.teamId);
  });
  const visible = tickets.slice(page * pageSize, (page + 1) * pageSize);

  app.querySelector('tbody').innerHTML = visible.map(ticketRow).join('');
  app.querySelector('.empty').hidden = tickets.length > 0;
  app.querySelector('#no-tickets').hidden = allTickets.length > 0;
  app.querySelector('#no-results').hidden = allTickets.length === 0;
  app.querySelector('#result-count').textContent = `Показано ${visible.length} из ${tickets.length} тикетов`;
  app.querySelector('#previous-page').disabled = page === 0;
  app.querySelector('#next-page').disabled = (page + 1) * pageSize >= tickets.length;
}

function ticketCount(count) {
  const category = plural.select(count);
  const noun = { one: 'тикет', few: 'тикета', many: 'тикетов' };
  return `${count} ${noun[category] ?? 'тикета'}`;
}

function renderList() {
  const tickets = projectTickets();
  const ready = tickets.filter(ticket => ticket.status === 'READY_FOR_REVIEW').length;
  document.title = 'Тикеты · Баг-трекер';
  app.innerHTML = `
    ${renderHeading('Тикеты', projectSubtitle(projectId))}
    <div class="list-toolbar">
      <span class="summary-pill">${ticketCount(tickets.length)}</span>
      <span class="summary-pill">${tickets.filter(ticket => !ticket.teamId).length} без команды</span>
      <span class="summary-pill">${ready} ${plural.select(ready) === 'one' ? 'готов' : 'готовы'} к проверке</span>
      <a class="button button--primary create-button" href="#new">Создать баг-репорт</a>
    </div>
    <section class="panel ticket-list" aria-labelledby="list-heading">
      <h2 id="list-heading">Все тикеты</h2>
      <form class="filters" aria-label="Фильтры тикетов">
        <label>Номер или название
          <input name="query" type="search" placeholder="Поиск по тикетам" value="${escapeHtml(filters.query)}">
        </label>
        <label>Статус
          <select name="status"><option value="">Все статусы</option>${optionTags(statuses, filters.status)}</select>
        </label>
        <label>Приоритет
          <select name="priority"><option value="">Все приоритеты</option>${optionTags(priorities, filters.priority)}</select>
        </label>
        <label>Команда
          <select name="teamId"><option value="">Все команды</option>${optionTags({ ...teams, unassigned: 'Не назначена' }, filters.teamId)}</select>
        </label>
      </form>
      <div class="table-scroll" tabindex="0" role="region" aria-label="Список тикетов">
        <table>
          <colgroup><col class="ticket-column"><col span="3" class="data-column"><col class="deadline-column"></colgroup>
          <thead>
            <tr><th scope="col">Тикет</th><th scope="col">Статус</th><th scope="col">Приоритет</th><th scope="col">Команда</th><th scope="col">Дедлайн</th></tr>
          </thead>
          <tbody></tbody>
        </table>
      </div>
      <div class="empty" hidden>
        <div id="no-tickets">
          <strong>В этом ПО пока нет тикетов</strong>
          <p>Зарегистрируйте первую ошибку в выбранном ПО.</p>
          <a class="button button--primary" href="#new">Создать баг-репорт</a>
        </div>
        <div id="no-results">
          <strong>Ничего не найдено</strong>
          <p>Измените запрос или сбросьте фильтры.</p>
          <button class="button button--primary" id="reset-filters" type="button">Сбросить фильтры</button>
        </div>
      </div>
      <footer class="list-footer">
        <span id="result-count" role="status"></span>
        <div class="pagination">
          <button class="button button--secondary" id="previous-page" type="button">Назад</button>
          <button class="button button--secondary" id="next-page" type="button">Далее</button>
        </div>
      </footer>
    </section>`;

  const filterForm = app.querySelector('.filters');
  filterForm.addEventListener('submit', event => event.preventDefault());
  filterForm.addEventListener('input', event => {
    filters[event.target.name] = event.target.value;
    searchInput.value = filters.query;
    page = 0;
    updateResults();
  });
  app.querySelector('#reset-filters').addEventListener('click', () => {
    clearFilters();
    renderList();
    app.querySelector('[name="query"]').focus();
  });
  app.querySelector('#previous-page').addEventListener('click', () => {
    page -= 1;
    updateResults();
  });
  app.querySelector('#next-page').addEventListener('click', () => {
    page += 1;
    updateResults();
  });
  updateResults();
}

function clearFilters() {
  for (const key of Object.keys(filters)) filters[key] = '';
  searchInput.value = '';
  page = 0;
}

function attachmentLabel(attachment) {
  const name = escapeHtml(attachment.name);
  const size = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 })
    .format(attachment.size / 1024);
  return `<span class="icon icon-attachment" aria-hidden="true"></span>${name} · ${size} КБ`;
}

function renderAttachment(attachment) {
  if (!attachment) return '';

  const label = attachmentLabel(attachment);
  if (!attachment.dataUrl) return `<div class="attachment">${label}</div>`;

  return `<a class="attachment attachment-link" href="${escapeHtml(attachment.dataUrl)}" download="${escapeHtml(attachment.name)}">${label}</a>`;
}

const permittedExtensions = /\.(png|jpe?g|gif|webp|bmp|avif|log|txt)$/i;

function readAttachment(file) {
  if (!file) return Promise.resolve(null);

  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.addEventListener('load', () => resolve({
      name: file.name,
      size: file.size,
      dataUrl: reader.result,
    }));
    reader.addEventListener('error', reject);
    reader.readAsDataURL(file);
  });
}

function validateAttachment(file) {
  if (!file) return '';
  if (!permittedExtensions.test(file.name)) return 'Допустимы изображения и текстовые логи.';
  if (file.size > 1024 * 1024) return 'Выберите файл до 1 МБ.';
  return '';
}

function bindAttachmentPreview(form) {
  const input = form.elements.namedItem('attachment');
  const preview = form.querySelector('.attachment-preview');
  const error = form.querySelector('#attachment-error');
  const material = form.querySelector('.materials .attachment-trigger');
  const emptyMaterialLabel = material?.innerHTML;
  input.addEventListener('change', () => {
    const file = input.files[0];
    const message = validateAttachment(file);
    input.setAttribute('aria-invalid', String(Boolean(message)));
    error.textContent = message;
    error.hidden = !message;
    if (material) {
      material.innerHTML = file ? attachmentLabel(file) : emptyMaterialLabel;
      return;
    }
    preview.hidden = !file;
    preview.innerHTML = file ? attachmentLabel(file) : '';
  });
}

function attachmentInput(label) {
  return `<label class="attachment-picker">
    <input type="file" name="attachment" aria-label="Прикрепить файл" accept=".png,.jpg,.jpeg,.gif,.webp,.bmp,.avif,.log,.txt" aria-describedby="attachment-error">
    <span class="attachment-trigger">${label}</span>
  </label>
  <div class="attachment attachment-preview" hidden></div>
  <span class="field-error" id="attachment-error" hidden></span>`;
}

function renderDiscussion(ticket, active = 'comments') {
  const panel = app.querySelector('#discussion');
  panel.innerHTML = `
    <h2>Обсуждение</h2>
    <div class="discussion-nav" aria-label="Раздел обсуждения">
      <button type="button" data-panel="comments" aria-pressed="${active === 'comments'}">Комментарии</button>
      <button type="button" data-panel="history" aria-pressed="${active === 'history'}">История изменений</button>
    </div>`;

  for (const button of panel.querySelectorAll('[data-panel]')) {
    button.addEventListener('click', () => {
      renderDiscussion(ticket, button.dataset.panel);
      panel.querySelector('[aria-pressed="true"]').focus();
    });
  }

  if (active === 'history') {
    panel.insertAdjacentHTML('beforeend', `
      <p class="comment-meta">${dateTimeFormat.format(new Date(ticket.createdAt))}</p>
      <p>Создан баг-репорт · ${reporter}</p>`);
    return;
  }

  const comments = [...(ticket.comments ?? []), ...listComments(ticket.number)];
  panel.insertAdjacentHTML('beforeend', `
    <div class="comments">
      ${comments.map(comment => `
        <div class="comment">
          <p class="comment-meta">${reporter} · тестировщик · ${timeFormat.format(new Date(comment.createdAt))}</p>
          <p class="multiline">${escapeHtml(comment.text)}</p>
          ${renderAttachment(comment.attachment)}
        </div>`).join('')}
    </div>
    <form class="comment-form">
      <label>Новый комментарий
        <textarea name="comment" required rows="3" placeholder="Напишите комментарий или запрос на уточнение..."></textarea>
      </label>
      <p class="field-error form-error" role="alert" hidden></p>
      <div class="form-actions">
        <div class="comment-attachment">${attachmentInput('Прикрепить файл')}</div>
        <button class="button button--primary" type="submit">Отправить комментарий</button>
      </div>
    </form>`);

  const form = panel.querySelector('form');
  bindAttachmentPreview(form);
  const input = form.elements.namedItem('comment');
  input.addEventListener('input', () => input.setCustomValidity(''));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    const text = input.value.trim();
    if (!text) {
      input.setCustomValidity('Введите комментарий.');
      input.reportValidity();
      return;
    }

    const attachmentField = form.elements.namedItem('attachment');
    const file = attachmentField.files[0];
    if (validateAttachment(file)) {
      attachmentField.focus();
      return;
    }

    const button = form.querySelector('[type="submit"]');
    button.disabled = true;
    try {
      const attachment = await readAttachment(file);
      addComment(ticket.number, { text, attachment, createdAt: new Date().toISOString() });
    } catch {
      const error = form.querySelector('.form-error');
      error.textContent = 'Не удалось сохранить комментарий. Проверьте размер файла и место в браузере.';
      error.hidden = false;
      button.disabled = false;
      return;
    }

    if (form.isConnected) {
      renderDiscussion(ticket);
      panel.querySelector('[name="comment"]').focus();
    }
  });
}

function reviewStatus(ticket) {
  if (ticket.status === 'NEW') return 'Баг зарегистрирован. Ожидает назначения команды.';
  if (ticket.status === 'READY_FOR_REVIEW') return 'Исправление готово к проверке.';
  if (ticket.status === 'CLOSED') return 'Проверка исправления пройдена.';
  return statuses[ticket.status];
}

function renderTicket(number) {
  const ticket = listTickets().find(item => item.number === number);
  if (!ticket) {
    document.title = 'Тикет не найден · Баг-трекер';
    app.innerHTML = `${renderHeading('Тикет не найден', projectSubtitle(projectId))}
      <a class="button button--secondary" href="#">К списку тикетов</a>`;
    return;
  }

  projectId = ticket.softwareId;
  projectSelect.value = projectId;
  document.title = `${ticket.number} · Баг-трекер`;
  const timestamp = dateTimeFormat.format(new Date(ticket.createdAt)).replace(/ г\. в /, ', ');
  app.innerHTML = `
    ${renderHeading(ticket.title, `${ticket.number} · ${software[ticket.softwareId]} · Создала ${reporter} · ${timestamp}`)}
    <div class="ticket-badges">
      ${badge('status', ticket.status, statuses[ticket.status])}
      ${badge('priority', ticket.priority, priorities[ticket.priority])}
    </div>
    ${registeredTicketNumber === number ? `<p class="success" role="status"><span aria-hidden="true">✓</span> Баг-репорт ${escapeHtml(number)} создан.</p>` : ''}
    <div class="detail-grid">
      <div class="detail-main">
        <article class="panel detail">
          <h2>Описание ошибки</h2>
          <p class="multiline">${escapeHtml(ticket.description)}</p>
          <h3>Шаги воспроизведения</h3>
          <ol>${ticket.reproductionSteps.map(step => `<li>${escapeHtml(step)}</li>`).join('')}</ol>
          <div class="result-grid">
            <section>
              <h3>Ожидаемый результат</h3>
              <p class="multiline">${escapeHtml(ticket.expectedResult)}</p>
            </section>
            <section>
              <h3>Фактический результат</h3>
              <p class="multiline">${escapeHtml(ticket.actualResult)}</p>
            </section>
          </div>
          ${renderAttachment(ticket.attachment)}
        </article>
        <section class="panel detail" id="discussion" aria-label="Обсуждение"></section>
      </div>
      <aside class="panel detail review">
        <h2>Проверка исправления</h2>
        <div>Результат</div>
        <p>${escapeHtml(reviewStatus(ticket))}</p>
      </aside>
    </div>`;
  renderDiscussion(ticket);
}

function renderNewTicket() {
  document.title = 'Создание баг-репорта · Баг-трекер';
  app.innerHTML = `
    ${renderHeading('Создание баг-репорта', projectSubtitle(projectId))}
    <form class="panel ticket-form" novalidate>
      <h2>Описание ошибки</h2>
      <label>Проект / ПО *
        <select name="softwareId" required aria-describedby="softwareId-error">${optionTags(software, projectId)}</select>
        <span class="field-error" id="softwareId-error" hidden></span>
      </label>
      <label>Название бага *
        <input name="title" required maxlength="120" placeholder="Не работает подтверждение заказа" aria-describedby="title-error">
        <span class="field-error" id="title-error" hidden></span>
      </label>
      <label>Описание *
        <textarea name="description" required placeholder="При нажатии «Подтвердить заказ» ничего не происходит." aria-describedby="description-error"></textarea>
        <span class="field-error" id="description-error" hidden></span>
      </label>
      <label>Шаги воспроизведения *
        <textarea name="steps" required placeholder="1. Добавить товар в корзину.&#10;2. Заполнить обязательные поля.&#10;3. Нажать «Подтвердить заказ»." aria-describedby="steps-error"></textarea>
        <span class="field-error" id="steps-error" hidden></span>
      </label>
      <div class="form-columns">
        <label>Ожидаемый результат *
          <textarea name="expectedResult" required placeholder="Заказ создан, показан его номер." aria-describedby="expectedResult-error"></textarea>
          <span class="field-error" id="expectedResult-error" hidden></span>
        </label>
        <label>Фактический результат *
          <textarea name="actualResult" required placeholder="Страница не меняется, заказа нет." aria-describedby="actualResult-error"></textarea>
          <span class="field-error" id="actualResult-error" hidden></span>
        </label>
      </div>
      <div class="form-columns form-columns--materials">
        <label>Приоритет *
          <select name="priority" required aria-describedby="priority-error">
            <option value="">Выберите приоритет</option>
            ${optionTags(priorities)}
          </select>
          <span class="field-error" id="priority-error" hidden></span>
        </label>
        <div class="materials">
          <p>Материалы</p>
          ${attachmentInput('<span class="icon icon-attachment" aria-hidden="true"></span> Прикрепить файл')}
        </div>
      </div>
      <p class="field-error form-error" role="alert" hidden></p>
      <div class="form-actions">
        <a class="button button--secondary" href="#">Отмена</a>
        <button class="button button--primary" type="submit">Создать тикет</button>
      </div>
    </form>`;
  bindTicketForm(app.querySelector('form'));
}

const requiredMessages = {
  softwareId: 'Выберите проект.',
  title: 'Введите название бага.',
  description: 'Опишите ошибку.',
  steps: 'Укажите шаги воспроизведения.',
  expectedResult: 'Укажите ожидаемый результат.',
  actualResult: 'Укажите фактический результат.',
  priority: 'Выберите приоритет.',
};

function setFieldError(field, message) {
  const error = field.form.querySelector(`#${field.name}-error`);
  error.textContent = message;
  error.hidden = !message;
  field.setAttribute('aria-invalid', String(Boolean(message)));
}

function bindTicketForm(form) {
  bindAttachmentPreview(form);
  form.addEventListener('input', event => {
    if (Object.hasOwn(requiredMessages, event.target.name) && event.target.value.trim()) {
      setFieldError(event.target, '');
    }
  });

  form.addEventListener('submit', async event => {
    event.preventDefault();
    const values = {};
    let firstInvalid;
    for (const [name, message] of Object.entries(requiredMessages)) {
      const field = form.elements.namedItem(name);
      values[name] = field.value.trim();
      setFieldError(field, values[name] ? '' : message);
      if (!values[name]) firstInvalid ??= field;
    }

    const attachmentField = form.elements.namedItem('attachment');
    const file = attachmentField.files[0];
    if (validateAttachment(file)) firstInvalid ??= attachmentField;
    if (firstInvalid) {
      firstInvalid.focus();
      return;
    }

    const button = form.querySelector('[type="submit"]');
    button.disabled = true;
    let ticket;
    try {
      const attachment = await readAttachment(file);
      const reproductionSteps = values.steps.split(/\r?\n/).map(step => step.trim()).filter(Boolean);
      ticket = createTicket({
        softwareId: values.softwareId,
        title: values.title,
        description: values.description,
        reproductionSteps,
        expectedResult: values.expectedResult,
        actualResult: values.actualResult,
        priority: values.priority,
        attachment,
      });
    } catch {
      const error = form.querySelector('.form-error');
      error.textContent = 'Не удалось сохранить тикет. Проверьте размер файла и место в браузере.';
      error.hidden = false;
      button.disabled = false;
      return;
    }

    if (form.isConnected) {
      clearFilters();
      registeredTicketNumber = ticket.number;
      location.hash = `ticket/${ticket.number}`;
    }
  });
}

function renderRoute() {
  const path = location.hash.slice(1);
  if (path === 'new') {
    renderNewTicket();
    return;
  }
  if (path.startsWith('ticket/')) {
    renderTicket(path.slice('ticket/'.length));
    return;
  }
  renderList();
}

projectSelect.innerHTML = optionTags(software, projectId);
projectSelect.addEventListener('change', () => {
  projectId = projectSelect.value;
  clearFilters();
  if (location.hash.length > 1) location.hash = '';
  else renderList();
});
document.querySelector('#projects-button').addEventListener('click', () => {
  if (typeof projectSelect.showPicker === 'function') projectSelect.showPicker();
  else projectSelect.focus();
});
globalSearch.addEventListener('submit', event => {
  event.preventDefault();
  if (location.hash.length > 1) location.hash = '';
});
searchInput.addEventListener('input', () => {
  filters.query = searchInput.value;
  page = 0;
  const input = app.querySelector('[name="query"]');
  if (input) {
    input.value = filters.query;
    updateResults();
  }
});
window.addEventListener('hashchange', () => {
  renderRoute();
  const heading = app.querySelector('h1');
  heading.tabIndex = -1;
  heading.focus();
  window.scrollTo(0, 0);
});
renderRoute();
