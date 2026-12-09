import { renderAttachment } from '../components/attachment.js';
import { mountServerDiscussion } from '../components/discussion.js';
import { renderServerTicketHistory } from '../components/ticket-history.js';
import { mountTicketPlan } from '../components/ticket-plan.js';
import { mountTicketWorkflow } from '../components/ticket-workflow.js';
import { createAttachmentSubmit } from '../data/attachment-api.js';
import { parseLinks, teamWorkStatuses } from '../data/ticket-store.js';
import { formatDeadline } from '../dates.js';
import { cloneTemplate, fillTicketBadges } from '../ui.js';
import { ticketDetailView } from './ticket-detail.js';

function memberName(member) {
  return member.firstName + ' ' + member.lastName;
}

function presentTicket(ticket) {
  const reviewed = ['REWORK', 'CLOSED'].includes(ticket.status);
  const report = reviewed
    ? ticket.reports.at(-1)
    : ticket.reports.find(item => item.id === ticket.currentReviewId);
  return {
    ...ticket,
    ...ticket.details,
    currentReview: report && {
      id: report.id, version: report.releaseVersion, summary: report.summary, links: report.commitLinks,
    },
    reviewNote: reviewed ? report?.verification?.details ?? ticket.outcomeReason : '',
    reviewAttachments: reviewed ? report?.verification?.attachments : undefined,
  };
}

function appendAttachments(article, files) {
  if (!files.length) return;
  const heading = document.createElement('h3');
  heading.textContent = 'Материалы';
  article.append(heading, ...files.map(renderAttachment));
}

