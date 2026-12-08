import { getProjectTeams, teams } from '../data/demo-data.js';
import { assignTeam, getFixOrderErrors, setDeadline, setFixOrder } from '../data/ticket-store.js';
import { formatDeadline, isAllowedDeadline, today } from '../dates.js';
import { fillSelect, setFieldError } from '../ui.js';

function bindPlanDialog(dialog, trigger, { prepare, validate, save, onSaved }) {
  const form = dialog.querySelector('form');
  const fields = Array.from(form.querySelectorAll('[required]'));
  const error = form.querySelector('[data-save-error]');
  const cancel = form.querySelector('[data-dialog-cancel]');
  const submit = form.querySelector('[type="submit"]');

  trigger.addEventListener('click', () => {
    prepare(form.elements);
    for (const field of fields) setFieldError(field, '');
    error.hidden = true;
    dialog.showModal();
    fields[0].focus();
  });

  cancel.addEventListener('click', () => dialog.close());
  dialog.addEventListener('cancel', event => {
    if (submit.disabled) event.preventDefault();
  });
  for (const field of fields) field.addEventListener('input', () => setFieldError(field, ''));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (submit.disabled) return;
    error.hidden = true;

    const data = Object.fromEntries(new FormData(form));
    const errors = validate(data);
    for (const field of fields) setFieldError(field, errors[field.name] ?? '');
    const invalid = fields.find(field => errors[field.name]);
    if (invalid) {
      invalid.focus();
      return;
    }

    for (const field of fields) field.disabled = true;
    cancel.disabled = submit.disabled = true;
    let updated;
    try {
      updated = await save(data);
    } catch (cause) {
      error.textContent = cause instanceof DOMException ? 'Не удалось сохранить изменения. Попробуйте ещё раз.' : cause.message;
      error.hidden = false;
      return;
    } finally {
      for (const field of fields) field.disabled = false;
      cancel.disabled = submit.disabled = false;
    }

    if (dialog.isConnected) {
      dialog.close();
      onSaved(updated);
    }
  });
}

export function mountTicketPlan(panel, initialTicket, user, onUpdate) {
  let ticket = initialTicket;
  const projectTeams = getProjectTeams(ticket.softwareId);
  const teamName = panel.querySelector('[data-plan-team]');
  const deadlineValue = panel.querySelector('[data-plan-deadline]');
  const editTeam = panel.querySelector('[data-edit-team]');
  const editDeadline = panel.querySelector('[data-edit-deadline]');
  const editOrder = panel.querySelector('[data-edit-order]');
  const status = panel.querySelector('[data-plan-status]');

  function updatePlan() {
    const closed = ticket.status === 'CLOSED';
    teamName.textContent = teams[ticket.teamId] ?? 'Не назначена';
    deadlineValue.textContent = formatDeadline(ticket.deadline);
    editTeam.textContent = ticket.teamId ? 'Изменить команду' : 'Назначить команду';
    editDeadline.textContent = ticket.deadline ? 'Изменить дедлайн' : 'Установить дедлайн';
    editOrder.textContent = ticket.fixOrder ? 'Изменить порядок' : 'Задать порядок';
    editTeam.hidden = editDeadline.hidden = editOrder.hidden = closed;
  }

  function applyUpdate(updated, message) {
    ticket = updated;
    updatePlan();
    onUpdate(updated);
    status.textContent = message;
  }

  const teamDialog = panel.querySelector('[data-team-dialog]');
  const deadlineDialog = panel.querySelector('[data-deadline-dialog]');
  const dialogTicket = `${ticket.number} · ${ticket.title}`;
  for (const label of panel.querySelectorAll('[data-dialog-ticket]')) label.textContent = dialogTicket;

  const noTeams = Object.keys(projectTeams).length === 0;
  editTeam.disabled = noTeams;
  panel.querySelector('[data-no-teams]').hidden = !noTeams || ticket.status === 'CLOSED';

  const teamField = teamDialog.querySelector('select');
  const warning = teamDialog.querySelector('[data-team-change]');
  fillSelect(teamField, projectTeams);
  teamField.addEventListener('change', () => {
    warning.hidden = !ticket.teamId || !teamField.value || teamField.value === ticket.teamId;
  });
  bindPlanDialog(teamDialog, editTeam, {
    prepare(fields) {
      teamDialog.querySelector('h2').textContent = ticket.teamId ? 'Смена ответственной команды' : 'Назначение команды';
      fields.teamId.value = ticket.teamId ?? '';
      warning.hidden = true;
      status.textContent = '';
    },
    validate: ({ teamId }) => Object.hasOwn(projectTeams, teamId) ? {} : { teamId: 'Выберите команду проекта.' },
    save: ({ teamId }) => assignTeam(ticket.number, teamId, user.name),
    onSaved(updated) {
      const message = ticket.teamId === updated.teamId
        ? 'Команда уже назначена.'
        : `Команда ${teams[updated.teamId]} назначена.`;
      applyUpdate(updated, message);
    },
  });

  bindPlanDialog(deadlineDialog, editDeadline, {
    prepare(fields) {
      deadlineDialog.querySelector('[data-current-deadline]').textContent = formatDeadline(ticket.deadline);
      fields.deadline.min = today();
      fields.deadline.value = ticket.deadline ?? '';
      status.textContent = '';
    },
    validate: ({ deadline }) => isAllowedDeadline(deadline) ? {} : { deadline: 'Укажите сегодняшнюю или более позднюю дату.' },
    save: ({ deadline }) => setDeadline(ticket.number, deadline, user.name),
    onSaved(updated) {
      applyUpdate(updated, 'Дедлайн сохранён.');
    },
  });

  bindPlanDialog(panel.querySelector('[data-order-dialog]'), editOrder, {
    prepare(fields) {
      fields.rank.value = ticket.fixOrder?.rank ?? '';
      fields.reason.value = ticket.fixOrder?.reason ?? '';
      status.textContent = '';
    },
    validate: ({ rank, reason }) => getFixOrderErrors({ rank: Number(rank), reason }),
    save: ({ rank, reason }) => setFixOrder(ticket.number, { rank: Number(rank), reason }, user),
    onSaved: updated => applyUpdate(updated, 'Очерёдность исправления сохранена.'),
  });

  updatePlan();
}
