import { reporter } from '../data/demo-data.js';
import { getUser } from '../data/session.js';
import { addComment, commentRecipients, getTicket, listComments } from '../data/ticket-store.js';
import { cloneTemplate } from '../ui.js';
import { mountAttachmentPicker, readAttachment, renderAttachment } from './attachment.js';

const timeFormat = new Intl.DateTimeFormat('ru-RU', {
  hour: '2-digit', minute: '2-digit', timeZone: 'Asia/Krasnoyarsk',
});

function renderComment(comment, userId, onReply) {
  const item = cloneTemplate('comment-template').firstElementChild;
  item.id = 'comment-' + comment.id;
  const time = timeFormat.format(new Date(comment.createdAt));
  const author = comment.recipientName ? comment.authorName + ' → ' + comment.recipientName : comment.authorName;
  item.querySelector('.comment-meta').textContent = [author, comment.authorRole, time].filter(Boolean).join(' · ');
  item.querySelector('.multiline').textContent = comment.text;
  if (comment.attachment) item.append(renderAttachment(comment.attachment));
  for (const file of comment.attachments ?? []) {
    const name = document.createElement('p');
    name.className = 'plan-caption';
    name.textContent = file.fileName;
    item.append(name);
  }
  if (comment.authorId && comment.authorId !== userId) {
    const reply = item.querySelector('[data-reply]');
    reply.hidden = false;
    reply.addEventListener('click', () => onReply(comment));
  }
  return item;
}

function discussionForm(panel, userId, { save, allowAttachments, noRecipient }) {
  const commentsPanel = panel.querySelector('[data-discussion-comments]');
  const historyPanel = panel.querySelector('[data-discussion-history]');
  const tabs = panel.querySelectorAll('[data-panel]');
  const comments = commentsPanel.querySelector('.comments');
  const form = commentsPanel.querySelector('form');
  const input = form.elements.namedItem('comment');
  const recipient = form.elements.namedItem('recipientId');
  const recipientField = recipient.closest('label');
  const replyContext = form.querySelector('.comment-reply');
  const button = form.querySelector('[type="submit"]');
  const formError = form.querySelector('.form-error');
  const attachmentArea = form.querySelector('.comment-attachment');
  const attachmentPicker = allowAttachments ? mountAttachmentPicker(attachmentArea) : null;
  attachmentArea.hidden = !allowAttachments;
  let replyToId;

  function render(items) {
    comments.replaceChildren(...items.map(comment => renderComment(comment, userId, startReply)));
  }

  function setRecipients(options) {
    const selected = recipient.value;
    recipient.replaceChildren(new Option(noRecipient ?? 'Без уведомления', ''), ...options);
    if (options.some(option => option.value === selected)) recipient.value = selected;
    recipientField.hidden = Boolean(replyToId) || recipient.options.length === 1;
  }

  function startReply(comment) {
    if (button.disabled) return;
    replyToId = comment.id;
    replyContext.querySelector('[data-reply-to]').textContent = 'Ответ на комментарий: ' + comment.authorName;
    replyContext.hidden = false;
    recipientField.hidden = true;
    input.focus();
  }

  function clearReply() {
    replyToId = undefined;
    replyContext.hidden = true;
    recipientField.hidden = recipient.options.length === 1;
  }

  form.querySelector('[data-cancel-reply]').addEventListener('click', () => {
    if (button.disabled) return;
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
    if (button.disabled || form.hidden) return;
    formError.hidden = true;

    const text = input.value.trim();
    if (!text) {
      input.setCustomValidity('Введите комментарий.');
      input.reportValidity();
      return;
    }
    if (attachmentPicker && !attachmentPicker.update()) {
      attachmentPicker.input.focus();
      return;
    }

    button.disabled = true;
    input.readOnly = true;
    recipient.disabled = true;
    const draft = { text, recipientId: replyToId ? undefined : recipient.value, replyToId };
    try {
      const attachment = attachmentPicker ? await readAttachment(attachmentPicker.input.files[0]) : undefined;
      const items = await save({ ...draft, attachment });
      if (!form.isConnected) return;
      render(items);
      form.reset();
      clearReply();
      attachmentPicker?.update();
      if (!commentsPanel.hidden) input.focus();
    } catch (error) {
      formError.textContent = allowAttachments && error instanceof DOMException
        ? 'Не удалось сохранить комментарий. Проверьте размер файла и место в браузере.' : error.message;
      formError.hidden = false;
    } finally {
      button.disabled = false;
      input.readOnly = false;
      recipient.disabled = false;
    }
  });

  return { form, render, setRecipients };
}

