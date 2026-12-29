import { renderAttachment } from '../components/attachment.js';
import { mountDiscussion } from '../components/discussion.js';
import { renderTicketHistory } from '../components/ticket-history.js';
import { mountTicketPlan } from '../components/ticket-plan.js';
import { mountTicketWorkflow } from '../components/ticket-workflow.js';
import { reporter } from '../data/demo-data.js';
import { projectOptions } from '../data/project-store.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, dateTimeFormat, fillTicketBadges, projectSubtitle } from '../ui.js';

export function ticketDetailView(ticket, projectName, author, showRegistration) {
  const view = cloneTemplate('ticket-detail-template');
  const article = view.querySelector('article');
  const timestamp = dateTimeFormat.format(new Date(ticket.createdAt)).replace(/ г\. в /, ', ');

  document.title = `${ticket.number} · Баг-трекер`;
  view.querySelector('h1').textContent = ticket.title;
  view.querySelector('.page-heading p').textContent =
    `${ticket.number} · ${projectName} · Автор: ${author} · ${timestamp}`;

  if (showRegistration) {
    view.querySelector('[data-registration]').textContent = `Баг-репорт ${ticket.number} создан.`;
    view.querySelector('.success').hidden = false;
  }

  article.querySelector('[data-description]').textContent = ticket.description;
  article.querySelector('[data-expected-result]').textContent = ticket.expectedResult;
  article.querySelector('[data-actual-result]').textContent = ticket.actualResult;
  const steps = ticket.reproductionSteps.map(step => {
    const item = document.createElement('li');
    // The ordered list already numbers each step, including older reports.
    item.textContent = step.replace(/^\s*\d+[.)]\s+(?=\S)/, '');
    return item;
  });
  article.querySelector('ol').append(...steps);
  if (ticket.attachment) article.append(renderAttachment(ticket.attachment));

  fillTicketBadges(view.querySelector('.ticket-badges'), ticket);
  return view;
}

export function mountTicketDetail(root, ticket, { user, showRegistration, target }) {
  const view = ticketDetailView(ticket, projectOptions()[ticket.softwareId], ticket.reporterName ?? reporter, showRegistration);
  const badges = view.querySelector('.ticket-badges');
  const workflow = view.querySelector('.ticket-workflow');
  const historyPanel = view.querySelector('[data-discussion-history]');
  const plan = view.querySelector('.ticket-plan');
  const problemPanel = view.querySelector('[data-problem-report]');
  const updateRecipients = mountDiscussion(view.querySelector('#discussion'), ticket, user);

  function updateTicketSummary(updated) {
    fillTicketBadges(badges, updated);
    const order = updated.fixOrder;
    workflow.querySelector('[data-order-details]').hidden = !order;
    workflow.querySelector('[data-fix-order]').textContent = order ? `Ранг ${order.rank} · ${order.reason}` : 'Пока не задана';
    renderTicketHistory(historyPanel, updated);
    updateRecipients(updated);
    const problem = updated.history?.findLast(event => event.type === 'PROBLEM_REPORTED' && event.outcome === updated.status);
    problemPanel.hidden = !problem;
    if (problem) {
      problemPanel.querySelector('[data-problem-title]').textContent = problem.outcome === 'DELAYED'
        ? 'Причина задержки' : 'Причина неудачного исправления';
      problemPanel.querySelector('[data-problem-reason]').textContent = problem.reason;
      const proposed = problemPanel.querySelector('[data-proposed-date]');
      proposed.hidden = !problem.proposedDate;
      if (problem.proposedDate) proposed.textContent = 'Предложенный срок: ' + formatDeadline(problem.proposedDate);
    }
  }

  updateTicketSummary(ticket);
  if (user.role === 'manager') {
    workflow.hidden = true;
    plan.hidden = false;
    mountTicketPlan(plan, ticket, user, updateTicketSummary);
  } else {
    mountTicketWorkflow(workflow, ticket, user, updateTicketSummary);
  }
  root.replaceChildren(view);
  const eventId = target.get('event');
  const commentId = target.get('comment');
  if (eventId || commentId) {
    const panel = eventId ? 'history' : 'comments';
    root.querySelector(`[data-panel="${panel}"]`).click();
    const entry = document.getElementById(eventId ? 'event-' + eventId : 'comment-' + commentId);
    if (entry) entry.classList.add('notification-target');
    return entry ?? root.querySelector(`[data-panel="${panel}"]`);
  }
}

export function mountTicketNotFound(root, projectId) {
  const view = cloneTemplate('ticket-not-found-template');
  view.querySelector('.page-heading p').textContent = projectSubtitle(projectId);
  document.title = 'Тикет не найден · Баг-трекер';
  root.replaceChildren(view);
}
