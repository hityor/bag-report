import { getTeamDevelopers, statuses, teams } from '../data/demo-data.js';
import { getDeveloperName } from '../data/session.js';
import { assignDeveloper, getHandoffErrors, getProblemErrors, getWorkflowActions, handoffForReview, recordReview, reportProblem } from '../data/ticket-store.js';
import { formatDeadline, today } from '../dates.js';
import { fillSelect, setFieldError } from '../ui.js';
import { mountAttachmentPicker, readAttachment, renderAttachment } from './attachment.js';

const headings = { tester: 'Проверка исправления', lead: 'Работа команды', developer: 'Назначение' };
const resultMessages = {
  NEW: 'Баг зарегистрирован. Ожидает назначения команды.',
  TEAM_ASSIGNED: 'Команда назначена. Тикет ожидает начала работы.',
  READY_FOR_REVIEW: 'Исправление готово к проверке.',
  REWORK: 'Тикет возвращён на доработку.',
  CLOSED: 'Проверка исправления пройдена.',
};
const actions = {
  assign: { title: 'Назначение разработчика', section: 'assign', submit: 'Сохранить исполнителя', success: 'Исполнитель сохранён.' },
  handoff: { title: 'Передача на проверку', section: 'handoff', submit: 'Передать на проверку', success: 'Исправление передано на проверку.' },
  delay: { title: 'Сообщить о задержке', section: 'problem', submit: 'Сохранить задержку', success: 'Задержка и предложенный срок сохранены.', outcome: 'DELAYED' },
  fail: { title: 'Не удалось исправить', section: 'problem', submit: 'Сохранить результат', success: 'Причина неудачного исправления сохранена.', outcome: 'FAILED' },
  close: { title: 'Закрыть баг', section: 'review', submit: 'Закрыть баг', success: 'Баг закрыт. Результат сохранён в истории.', outcome: 'CLOSED' },
  rework: { title: 'Вернуть на доработку', section: 'review', submit: 'Вернуть на доработку', success: 'Баг возвращён на доработку.', outcome: 'REWORK' },
};

