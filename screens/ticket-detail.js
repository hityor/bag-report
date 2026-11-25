import { renderAttachment } from '../components/attachment.js';
import { mountDiscussion } from '../components/discussion.js';
import { renderTicketHistory } from '../components/ticket-history.js';
import { mountTicketPlan } from '../components/ticket-plan.js';
import { reporter, software, statuses } from '../data/demo-data.js';
import { cloneTemplate, dateTimeFormat, fillTicketBadges, projectSubtitle } from '../ui.js';

const reviewMessages = {
  NEW: 'Баг зарегистрирован. Ожидает назначения команды.',
  TEAM_ASSIGNED: 'Команда назначена. Тикет ожидает начала работы.',
  READY_FOR_REVIEW: 'Исправление готово к проверке.',
  CLOSED: 'Проверка исправления пройдена.',
};

export function mountTicketDetail(root, ticket, { user, showRegistration }) {
  const view = cloneTemplate('ticket-detail-template');
  const article = view.querySelector('article');
  const timestamp = dateTimeFormat.format(new Date(ticket.createdAt)).replace(/ г\. в /, ', ');

  document.title = `${ticket.number} · Баг-трекер`;
  view.querySelector('h1').textContent = ticket.title;
  view.querySelector('.page-heading p').textContent =
    `${ticket.number} · ${software[ticket.softwareId]} · Создала ${reporter} · ${timestamp}`;

  if (showRegistration) {
    view.querySelector('[data-registration]').textContent = `Баг-репорт ${ticket.number} создан.`;
    view.querySelector('.success').hidden = false;
  }

  article.querySelector('[data-description]').textContent = ticket.description;
  article.querySelector('[data-expected-result]').textContent = ticket.expectedResult;
  article.querySelector('[data-actual-result]').textContent = ticket.actualResult;
  const steps = ticket.reproductionSteps.map(step => {
    const item = document.createElement('li');
    item.textContent = step;
    return item;
  });
  article.querySelector('ol').append(...steps);
  if (ticket.attachment) article.append(renderAttachment(ticket.attachment));

  const badges = view.querySelector('.ticket-badges');
  const review = view.querySelector('.review');
  const historyPanel = view.querySelector('[data-discussion-history]');
  const plan = view.querySelector('.ticket-plan');

  function updateTicketSummary(updated) {
    fillTicketBadges(badges, updated);
    review.querySelector('[data-review-result]').textContent = reviewMessages[updated.status] ?? statuses[updated.status];
    renderTicketHistory(historyPanel, updated);
  }

  updateTicketSummary(ticket);
  mountDiscussion(view.querySelector('#discussion'), ticket, user);
  if (user.role === 'manager') {
    review.hidden = true;
    plan.hidden = false;
    mountTicketPlan(plan, ticket, user, updateTicketSummary);
  }
  root.replaceChildren(view);
}

export function mountTicketNotFound(root, projectId) {
  const view = cloneTemplate('ticket-not-found-template');
  view.querySelector('.page-heading p').textContent = projectSubtitle(projectId);
  document.title = 'Тикет не найден · Баг-трекер';
  root.replaceChildren(view);
}
