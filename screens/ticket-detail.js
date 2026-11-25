import { renderAttachment } from '../components/attachment.js';
import { mountDiscussion } from '../components/discussion.js';
import { reporter, software, statuses } from '../data/demo-data.js';
import { cloneTemplate, dateTimeFormat, fillTicketBadges, projectSubtitle } from '../ui.js';

const reviewMessages = {
  NEW: 'Баг зарегистрирован. Ожидает назначения команды.',
  READY_FOR_REVIEW: 'Исправление готово к проверке.',
  CLOSED: 'Проверка исправления пройдена.',
};

export function mountTicketDetail(root, ticket, showRegistration) {
  const view = cloneTemplate('ticket-detail-template');
  const article = view.querySelector('article');
  const timestamp = dateTimeFormat.format(new Date(ticket.createdAt)).replace(/ г\. в /, ', ');

  document.title = `${ticket.number} · Баг-трекер`;
  view.querySelector('h1').textContent = ticket.title;
  view.querySelector('.page-heading p').textContent =
    `${ticket.number} · ${software[ticket.softwareId]} · Создала ${reporter} · ${timestamp}`;
  fillTicketBadges(view, ticket);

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

  view.querySelector('[data-review-result]').textContent = reviewMessages[ticket.status] ?? statuses[ticket.status];
  mountDiscussion(view.querySelector('#discussion'), ticket);
  root.replaceChildren(view);
}

export function mountTicketNotFound(root, projectId) {
  const view = cloneTemplate('ticket-not-found-template');
  view.querySelector('.page-heading p').textContent = projectSubtitle(projectId);
  document.title = 'Тикет не найден · Баг-трекер';
  root.replaceChildren(view);
}
