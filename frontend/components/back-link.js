import { cloneTemplate } from '../ui.js';

function destinationLabel(hash) {
  if (hash === '#projects') return 'К проектам';
  if (hash === '#notifications') return 'К уведомлениям';
  if (hash === '#profile') return 'К профилю';
  if (hash.startsWith('#ticket/')) return 'К карточке тикета';
  return 'К списку тикетов';
}

export function mountBackLink(root, projectId) {
  const path = location.hash;
  const previous = history.state?.backFrom;
  const from = previous?.search === location.search ? previous.hash : null;
  const projectDrilldown = path.startsWith('#project/') && from === '#projects';
  if (root.querySelector('.ticket-list') && !projectDrilldown) return;

  const fallback = path === '#projects/new' ? '#projects' : '#project/' + encodeURIComponent(projectId);
  const target = from || fallback;
  const link = cloneTemplate('back-link-template').firstElementChild;
  link.href = target;
  link.querySelector('[data-back-label]').textContent = destinationLabel(target);
  if (from) {
    link.addEventListener('click', event => {
      if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
      event.preventDefault();
      history.back();
    });
  }
  root.prepend(link);
}
