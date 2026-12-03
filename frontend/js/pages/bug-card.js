// Карточка любого бага: bug.html?id=B17
// Страница одна, а статус, кнопки, баннер и поля рисуются из данных бага.

const cardStates = {
  New: {
    note: 'Тимлид разбирает баг: планирует исправление или отклоняет',
    actions: [
      { text: 'Запланировать', who: 'тимлид', page: '../bug-actions/plan.html' },
      { text: 'Отклонить', who: 'тимлид', page: '../bug-actions/reject.html', css: 'danger' }
    ]
  },
  Planned: {
    note: 'Исправление запланировано, разработчик может взять баг в работу',
    actions: [{ text: 'Взять в работу', who: 'разработчик', take: true }]
  },
  InProgress: {
    note: 'Для передачи нужны релиз исправления и ссылка на MR',
    actions: [{ text: 'На проверку', who: 'разработчик', page: '../bug-actions/submit.html' }]
  },
  Review: {
    note: 'Тестировщик проверяет исправление',
    actions: [{ text: 'Результат проверки', who: 'тестировщик', page: '../bug-actions/verify.html' }]
  },
  Rework: {
    note: 'Исправьте замечание и снова передайте на проверку',
    actions: [{ text: 'На проверку', who: 'разработчик', page: '../bug-actions/submit.html' }]
  },
  Rejected: { note: 'Баг отклонён, статус больше не меняется', actions: [] },
  Closed: { note: 'Баг закрыт, статус больше не меняется', actions: [] }
};

// Маленький помощник: создать элемент с классом и текстом (текст всегда через textContent)
function el(tag, className, text) {
  const element = document.createElement(tag);
  if (className) {
    element.className = className;
  }
  if (text !== undefined && text !== null) {
    element.textContent = text;
  }
  return element;
}

class BugCardPage {
  constructor() {
    this.bugCode = new URLSearchParams(location.search).get('id');
    this.form = document.querySelector('.comment-form');
    this.textarea = this.form.querySelector('textarea');
    this.sendButton = this.form.querySelector('.btn');

    this.textarea.addEventListener('input', () => this.updateButton());
    this.sendButton.addEventListener('click', (e) => this.send(e));

    this.load();
  }

  async load() {
    this.bug = await getBug(this.bugCode);
    if (!this.bug) {
      document.querySelector('main').replaceChildren(el('div', 'card card-pad', `Баг ${this.bugCode || ''} не найден.`));
      return;
    }
    this.me = await getCurrentUser();

    this.renderTitle();
    this.renderActions();
    this.renderBanner();
    this.renderDetails();
    await this.renderProps();
    await this.renderComments();
    this.renderHistory();
    this.showToast();
  }

  renderTitle() {
    const status = statuses[this.bug.status];
    document.title = `${this.bug.code} ${status.name} — БагТрек`;
    document.querySelector('#crumb-code').textContent = this.bug.code;
    document.querySelector('#bug-code').textContent = this.bug.code;
    document.querySelector('#bug-title').textContent = this.bug.title;
    const badge = document.querySelector('#bug-status');
    badge.className = `badge ${status.css}`;
    badge.textContent = status.name;
  }

  renderActions() {
    const bar = document.querySelector('#actions');
    const state = cardStates[this.bug.status];
    bar.replaceChildren(el('span', 'lbl', 'Действия'));

    state.actions.forEach((action) => {
      const button = el('a', `btn ${action.css || ''}`.trim(), action.text);
      if (action.take) {
        button.href = '#';
        button.addEventListener('click', (e) => this.take(e));
      } else {
        button.href = `${action.page}?id=${encodeURIComponent(this.bug.code)}`;
      }
      bar.append(this.wrapAction(button, action.who));
    });

    const comment = el('a', 'btn secondary', 'Комментировать');
    comment.href = '#comments';
    comment.addEventListener('click', () => setTimeout(() => this.textarea.focus(), 0));
    bar.append(this.wrapAction(comment, 'все'));
    bar.append(el('span', 'note', state.note));
  }

  wrapAction(button, who) {
    const box = el('div', 'act');
    box.append(button, el('span', 'who', who));
    return box;
  }

  renderBanner() {
    const banner = document.querySelector('#bug-banner');
    const bug = this.bug;
    const banners = {
      New: ['', 'Ждёт разбора', `Баг создан ${bug.createdAt}. Тимлид получил уведомление.`],
      Review: ['yellow', 'Ждёт проверки', `${bug.submittedBy || bug.assignee} передал исправление ${bug.links.map((link) => link.id).join(', ')} в релизе ${bug.fixRelease}${bug.submittedAt ? ', ' + bug.submittedAt : ''}`],
      Rework: ['orange', `Возвращён на доработку ${bug.reworkAt || ''}, ${bug.reworkBy || ''}`, bug.reworkReason || ''],
      Rejected: ['', 'Отклонён тимлидом', `Причина: ${bug.rejectReason || '—'}`],
      Closed: ['green', 'Исправление подтверждено', `Исправлено в релизе ${bug.fixRelease}. Проверил ${bug.closedBy || '—'} ${bug.closedAt || ''}`]
    };
    const data = banners[bug.status];

    if (!data) {
      banner.classList.add('is-hidden');
      return;
    }
    banner.className = `banner ${data[0]}`.trim();
    banner.querySelector('.title').textContent = data[1];
    banner.querySelector('.text').textContent = data[2];
  }

