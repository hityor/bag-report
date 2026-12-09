import { getTeamDevelopers, statuses, teams } from '../data/demo-data.js';
import { getDeveloperName } from '../data/session.js';
import { assignDeveloper, getHandoffErrors, getProblemErrors, getWorkflowActions, handoffForReview, recordReview, reportProblem } from '../data/ticket-store.js';
import { formatDeadline, today } from '../dates.js';
import { fillSelect, setFieldError } from '../ui.js';
import { mountAttachmentPicker, readAttachment, renderAttachment } from './attachment.js';

const headings = { tester: 'Проверка исправления', lead: 'Работа команды', developer: 'Назначение', viewer: 'Ход исправления' };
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
  report: { title: 'Отчёт о работе', section: 'problem', label: 'Результат работы *', submit: 'Отправить отчёт', success: 'Отчёт добавлен в обсуждение.' },
  blocker: { title: 'Сообщить о блокере', section: 'problem', label: 'Что мешает продолжить работу *', submit: 'Сообщить о блокере', success: 'Блокер добавлен в обсуждение.' },
  close: { title: 'Закрыть баг', section: 'review', submit: 'Закрыть баг', success: 'Баг закрыт. Результат сохранён в истории.', outcome: 'CLOSED' },
  rework: { title: 'Вернуть на доработку', section: 'review', submit: 'Вернуть на доработку', success: 'Баг возвращён на доработку.', outcome: 'REWORK' },
};

async function saveDemoAction(name, ticket, data, user, attachmentFile) {
  const { section, outcome } = actions[name];
  if (section === 'assign') return assignDeveloper(ticket.number, data.developerId, user);
  if (section === 'handoff') return handoffForReview(ticket.number, data, user);
  if (section === 'problem') return reportProblem(ticket.number, { ...data, outcome }, user);
  const attachment = await readAttachment(attachmentFile);
  return recordReview(ticket.number, {
    outcome, note: data.note, attachment, expectedSubmission: ticket.currentReview?.submittedAt,
  }, user);
}