export function mountDiscussion(panel, ticket, user) {
  const readComments = () => listComments(ticket).map(comment => ({
    ...comment,
    authorName: comment.authorName ?? reporter,
    authorRole: comment.authorRole ?? 'тестировщик',
    recipientName: getUser(comment.recipientId)?.name,
  }));
  const { render, setRecipients } = discussionForm(panel, user.accountId, {
    allowAttachments: true,
    save(draft) {
      try {
        addComment(ticket.number, draft, user);
      } catch (error) {
        updateRecipients(getTicket(ticket.number) ?? ticket);
        throw error;
      }
      return readComments();
    },
  });

  function updateRecipients(updated) {
    setRecipients(commentRecipients(updated, user).map(id => {
      const person = getUser(id);
      return new Option(person.name + ' · ' + person.roleLabel, id);
    }));
  }

  render(readComments());
  return updateRecipients;
}

export function mountServerDiscussion(panel, ticket, user, request, people, highlight) {
  const path = '/tickets/' + encodeURIComponent(ticket.id) + '/comments';
  const loading = panel.querySelector('[data-comments-status]');
  const error = panel.querySelector('[data-comments-error]');
  const retry = panel.querySelector('[data-comments-retry]');
  let members;
  let comments = new Map();

  function present() {
    const names = new Map(members);
    const items = [...comments.values()];
    for (const { author } of items) names.set(author.id, author.firstName + ' ' + author.lastName);
    return items.map(comment => ({
      ...comment,
      authorId: comment.author.id,
      authorName: names.get(comment.author.id),
      recipientName: names.get(comment.recipientId),
      text: comment.body,
    }));
  }

  const { form, render, setRecipients } = discussionForm(panel, user.employeeId, {
    noRecipient: 'Без адресата',
    async save({ text, recipientId, replyToId }) {
      const comment = await request(path, {
        method: 'POST', body: { body: text, recipientId: recipientId || null, replyToId },
      });
      comments.set(comment.id, comment);
      return present();
    },
  });
  panel.querySelector('[data-recipient-label]').textContent = 'Кому';
  function updatePeople(updated) {
    members = new Map(updated.map(person => [person.id, person.firstName + ' ' + person.lastName]));
    setRecipients([...members].filter(([id]) => id !== user.employeeId).map(([id, name]) => new Option(name, id)));
    if (comments.size) render(present());
  }

  async function load() {
    form.hidden = retry.hidden = true;
    loading.textContent = 'Загрузка комментариев…';
    error.textContent = '';
    try {
      const loaded = await request(path);
      if (!panel.isConnected) return;
      comments = new Map([...loaded.map(comment => [comment.id, comment]), ...comments]);
      render(present());
      form.hidden = false;
      highlight();
    } catch (cause) {
      if (!panel.isConnected || cause.status === 401) return;
      error.textContent = cause.status === 403 ? 'Обсуждение доступно участникам тикета.' : cause.message;
      retry.hidden = cause.status === 403;
    } finally {
      loading.textContent = '';
    }
  }

  updatePeople(people);
  retry.addEventListener('click', load);
  load();
  return {
    updatePeople,
    appendComment(comment) {
      comments.set(comment.id, comment);
      render(present());
    },
  };
}