  renderDetails() {
    const bug = this.bug;
    document.querySelector('#bug-description').textContent = bug.description || '—';
    document.querySelector('#bug-steps').replaceChildren(...bug.steps.map((step) => el('li', '', step)));
    document.querySelector('#bug-expected').textContent = bug.expected || '—';
    document.querySelector('#bug-actual').textContent = bug.actual || '—';

    document.querySelector('#files-count').textContent = `(${bug.attachments.length})`;
    const files = bug.attachments.map((file) => {
      const tile = el('div', 'file-tile');
      const thumb = el('div', 'thumb');
      if (/\.(png|jpe?g)$/i.test(file.name)) {
        const fake = el('div', 'fake');
        fake.innerHTML = '<i class="u-w-70"></i><i></i><i class="u-w-45"></i><i class="btnbar"></i>';
        thumb.append(fake);
      } else {
        thumb.append(el('span', 'red', 'LOG'));
      }
      const meta = el('div', 'meta', file.name);
      meta.append(el('div', 'sz', file.size));
      tile.append(thumb, meta);
      return tile;
    });
    if (files.length === 0) {
      files.push(el('div', 'empty-dash', 'Вложений нет.'));
    }
    document.querySelector('#bug-files').replaceChildren(...files);

    const links = bug.links.map((link) => {
      const row = el('div', 'mr');
      row.append(el('span', 'id', `⑂ ${link.id}`), el('span', 'ttl', link.title), el('span', 'state', link.state), el('span', 'who', bug.assignee || ''));
      return row;
    });
    if (links.length === 0) {
      links.push(el('div', 'empty-dash', 'Ссылок пока нет. Разработчик добавит их при передаче на проверку.'));
    }
    document.querySelector('#bug-links').replaceChildren(...links);
  }

  async renderProps() {
    const bug = this.bug;
    const props = document.querySelector('#bug-props');
    props.replaceChildren();

    const prio = el('span', `prio ${bug.priority.toLowerCase()}`, bug.priority);
    const severity = severities[bug.severity];
    const sev = el('span', `sev ${severity.css}`, severity.name);

    this.addProp(props, 'Приоритет', prio);
    this.addProp(props, 'Серьёзность', sev);
    if (bug.status === 'Rejected') {
      this.addProp(props, 'Причина отклонения', bug.rejectReason);
    } else {
      this.addProp(props, 'Основание', bug.basis);
    }
    this.addProp(props, 'Релиз (план)', bug.planRelease);
    this.addProp(props, 'Дедлайн', bug.deadline ? bug.deadline + (bug.overdue ? ' · просрочен' : '') : null);
    this.addProp(props, 'Ответственный', bug.assignee ? await this.person(bug.assignee, false) : null, 'не назначен');
    this.addProp(props, 'Релиз исправления', bug.fixRelease);
    this.addProp(props, 'Найден в релизе', bug.foundIn);
    this.addProp(props, 'Автор', await this.person(bug.author, true));
  }

  addProp(props, name, value, emptyText) {
    const row = el('div', 'prop');
    const valueBox = el('span', 'v');
    if (value === null || value === undefined || value === '') {
      valueBox.append(el('span', 'dash', '—'));
      if (emptyText) {
        valueBox.append(` ${emptyText}`);
      }
    } else if (typeof value === 'string') {
      valueBox.textContent = value;
    } else {
      valueBox.append(value);
    }
    row.append(el('span', 'k', name), valueBox);
    props.append(row);
  }

  async person(name, dark) {
    const box = el('span');
    const role = await getMemberRole(name);
    box.append(el('span', dark ? 'avatar sm dark' : 'avatar sm', name[0].toUpperCase()), ` ${name}${role ? ` (${role})` : ''}`);
    return box;
  }

  async renderComments() {
    document.querySelectorAll('#comments .comment').forEach((comment) => comment.remove());
    for (const comment of this.bug.comments) {
      this.form.before(await this.commentElement(comment));
    }
    document.querySelector('#comments-count').textContent = this.bug.comments.length;
    document.querySelector('#me-avatar').textContent = this.me.name[0].toUpperCase();
  }

  async commentElement(comment) {
    const role = await getMemberRole(comment.author);
    const box = el('div', 'comment');
    box.append(el('span', role === 'Тимлид' ? 'avatar dark' : 'avatar', comment.author[0].toUpperCase()));
    const body = el('div', 'body');
    const head = el('div', 'hd');
    head.append(el('b', '', comment.author), `${role ? role + ', ' : ''}${comment.when}`);
    body.append(head, comment.text);
    box.append(body);
    return box;
  }

  renderHistory() {
    const items = this.bug.history.map((item) => {
      const row = el('div', 'h-item');
      row.append(el('span', 'when', item.when), el('span', '', item.text));
      return row;
    });
    document.querySelector('#history').replaceChildren(...items);
    document.querySelector('#history-count').textContent = items.length;
  }

  showToast() {
    if (new URLSearchParams(location.search).get('created') !== '1') {
      return;
    }
    const toast = el('div', 'toast');
    const text = el('span');
    text.append('Баг ', el('b', '', this.bug.code), ' создан, тимлид уведомлён');
    const close = el('a', '', '×');
    close.href = '#';
    close.title = 'Закрыть';
    close.addEventListener('click', (e) => {
      e.preventDefault();
      toast.remove();
    });
    toast.append(text, close);
    document.querySelector('.tabs').after(toast);
  }

  updateButton() {
    if (this.textarea.value.trim() === '') {
      this.sendButton.classList.add('disabled');
    } else {
      this.sendButton.classList.remove('disabled');
    }
  }

  async send(e) {
    e.preventDefault();
    await addComment(this.bugCode, this.textarea.value.trim());
    this.textarea.value = '';
    this.updateButton();
    this.bug = await getBug(this.bugCode);
    await this.renderComments();
  }

  async take(e) {
    e.preventDefault();
    await takeBug(this.bugCode);
    await this.load();
  }
}

new BugCardPage();
