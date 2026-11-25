import { reporter } from '../data/demo-data.js';
import { addComment, listComments } from '../data/ticket-store.js';
import { cloneTemplate, dateTimeFormat } from '../ui.js';
import { mountAttachmentPicker, readAttachment, renderAttachment } from './attachment.js';

const timeFormat = new Intl.DateTimeFormat('ru-RU', {
  hour: '2-digit', minute: '2-digit', timeZone: 'Asia/Krasnoyarsk',
});

function renderComment(comment) {
  const item = cloneTemplate('comment-template').firstElementChild;
  const time = timeFormat.format(new Date(comment.createdAt));
  item.querySelector('.comment-meta').textContent = `${reporter} · тестировщик · ${time}`;
  item.querySelector('.multiline').textContent = comment.text;
  if (comment.attachment) item.append(renderAttachment(comment.attachment));
  return item;
}

export function mountDiscussion(panel, ticket) {
  const commentsPanel = panel.querySelector('[data-discussion-comments]');
  const historyPanel = panel.querySelector('[data-discussion-history]');
  const tabs = panel.querySelectorAll('[data-panel]');
  const comments = commentsPanel.querySelector('.comments');
  const form = commentsPanel.querySelector('form');
  const input = form.elements.namedItem('comment');
  const button = form.querySelector('[type="submit"]');
  const formError = form.querySelector('.form-error');
  const attachmentPicker = mountAttachmentPicker(form.querySelector('.comment-attachment'));

  function updateComments() {
    const items = [...(ticket.comments ?? []), ...listComments(ticket.number)];
    comments.replaceChildren(...items.map(renderComment));
  }

  historyPanel.querySelector('.comment-meta').textContent = dateTimeFormat.format(new Date(ticket.createdAt));
  historyPanel.querySelector('[data-history-entry]').textContent = `Создан баг-репорт · ${reporter}`;
  for (const tab of tabs) {
    tab.addEventListener('click', () => {
      const showComments = tab.dataset.panel === 'comments';
      commentsPanel.hidden = !showComments;
      historyPanel.hidden = showComments;
      for (const item of tabs) item.setAttribute('aria-pressed', String(item === tab));
    });
  }

  input.addEventListener('input', () => input.setCustomValidity(''));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (button.disabled) return;
    formError.hidden = true;

    const text = input.value.trim();
    if (!text) {
      input.setCustomValidity('Введите комментарий.');
      input.reportValidity();
      return;
    }
    if (!attachmentPicker.update()) {
      attachmentPicker.input.focus();
      return;
    }

    button.disabled = true;
    try {
      const attachment = await readAttachment(attachmentPicker.input.files[0]);
      addComment(ticket.number, { text, attachment, createdAt: new Date().toISOString() });
    } catch {
      formError.textContent = 'Не удалось сохранить комментарий. Проверьте размер файла и место в браузере.';
      formError.hidden = false;
      return;
    } finally {
      button.disabled = false;
    }

    if (form.isConnected) {
      updateComments();
      form.reset();
      attachmentPicker.update();
      if (!commentsPanel.hidden) input.focus();
    }
  });

  updateComments();
}
