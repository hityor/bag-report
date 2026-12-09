import { mountAttachmentPicker, readAttachment } from '../components/attachment.js';
import { priorities } from '../data/demo-data.js';
import { projectOptions } from '../data/project-store.js';
import { createTicket } from '../data/ticket-store.js';
import { cloneTemplate, fillSelect, projectSubtitle, setFieldError } from '../ui.js';

const requiredMessages = {
  softwareId: 'Выберите проект.',
  title: 'Введите название бага.',
  description: 'Опишите ошибку.',
  steps: 'Укажите шаги воспроизведения.',
  expectedResult: 'Укажите ожидаемый результат.',
  actualResult: 'Укажите фактический результат.',
  priority: 'Выберите приоритет.',
};

export function mountNewTicket(root, projectId, { user, onCreated, onProjectChange }) {
  const view = cloneTemplate('new-ticket-template');
  const form = view.querySelector('form');
  const button = form.querySelector('[type="submit"]');
  const formError = form.querySelector('.form-error');
  const attachmentPicker = mountAttachmentPicker(form.querySelector('.materials'), { inlinePreview: true });

  const subtitle = view.querySelector('.page-heading p');
  const project = form.elements.namedItem('softwareId');
  function changeProject(id) {
    project.value = id;
    subtitle.textContent = projectSubtitle(id);
    onProjectChange(id);
  }
  fillSelect(project, projectOptions(), projectId);
  subtitle.textContent = projectSubtitle(projectId);
  project.addEventListener('change', () => changeProject(project.value));
  fillSelect(form.elements.namedItem('priority'), priorities);

  form.addEventListener('input', event => {
    const field = event.target;
    if (Object.hasOwn(requiredMessages, field.name) && field.value.trim()) {
      setFieldError(field, '');
    }
  });

  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (button.disabled) return;
    formError.hidden = true;

    const values = {};
    let firstInvalid;
    for (const [name, message] of Object.entries(requiredMessages)) {
      const field = form.elements.namedItem(name);
      values[name] = field.value.trim();
      setFieldError(field, values[name] ? '' : message);
      if (!values[name]) firstInvalid ??= field;
    }

    if (!attachmentPicker.update()) firstInvalid ??= attachmentPicker.input;
    if (firstInvalid) {
      firstInvalid.focus();
      return;
    }

    button.disabled = true;
    let ticket;
    try {
      const attachment = await readAttachment(attachmentPicker.input.files[0]);
      const { steps, ...details } = values;
      const reproductionSteps = steps.split(/\r?\n/).map(step => step.trim()).filter(Boolean);
      ticket = createTicket({ ...details, reproductionSteps, attachment, reporterName: user.name, reporterId: user.accountId });
    } catch {
      formError.textContent = 'Не удалось сохранить тикет. Проверьте размер файла и место в браузере.';
      formError.hidden = false;
      button.disabled = false;
      return;
    }

    if (form.isConnected) onCreated(ticket);
  });

  document.title = 'Создание баг-репорта · Баг-трекер';
  root.replaceChildren(view);
  return changeProject;
}
