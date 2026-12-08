const statuses = {
  New: { name: 'Новый', css: 'st-new' },
  Planned: { name: 'Запланирован', css: 'st-planned' },
  InProgress: { name: 'В работе', css: 'st-progress' },
  Review: { name: 'На проверке', css: 'st-review' },
  Rework: { name: 'На доработке', css: 'st-rework' },
  Rejected: { name: 'Отклонён', css: 'st-rejected' },
  Closed: { name: 'Закрыт', css: 'st-closed' }
};

const severities = {
  Blocker: { name: 'Блокирующая', css: 'sev-block' },
  Major: { name: 'Значительная', css: 'sev-major' },
  Minor: { name: 'Незначительная', css: 'sev-minor' }
};
