import { reporter } from '../data/demo-data.js';
import { getUser } from '../data/session.js';
import { addComment, commentRecipients, getTicket, listComments } from '../data/ticket-store.js';
import { cloneTemplate } from '../ui.js';
import { mountAttachmentPicker, readAttachment, renderAttachment } from './attachment.js';

const timeFormat = new Intl.DateTimeFormat('ru-RU', {
  hour: '2-digit', minute: '2-digit', timeZone: 'Asia/Krasnoyarsk',
});

function renderComment(comment, user, onReply) {
  const item = cloneTemplate('comment-template').firstElementChild;
  item.id = 'comment-' + comment.id;
  const time = timeFormat.format(new Date(comment.createdAt));
  const name = comment.authorName ?? reporter;
  const role = comment.authorRole ?? 'тестировщик';
  const recipient = getUser(comment.recipientId);
  const address = recipient ? ` → ${recipient.name}` : '';
  item.querySelector('.comment-meta').textContent = `${name}${address} · ${role} · ${time}`;
  item.querySelector('.multiline').textContent = comment.text;
  if (comment.attachment) item.append(renderAttachment(comment.attachment));
  if (comment.authorId && comment.authorId !== user.accountId) {
    const reply = item.querySelector('[data-reply]');
    reply.hidden = false;
    reply.addEventListener('click', () => onReply(comment));
  }
  return item;
}

export function mountDiscussion(panel, ticket, user) {
  const commentsPanel = panel.querySelector('[data-discussion-comments]');
  const historyPanel = panel.querySelector('[data-discussion-history]');
  const tabs = panel.querySelectorAll('[data-panel]');
  const comments = commentsPanel.querySelector('.comments');
  const form = commentsPanel.querySelector('form');
  const input = form.elements.namedItem('comment');
  const recipient = form.elements.namedItem('recipientId');
  const replyContext = form.querySelector('.comment-reply');
  let replyToId;
  const button = form.querySelector('[type="submit"]');
  const formError = form.querySelector('.form-error');
  const attachmentPicker = mountAttachmentPicker(form.querySelector('.comment-attachment'));

  function updateComments() {
    const items = listComments(ticket);
    comments.replaceChildren(...items.map(comment => renderComment(comment, user, startReply)));
  }

  function updateRecipients(updated) {
    const selected = recipient.value;
    const options = commentRecipients(updated, user).map(id => {
      const person = getUser(id);
      return new Option(`${person.name} · ${person.roleLabel}`, id);
    });
    recipient.replaceChildren(new Option('Без уведомления', ''), ...options);
    if (options.some(option => option.value === selected)) recipient.value = selected;
  }

  function startReply(comment) {
    replyToId = comment.id;
    replyContext.querySelector('[data-reply-to]').textContent = 'Ответ на комментарий: ' + getUser(comment.authorId).name;
    replyContext.hidden = false;
    recipient.closest('label').hidden = true;
    input.focus();
  }

  function clearReply() {
    replyToId = undefined;
    replyContext.hidden = true;
    recipient.closest('label').hidden = false;
  }
  form.querySelector('[data-cancel-reply]').addEventListener('click', () => {
    clearReply();
    input.focus();
  });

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
    const draft = { text, recipientId: recipient.value, replyToId };
    try {
      const attachment = await readAttachment(attachmentPicker.input.files[0]);
      addComment(ticket.number, { ...draft, attachment }, user);
    } catch (error) {
      updateRecipients(getTicket(ticket.number) ?? ticket);
      formError.textContent = error instanceof DOMException
        ? 'Не удалось сохранить комментарий. Проверьте размер файла и место в браузере.' : error.message;
      formError.hidden = false;
      return;
    } finally {
      button.disabled = false;
    }

    if (form.isConnected) {
      updateComments();
      form.reset();
      clearReply();
      attachmentPicker.update();
      if (!commentsPanel.hidden) input.focus();
    }
  });

  updateComments();
  return updateRecipients;
}
