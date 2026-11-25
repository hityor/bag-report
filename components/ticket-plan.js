import { getProjectTeams, teams } from '../data/demo-data.js';
import { assignTeam, setDeadline } from '../data/ticket-store.js';
import { formatDeadline, isAllowedDeadline, today } from '../dates.js';
import { fillSelect, setFieldError } from '../ui.js';

function bindPlanDialog(dialog, trigger, { prepare, validate, save, onSaved }) {
  const form = dialog.querySelector('form');
  const field = form.querySelector('[required]');
  const error = form.querySelector('[data-save-error]');
  const cancel = form.querySelector('[data-dialog-cancel]');
  const submit = form.querySelector('[type="submit"]');

  trigger.addEventListener('click', () => {
    prepare(field);
    setFieldError(field, '');
    error.hidden = true;
    dialog.showModal();
    field.focus();
  });

  cancel.addEventListener('click', () => dialog.close());
  dialog.addEventListener('cancel', event => {
    if (submit.disabled) event.preventDefault();
  });
  field.addEventListener('input', () => setFieldError(field, ''));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (submit.disabled) return;
    error.hidden = true;

    const message = validate(field.value);
    setFieldError(field, message);
    if (message) {
      field.focus();
      return;
    }

    const value = field.value;
    field.disabled = cancel.disabled = submit.disabled = true;
    let updated;
    try {
      updated = await save(value);
    } catch {
      error.textContent = 'Не удалось сохранить изменения. Попробуйте ещё раз.';
      error.hidden = false;
      return;
    } finally {
      field.disabled = cancel.disabled = submit.disabled = false;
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
  const status = panel.querySelector('[data-plan-status]');

  function updatePlan() {
    const closed = ticket.status === 'CLOSED';
    teamName.textContent = teams[ticket.teamId] ?? 'Не назначена';
    deadlineValue.textContent = formatDeadline(ticket.deadline);
    editTeam.textContent = ticket.teamId ? 'Изменить команду' : 'Назначить команду';
    editDeadline.textContent = ticket.deadline ? 'Изменить дедлайн' : 'Установить дедлайн';
    editTeam.hidden = editDeadline.hidden = closed;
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
  teamDialog.querySelector('[data-dialog-ticket]').textContent = dialogTicket;
  deadlineDialog.querySelector('[data-dialog-ticket]').textContent = dialogTicket;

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
    prepare(field) {
      teamDialog.querySelector('h2').textContent = ticket.teamId ? 'Смена ответственной команды' : 'Назначение команды';
      field.value = ticket.teamId ?? '';
      warning.hidden = true;
      status.textContent = '';
    },
    validate: value => Object.hasOwn(projectTeams, value) ? '' : 'Выберите команду проекта.',
    save: value => assignTeam(ticket.number, value, user.name),
    onSaved(updated) {
      const message = ticket.teamId === updated.teamId
        ? 'Команда уже назначена.'
        : `Команда ${teams[updated.teamId]} назначена.`;
      applyUpdate(updated, message);
    },
  });

  bindPlanDialog(deadlineDialog, editDeadline, {
    prepare(field) {
      deadlineDialog.querySelector('[data-current-deadline]').textContent = formatDeadline(ticket.deadline);
      field.min = today();
      field.value = ticket.deadline ?? '';
      status.textContent = '';
    },
    validate: value => isAllowedDeadline(value) ? '' : 'Укажите сегодняшнюю или более позднюю дату.',
    save: value => setDeadline(ticket.number, value, user.name),
    onSaved(updated) {
      applyUpdate(updated, 'Дедлайн сохранён.');
    },
  });

  updatePlan();
}