export function mountServerTicket(root, initialTicket, project, { teams, created, user, request, target, reload }) {
  const ticket = presentTicket(initialTicket);
  const view = ticketDetailView(ticket, project?.name ?? ticket.softwareId, memberName(ticket.reporter), created);
  const discussion = view.querySelector('#discussion');
  const badges = view.querySelector('.ticket-badges');
  const problem = view.querySelector('[data-problem-report]');
  const plan = view.querySelector('.ticket-plan');
  const workflow = view.querySelector('.ticket-workflow');
  const order = workflow.querySelector('[data-order-details]');
  const path = '/tickets/' + encodeURIComponent(ticket.id);
  const timeZone = project?.timeZone;
  const projectManagers = project?.manager ? [project.manager] : [];
  const projectTeams = new Map(teams.map(team => [team.id, team]));
  const teamMembers = teams.flatMap(team => [team.lead, ...team.developers]);
  const submitWithAttachment = createAttachmentSubmit(request);
  const teamNameFor = id => projectTeams.get(id)?.name ?? id;
  function memberList(updated) {
    const lead = projectTeams.get(updated.teamId)?.lead;
    return [updated.reporter, ...updated.assignees, ...projectManagers, ...(lead ? [lead] : [])];
  }
  const role = user.roles.includes('TeamLead') ? 'lead' : user.roles.includes('Tester') ? 'tester'
    : user.roles.includes('Developer') ? 'developer' : 'viewer';
  const isManager = project?.manager?.id === user.employeeId;

  function updateSummary(updated) {
    fillTicketBadges(badges, updated);
    order.hidden = !updated.fixOrder;
    const fixOrder = updated.fixOrder;
    workflow.querySelector('[data-fix-order]').textContent = fixOrder ? `Ранг ${fixOrder.rank} · ${fixOrder.reason}` : '';
    const delayed = updated.status === 'DELAYED';
    problem.hidden = !delayed && updated.status !== 'FAILED';
    problem.querySelector('[data-problem-title]').textContent = delayed ? 'Причина задержки' : 'Причина неудачного исправления';
    problem.querySelector('[data-problem-reason]').textContent = updated.outcomeReason ?? '';
    const proposed = delayed ? updated.extensionRequests.at(-1)?.proposedDate : undefined;
    const proposedField = problem.querySelector('[data-proposed-date]');
    proposedField.hidden = !proposed;
    proposedField.textContent = proposed ? 'Предложенный срок: ' + formatDeadline(proposed) : '';

    const people = memberList(updated);
    renderServerTicketHistory(discussion, updated, [...teamMembers, ...people], teamNameFor);
    discussionActions.updatePeople(people);
  }

  async function saveChange(endpoint, method, body) {
    await request(path + endpoint, { method, body });
    try {
      return presentTicket(await request(path));
    } catch (cause) {
      if (cause.status !== 401 && discussion.isConnected) {
        const error = cloneTemplate('workspace-error-template');
        error.querySelector('h1').textContent = 'Изменения сохранены';
        error.querySelector('[role="alert"]').textContent = 'Не удалось обновить карточку. ' + cause.message;
        error.querySelector('button').addEventListener('click', reload);
        root.replaceChildren(error);
      }
      return null;
    }
  }

  function actionsFor(updated) {
    const working = Boolean(updated.teamId) && teamWorkStatuses.includes(updated.status);
    const team = projectTeams.get(updated.teamId);
    const lead = working && role === 'lead' && team?.lead.id === user.employeeId;
    return {
      canAssign: lead && team.developers.length > 0,
      canReportProblem: lead,
      canHandoff: lead && updated.assignees.length > 0,
      needsAssignees: lead && updated.assignees.length === 0,
      canReview: role === 'tester' && updated.status === 'READY_FOR_REVIEW' && Boolean(updated.currentReview),
      canReportProgress: working && role === 'developer' && updated.assignees.some(member => member.id === user.employeeId),
    };
  }

  async function saveWork(action, updated, data, file) {
    switch (action) {
      case 'assign': return saveChange('/assignees', 'PUT', { developerIds: data.developerIds });
      case 'handoff': return saveChange('/work/handoffs', 'POST', {
        summary: data.summary.trim(), releaseVersion: data.version.trim(), commitLinks: parseLinks(data.links),
      });
      case 'delay': return saveChange('/work/delays', 'POST', { reason: data.reason.trim(), proposedDate: data.proposedDate });
      case 'fail': return saveChange('/work/failures', 'POST', { reason: data.reason.trim() });
      case 'close':
      case 'rework': return submitWithAttachment(updated.softwareId, file, attachments =>
        saveChange('/work/verifications', 'POST', {
          workReportId: updated.currentReview.id, passed: action === 'close', details: data.note.trim() || null, attachments,
        }));
      case 'report':
      case 'blocker': {
        const comment = action === 'report'
          ? await request(path + '/work/reports', { method: 'POST', body: { body: data.reason.trim() } })
          : await request(path + '/work/blockers', { method: 'POST', body: { reason: data.reason.trim() } });
        if (discussion.isConnected) discussionActions.appendComment(comment);
        return updated;
      }
      default: throw new Error('Действие недоступно.');
    }
  }

  appendAttachments(view.querySelector('article'), ticket.attachments);
  root.replaceChildren(view);
  const eventId = target.get('event');
  const commentId = target.get('comment');

  function highlight(id, tab) {
    const button = discussion.querySelector(`[data-panel="${tab}"]`);
    if (button.getAttribute('aria-pressed') !== 'true') return;
    const entry = document.getElementById(id);
    entry?.classList.add('notification-target');
    (entry ?? button).scrollIntoView({ block: 'center' });
  }

  const discussionActions = mountServerDiscussion(discussion, ticket, user, request, memberList(ticket), () => {
    if (commentId && !eventId) highlight('comment-' + commentId, 'comments');
  });
  updateSummary(ticket);
  if (isManager) {
    workflow.hidden = true;
    plan.hidden = false;
    mountTicketPlan(plan, ticket, user, updateSummary, {
      projectTeams: Object.fromEntries(teams.map(team => [team.id, team.name])),
      teamNameFor, timeZone,
      saveTeam: teamId => saveChange('/team', 'PUT', { teamId }),
      saveDeadline: deadline => saveChange('/deadline', 'PUT', { deadline }),
      saveFixOrder: values => saveChange('/fix-order', 'PUT', values),
    });
  } else {
    mountTicketWorkflow(workflow, ticket, { role }, updateSummary, {
      teamNameFor, timeZone, developerNameFor: memberName, actionsFor, save: saveWork,
      developerOptionsFor: updated => Object.fromEntries((projectTeams.get(updated.teamId)?.developers ?? [])
        .map(member => [member.id, memberName(member)])),
      showTeam: true, multipleAssignees: true,
    });
  }
  if (eventId) {
    discussion.querySelector('[data-panel="history"]').click();
    highlight('event-' + eventId, 'history');
  } else if (commentId) {
    discussion.scrollIntoView({ block: 'start' });
  }
}
