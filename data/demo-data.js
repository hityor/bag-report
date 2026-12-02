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
    attachment: { name: 'checkout-error.png', size: 248 * 1024 },
    comments: [{ text: 'Воспроизводится в Chrome. Дополнительно приложила лог.', createdAt: '2026-10-07T10:48:00+07:00' }],
  },
  {
    number: 'BUG-021',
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
  {
    number: 'BUG-017',
    title: 'Сломана вёрстка каталога на мобильном',
    softwareId: 'campus',
    priority: 'MEDIUM',
    status: 'REWORK',
    teamId: 'frontend',
    assignees: ['darya'],
    deadline: '2026-10-12',
    createdAt: '2026-10-05T11:29:00+07:00',
    description: 'Карточки товаров выходят за границы экрана на мобильном устройстве.',
    reproductionSteps: ['Открыть каталог на экране шириной 360 пикселей.', 'Прокрутить список товаров.'],
    expectedResult: 'Карточки целиком видны на экране.',
    actualResult: 'Текст и кнопки обрезаны справа.',
  },
  {
    number: 'BUG-015',
    title: 'Ошибка при оплате банковской картой',
    softwareId: 'campus',
    priority: 'CRITICAL',
    status: 'DELAYED',
    teamId: 'backend',
    assignees: ['nikita'],
    deadline: '2026-10-08',
    createdAt: '2026-10-05T10:10:00+07:00',
    description: 'После подтверждения оплаты появляется сообщение об ошибке.',
    reproductionSteps: ['Создать заказ.', 'Выбрать оплату банковской картой и подтвердить операцию.'],
    expectedResult: 'Оплата проходит, заказ отмечен как оплаченный.',
    actualResult: 'Статус заказа не меняется.',
  },
  {
    number: 'BUG-014',
    title: 'В уведомлениях повторяется сообщение о заказе',
    softwareId: 'campus',
    priority: 'MEDIUM',
    status: 'CLOSED',
    teamId: 'frontend',
    deadline: '2026-10-08',
    createdAt: '2026-10-04T15:08:00+07:00',
    description: 'В ленте появляется две одинаковые записи об одном заказе.',
    reproductionSteps: ['Создать заказ.', 'Открыть уведомления.'],
    expectedResult: 'Отображается одно уведомление.',
    actualResult: 'Запись о заказе дублируется.',
  },
];

