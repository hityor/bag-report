import { cloneTemplate, setFieldError } from '../ui.js';

const permittedExtensions = /\.(png|jpe?g|gif|webp|bmp|avif|log|txt)$/i;
const maxSize = 1024 * 1024;
const sizeFormat = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 });

function attachmentLabel(attachment) {
  return `${attachment.name} · ${sizeFormat.format(attachment.size / 1024)} КБ`;
}

function validationMessage(file) {
  if (!file) return '';
  if (!permittedExtensions.test(file.name)) return 'Допустимы изображения и текстовые логи.';
  if (!file.size) return 'Выберите непустой файл.';
  if (file.size > maxSize) return 'Выберите файл до 1 МиБ.';
  return '';
}

export function mountAttachmentPicker(container, { inlinePreview = false, errorId = 'attachment-error' } = {}) {
  const view = cloneTemplate('attachment-picker-template');
  const input = view.querySelector('input');
  const trigger = view.querySelector('.attachment-trigger');
  const triggerLabel = trigger.querySelector('[data-attachment-label]');
  const defaultLabel = triggerLabel.textContent;
  const preview = view.querySelector('.attachment-preview');
  const previewLabel = preview.querySelector('[data-attachment-label]');
  const remove = view.querySelector('[data-remove-attachment]');

  view.querySelector('.field-error').id = errorId;
  input.setAttribute('aria-describedby', errorId);
  trigger.querySelector('.icon').hidden = !inlinePreview;
  container.append(view);

  function update() {
    const file = input.files[0];
    const message = validationMessage(file);
    setFieldError(input, message);
    remove.hidden = !file;
    if (inlinePreview) {
      triggerLabel.textContent = file ? attachmentLabel(file) : defaultLabel;
    } else {
      preview.hidden = !file;
      previewLabel.textContent = file ? attachmentLabel(file) : '';
    }
    return !message;
  }

  input.addEventListener('change', update);
  remove.addEventListener('click', () => {
    input.value = '';
    update();
    input.focus();
  });
  return {
    input, update,
    setBusy(busy) { input.disabled = remove.disabled = busy; },
  };
}

export function readAttachment(file) {
  if (!file) return Promise.resolve(null);

  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.addEventListener('load', () => resolve({
      name: file.name,
      size: file.size,
      dataUrl: reader.result,
    }));
    reader.addEventListener('error', () => reject(reader.error));
    reader.readAsDataURL(file);
  });
}

export function renderAttachment(attachment) {
  const link = cloneTemplate('attachment-template').firstElementChild;
  const name = attachment.fileName ?? attachment.name;
  const size = attachment.sizeBytes ?? attachment.size;
  link.querySelector('[data-attachment-label]').textContent = attachmentLabel({ name, size });
  const serverPath = /^attachments\/[0-9a-f]{32}$/.test(attachment.uri) ? '/api/' + attachment.uri : undefined;
  const href = serverPath ?? (attachment.dataUrl?.startsWith('data:') ? attachment.dataUrl : undefined);
  if (href) {
    link.classList.add('attachment-link');
    link.href = href;
    link.download = name;
  }
  return link;
}
