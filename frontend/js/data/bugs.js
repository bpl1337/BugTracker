const currentUser = 'Lid';

const statuses = {
  New: { name: 'Новый', css: 'st-new' },
  Planned: { name: 'Запланирован', css: 'st-planned' },
  InProgress: { name: 'В работе', css: 'st-progress' },
  Review: { name: 'На проверке', css: 'st-review' },
  Rework: { name: 'На доработке', css: 'st-rework' },
  Rejected: { name: 'Отклонён', css: 'st-rejected' },
  Closed: { name: 'Закрыт', css: 'st-closed' }
};

const bugs = [
  {
    code: 'B17',
    title: 'Не работает кнопка «Подтвердить заказ»',
    priority: 'P1',
    status: 'Planned',
    assignee: null,
    deadline: '08.10',
    overdue: false,
    page: 'bug-b17-planned.html'
  },
  {
    code: 'B15',
    title: 'Неверная сумма заказа со скидкой',
    priority: 'P2',
    status: 'InProgress',
    assignee: 'Семен',
    deadline: '10.10',
    overdue: false,
    page: null
  },
  {
    code: 'B12',
    title: 'Не сохраняется адрес доставки',
    priority: 'P2',
    status: 'Rework',
    assignee: 'Семен',
    deadline: '05.10',
    overdue: true,
    page: null
  },
  {
    code: 'B9',
    title: 'Кнопка оплаты не активна',
    priority: 'P3',
    status: 'Closed',
    assignee: 'Семен',
    deadline: '01.10',
    overdue: false,
    page: 'bug-b9.html'
  }
];