export function mountTicketWorkflow(panel, initialTicket, user, onUpdate) {
  let ticket = initialTicket;
  let action;
  let opener;
  const heading = panel.querySelector('h2');
  const triggers = Object.fromEntries(Array.from(panel.querySelectorAll('[data-workflow-action]'), button => [
    button.dataset.workflowAction, button,
  ]));
  const dialog = panel.querySelector('[data-workflow-dialog]');
  const form = dialog.querySelector('form');
  const sections = Array.from(form.querySelectorAll('fieldset'));
  const submit = form.querySelector('[type="submit"]');
  const cancel = form.querySelector('[data-dialog-cancel]');
  const saveError = form.querySelector('[data-save-error]');
  const status = panel.querySelector('[data-workflow-status]');
  const developerField = form.elements.namedItem('developerId');
  const noteField = form.elements.namedItem('note');
  const teamDevelopers = getTeamDevelopers(ticket.teamId);
  const attachmentPicker = mountAttachmentPicker(form.querySelector('[data-review-attachment]'), {
    errorId: 'review-attachment-error',
  });

  heading.textContent = headings[user.role];
  dialog.querySelector('[data-dialog-ticket]').textContent = `${ticket.number} · ${ticket.title}`;
  fillSelect(developerField, Object.fromEntries(Object.keys(teamDevelopers).map(id => [id, getDeveloperName(id)])));

  function render() {
    const { canAssign, canHandoff, canReportProblem, canReview } = getWorkflowActions(ticket, user);
    const assignees = ticket.assignees ?? [];
    const handoff = ticket.currentReview;
    panel.querySelector('[data-team-details]').hidden = user.role === 'tester';
    panel.querySelector('[data-workflow-team]').textContent = teams[ticket.teamId] ?? 'Не назначена';
    panel.querySelector('[data-workflow-developers]').textContent =
      assignees.map(getDeveloperName).join(', ') || 'Не назначены';
    panel.querySelector('[data-workflow-deadline]').textContent = formatDeadline(ticket.deadline);
    panel.querySelector('[data-handoff-details]').hidden = !handoff;
    panel.querySelector('[data-review-version]').textContent = handoff?.version ?? '';
    panel.querySelector('[data-review-summary]').textContent = handoff?.summary ?? '';
    const links = (handoff?.links ?? []).map(url => {
      const link = document.createElement('a');
      link.href = url;
      link.textContent = url;
      link.target = '_blank';
      link.rel = 'noopener noreferrer';
      return link;
    });
    panel.querySelector('[data-review-links-item]').hidden = !links.length;
    panel.querySelector('[data-review-links]').replaceChildren(...links);

    panel.querySelector('[data-result-details]').hidden = Boolean(handoff && ticket.status === 'READY_FOR_REVIEW');
    panel.querySelector('[data-review-instructions]').hidden = !canReview || !handoff;
    panel.querySelector('[data-review-result]').textContent = resultMessages[ticket.status] ?? statuses[ticket.status];
    const outcome = ticket.history?.findLast(event => event.type === 'REVIEW_RECORDED');
    const note = panel.querySelector('[data-review-note]');
    note.replaceChildren();
    if (outcome?.outcome === ticket.status) {
      note.textContent = outcome.note;
      if (outcome.attachment) note.append(renderAttachment(outcome.attachment));
    }

    triggers.assign.hidden = !canAssign;
    triggers.assign.textContent = assignees.length ? 'Изменить исполнителя' : 'Назначить разработчика';
    triggers.handoff.hidden = !canHandoff;
    triggers.delay.hidden = triggers.fail.hidden = !canReportProblem;
    triggers.close.hidden = triggers.rework.hidden = !canReview;
  }

  for (const [name, trigger] of Object.entries(triggers)) {
    trigger.addEventListener('click', () => {
      opener = trigger;
      action = actions[name];
      dialog.querySelector('h2').textContent = action.title;
      submit.textContent = action.submit;
      saveError.hidden = true;
      form.reset();
      status.textContent = '';
      for (const section of sections) {
        section.hidden = section.disabled = section.dataset.workflowFields !== action.section;
      }
      const proposedDate = form.elements.namedItem('proposedDate');
      proposedDate.disabled = proposedDate.closest('label').hidden = name !== 'delay';
      dialog.querySelector('[data-extension-hint]').hidden = name !== 'delay';
      proposedDate.min = today();
      const activeFields = form.querySelectorAll('select:enabled, textarea:enabled, input:enabled');
      for (const field of activeFields) setFieldError(field, '');
      if (name === 'assign') developerField.value = ticket.assignees?.[0] ?? '';
      if (action.section === 'review') {
        const context = dialog.querySelector('[data-review-context]');
        context.hidden = !ticket.currentReview?.version;
        context.textContent = context.hidden ? '' : `Версия ${ticket.currentReview.version}`;
        const needsNote = action.outcome === 'REWORK';
        noteField.required = needsNote;
        dialog.querySelector('[data-note-label]').textContent = needsNote
          ? 'Замечания по проверке *' : 'Комментарий к проверке';
        attachmentPicker.update();
      }
      dialog.showModal();
      activeFields[0].focus();
    });
  }

  cancel.addEventListener('click', () => dialog.close());
  dialog.addEventListener('cancel', event => {
    if (submit.disabled) event.preventDefault();
  });
  form.addEventListener('input', event => {
    if (event.target !== attachmentPicker.input) setFieldError(event.target, '');
  });
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (submit.disabled) return;
    saveError.hidden = true;
    const data = Object.fromEntries(new FormData(form));
    let errors = {};
    if (action.section === 'handoff') errors = getHandoffErrors(data);
    if (action.section === 'problem') errors = getProblemErrors({ ...data, outcome: action.outcome }, ticket.deadline);
    if (action.section === 'assign' && !Object.hasOwn(teamDevelopers, data.developerId)) {
      errors.developerId = 'Выберите разработчика команды.';
    }
    if (noteField.required && action.section === 'review' && !data.note.trim()) {
      errors.note = 'Опишите оставшуюся ошибку.';
    }
    const invalid = Object.entries(errors);
    for (const [name, message] of invalid) setFieldError(form.elements.namedItem(name), message);
    if (invalid.length) {
      form.elements.namedItem(invalid[0][0]).focus();
      return;
    }
    if (action.section === 'review' && !attachmentPicker.update()) {
      attachmentPicker.input.focus();
      return;
    }

    const activeSection = sections.find(section => !section.hidden);
    const attachmentFile = attachmentPicker.input.files[0];
    activeSection.disabled = cancel.disabled = submit.disabled = true;
    let updated;
    try {
      if (action.section === 'assign') updated = assignDeveloper(ticket.number, data.developerId, user);
      else if (action.section === 'handoff') updated = handoffForReview(ticket.number, data, user);
      else if (action.section === 'problem') updated = reportProblem(ticket.number, { ...data, outcome: action.outcome }, user);
      else {
        const attachment = await readAttachment(attachmentFile);
        updated = recordReview(ticket.number, {
          outcome: action.outcome, note: data.note, attachment, expectedSubmission: ticket.currentReview?.submittedAt,
        }, user);
      }
    } catch (error) {
      saveError.textContent = error instanceof DOMException
        ? 'Не удалось сохранить изменения. Проверьте размер файла и место в браузере.'
        : error.message;
      saveError.hidden = false;
      return;
    } finally {
      activeSection.disabled = cancel.disabled = submit.disabled = false;
    }
    if (dialog.isConnected) {
      dialog.close();
      ticket = updated;
      render();
      onUpdate(updated);
      status.textContent = action.success;
      if (opener.hidden) heading.focus({ preventScroll: true });
    }
  });

  render();
}