export function mountTicketWorkflow(panel, initialTicket, user, onUpdate, {
  teamNameFor = id => teams[id],
  developerNameFor = getDeveloperName,
  developers = getTeamDevelopers(initialTicket.teamId),
  actionsFor = ticket => getWorkflowActions(ticket, user),
  save = (name, ticket, data, file) => saveDemoAction(name, ticket, data, user, file),
  allowAttachments = true,
  showTeam = user.role !== 'tester',
  timeZone,
} = {}) {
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
  const attachmentArea = form.querySelector('[data-review-attachment]');
  const attachmentPicker = allowAttachments ? mountAttachmentPicker(attachmentArea, {
    errorId: 'review-attachment-error',
  }) : null;
  attachmentArea.hidden = !allowAttachments;

  heading.textContent = headings[user.role];
  dialog.querySelector('[data-dialog-ticket]').textContent = `${ticket.number} · ${ticket.title}`;
  fillSelect(developerField, Object.fromEntries(Object.keys(developers).map(id => [id, developerNameFor(id)])));

  function render() {
    const { canAssign, canHandoff, canReportProblem, canReview, canReportProgress, needsAssignees } = actionsFor(ticket);
    const assignees = ticket.assignees ?? [];
    const handoff = ticket.currentReview;
    panel.querySelector('[data-team-details]').hidden = !showTeam;
    panel.querySelector('[data-workflow-team]').textContent = teamNameFor(ticket.teamId) ?? 'Не назначена';
    panel.querySelector('[data-workflow-developers]').textContent =
      assignees.map(developerNameFor).join(', ') || 'Не назначены';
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
    note.textContent = ticket.reviewNote ?? '';
    if (outcome?.outcome === ticket.status) {
      note.textContent = outcome.note;
      if (outcome.attachment) note.append(renderAttachment(outcome.attachment));
    }

    triggers.assign.hidden = !canAssign;
    triggers.assign.textContent = assignees.length ? 'Изменить исполнителя' : 'Назначить разработчика';
    triggers.handoff.hidden = !canHandoff;
    triggers.delay.hidden = triggers.fail.hidden = !canReportProblem;
    triggers.report.hidden = triggers.blocker.hidden = !canReportProgress;
    triggers.close.hidden = triggers.rework.hidden = !canReview;
    panel.querySelector('[data-handoff-prerequisite]').hidden = !needsAssignees;
  }

  for (const [name, trigger] of Object.entries(triggers)) {
    trigger.addEventListener('click', () => {
      opener = trigger;
      action = name;
      const { title, submit: submitLabel, section: actionSection, label, outcome } = actions[name];
      dialog.querySelector('h2').textContent = title;
      submit.textContent = submitLabel;
      saveError.hidden = true;
      form.reset();
      status.textContent = '';
      for (const section of sections) {
        section.hidden = section.disabled = section.dataset.workflowFields !== actionSection;
      }
      const proposedDate = form.elements.namedItem('proposedDate');
      proposedDate.disabled = proposedDate.closest('label').hidden = name !== 'delay';
      dialog.querySelector('[data-extension-hint]').hidden = name !== 'delay';
      proposedDate.min = today(timeZone);
      dialog.querySelector('[data-workflow-reason-label]').textContent = label ?? 'Причина *';
      const activeFields = form.querySelectorAll('select:enabled, textarea:enabled, input:enabled');
      for (const field of activeFields) setFieldError(field, '');
      if (name === 'assign') developerField.value = ticket.assignees?.[0] ?? '';
      if (actionSection === 'review') {
        const context = dialog.querySelector('[data-review-context]');
        context.hidden = !ticket.currentReview?.version;
        context.textContent = context.hidden ? '' : `Версия ${ticket.currentReview.version}`;
        const needsNote = outcome === 'REWORK';
        noteField.required = needsNote;
        dialog.querySelector('[data-note-label]').textContent = needsNote
          ? 'Замечания по проверке *' : 'Комментарий к проверке';
        attachmentPicker?.update();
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
    if (event.target !== attachmentPicker?.input) setFieldError(event.target, '');
  });
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (submit.disabled) return;
    saveError.hidden = true;
    const data = Object.fromEntries(new FormData(form));
    const { section, outcome, success } = actions[action];
    let errors = {};
    if (section === 'handoff') errors = getHandoffErrors(data);
    if (section === 'problem') errors = getProblemErrors({ ...data, outcome }, ticket.deadline, timeZone);
    if (section === 'assign' && !Object.hasOwn(developers, data.developerId)) {
      errors.developerId = 'Выберите разработчика команды.';
    }
    if (noteField.required && section === 'review' && !data.note.trim()) {
      errors.note = 'Опишите оставшуюся ошибку.';
    }
    const invalid = Object.entries(errors);
    for (const [name, message] of invalid) setFieldError(form.elements.namedItem(name), message);
    if (invalid.length) {
      form.elements.namedItem(invalid[0][0]).focus();
      return;
    }
    if (section === 'review' && attachmentPicker && !attachmentPicker.update()) {
      attachmentPicker.input.focus();
      return;
    }

    const activeSection = sections.find(section => !section.hidden);
    const attachmentFile = attachmentPicker?.input.files[0];
    activeSection.disabled = cancel.disabled = submit.disabled = true;
    let updated;
    try {
      updated = await save(action, ticket, data, attachmentFile);
    } catch (error) {
      saveError.textContent = error instanceof DOMException
        ? 'Не удалось сохранить изменения. Проверьте размер файла и место в браузере.'
        : error.message;
      saveError.hidden = false;
      return;
    } finally {
      activeSection.disabled = cancel.disabled = submit.disabled = false;
    }
    if (updated && dialog.isConnected) {
      dialog.close();
      if (ticket !== updated) {
        ticket = updated;
        render();
        onUpdate(updated);
      }
      status.textContent = success;
      if (opener.hidden) heading.focus({ preventScroll: true });
    }
  });

  render();
}
