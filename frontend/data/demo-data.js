export const software = {
  campus: 'Campus Shop',
  portal: 'Личный кабинет',
  catalog: 'Каталог',
  helpdesk: 'Поддержка',
};

export const priorities = {
  CRITICAL: 'Критический',
  HIGH: 'Высокий',
  MEDIUM: 'Средний',
  LOW: 'Низкий',
};

export const statuses = {
  NEW: 'Новый',
  TEAM_ASSIGNED: 'Назначен команде',
  IN_PROGRESS: 'В работе',
  DELAYED: 'Задержка',
  FAILED: 'Не удалось исправить',
  READY_FOR_REVIEW: 'Готов к проверке',
  REWORK: 'На доработке',
  CLOSED: 'Закрыт',
};

export const teams = { frontend: 'Frontend', backend: 'Backend' };
export const reporter = 'Мария Орлова';
export const teamLeads = { frontend: 'Анна Петрова', backend: 'Олег Волков' };
export const developers = {
  ilya: { name: 'Илья Соколов', teamId: 'frontend' },
  darya: { name: 'Дарья Смирнова', teamId: 'frontend' },
  nikita: { name: 'Никита Белов', teamId: 'backend' },
};

const projectTeamIds = { campus: ['frontend', 'backend'] };

export function getProjectTeams(softwareId) {
  return Object.fromEntries((projectTeamIds[softwareId] ?? []).map(id => [id, teams[id]]));
}

export function getTeamDevelopers(teamId) {
  return Object.fromEntries(Object.entries(developers)
    .filter(([, developer]) => developer.teamId === teamId)
    .map(([id, developer]) => [id, developer.name]));
}

export const demoTickets = [
  {
    number: 'BUG-024',
    notifyOnCreation: true,
    title: 'Не работает подтверждение заказа',
    softwareId: 'campus',
    priority: 'HIGH',
    status: 'NEW',
    createdAt: '2026-10-07T10:42:00+07:00',
    description: 'При оформлении заказа кнопка «Подтвердить заказ» не реагирует на нажатие. Заказ не создаётся, сообщение об ошибке не появляется.',
    reproductionSteps: [
      'Добавить товар в корзину.',
      'Перейти к оформлению и заполнить обязательные поля.',
      'Нажать «Подтвердить заказ».',
    ],
    expectedResult: 'Заказ создан. Показан номер заказа.',
    actualResult: 'Страница не меняется. Заказ отсутствует в истории.',
    comments: [{ text: 'Ошибка воспроизводится в Chrome.', createdAt: '2026-10-07T10:48:00+07:00' }],
  },
  {
    number: 'BUG-021',
    initialHistory: [{
      id: 'bug-021-assigned', type: 'DEVELOPER_ASSIGNED', developerId: 'ilya', previousAssignees: [],
      actorName: teamLeads.frontend, recipientIds: ['dev-ilya'], createdAt: '2026-10-06T14:00:00+07:00',
    }],
    title: 'Корзина теряет товары после обновления',
    softwareId: 'campus',
    priority: 'CRITICAL',
    status: 'IN_PROGRESS',
    teamId: 'frontend',
    assignees: ['ilya'],
    deadline: '2026-10-09',
    createdAt: '2026-10-06T13:18:00+07:00',
    description: 'Товары исчезают из корзины после перезагрузки страницы.',
    reproductionSteps: ['Добавить товар в корзину.', 'Открыть корзину и перезагрузить страницу.'],
    expectedResult: 'Добавленный товар остаётся в корзине.',
    actualResult: 'Корзина становится пустой.',
  },
  {
    number: 'BUG-019',
    initialHistory: [{
      id: 'bug-019-review', type: 'HANDED_OFF', version: '1.4.2',
      summary: 'Исправлена отправка письма со ссылкой для восстановления пароля.',
      links: ['https://example.com/campus-shop/merge-requests/19'],
      actorName: teamLeads.backend, recipientIds: ['tester'], createdAt: '2026-10-07T11:30:00+07:00',
    }],
    title: 'Не приходит письмо восстановления',
    softwareId: 'campus',
    priority: 'HIGH',
    status: 'READY_FOR_REVIEW',
    teamId: 'backend',
    assignees: ['nikita'],
    currentReview: {
      version: '1.4.2',
      links: ['https://example.com/campus-shop/merge-requests/19'],
      summary: 'Исправлена отправка письма со ссылкой для восстановления пароля.',
    },
    deadline: '2026-10-10',
    createdAt: '2026-10-06T09:05:00+07:00',
    description: 'На адрес пользователя не приходит письмо для восстановления пароля.',
    reproductionSteps: ['Открыть форму восстановления.', 'Ввести зарегистрированный адрес и отправить запрос.'],
    expectedResult: 'На почту приходит ссылка для смены пароля.',
    actualResult: 'Письмо не приходит.',
  },
];
