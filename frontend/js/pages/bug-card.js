const cardStates = {
  New: {
    note: 'Тимлид разбирает баг: планирует исправление или отклоняет',
    mine: 'Запланируйте исправление или отклоните баг',
    actions: [
      { text: 'Запланировать', who: 'тимлид', allow: 'Plan', page: '../bug-actions/plan.html' },
      { text: 'Отклонить', who: 'тимлид', allow: 'Reject', page: '../bug-actions/reject.html', css: 'danger' }
    ]
  },
  Planned: {
    note: 'Исправление запланировано, разработчик может взять баг в работу',
    mine: 'Возьмите баг в работу, когда начнёте исправление',
    actions: [{ text: 'Взять в работу', who: 'разработчик', allow: 'TakeInWork', take: true }]
  },
  InProgress: {
    note: 'Разработчик исправляет баг',
    mine: 'Для передачи нужны релиз исправления и ссылка на MR',
    actions: [{ text: 'На проверку', who: 'разработчик', allow: 'SubmitForReview', page: '../bug-actions/submit.html' }]
  },
  Review: {
    note: 'Тестировщик проверяет исправление',
    mine: 'Проверьте исправление и укажите результат',
    actions: [{ text: 'Результат проверки', who: 'тестировщик', allow: 'Verify', page: '../bug-actions/verify.html' }]
  },
  Rework: {
    note: 'Баг возвращён разработчику на доработку',
    mine: 'Исправьте замечание и снова передайте на проверку',
    actions: [{ text: 'На проверку', who: 'разработчик', allow: 'SubmitForReview', page: '../bug-actions/submit.html' }]
  },
  Rejected: { note: 'Баг отклонён, статус больше не меняется', actions: [] },
  Closed: { note: 'Баг закрыт, статус больше не меняется', actions: [] }
};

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
    try {
      this.bug = await getBug(this.bugCode);
      if (!this.bug) {
        document.querySelector('main').replaceChildren(el('div', 'card card-pad', `Баг ${this.bugCode || ''} не найден.`));
        return;
      }
      this.me = await getCurrentUser();
      this.members = getMembers();
      this.roles = await this.loadRoles();
    } catch (error) {
      document.querySelector('main').replaceChildren(el('div', 'card card-pad', `Не удалось загрузить баг: ${error.message}`));
      return;
    }

    this.renderTitle();
    this.renderActions();
    this.renderBanner();
    this.renderDetails();
    this.renderProps();
    this.renderComments();
    this.renderHistory();
    this.showToast();
  }

  async loadRoles() {
    const roles = new Map();
    try {
      const members = await this.members;
      members.forEach((member) => roles.set(`${member.name} ${member.surname}`, member.roleName));
    } catch (e) {
      return roles;
    }
    return roles;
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

    const allowed = this.bug.allowedActions;
    state.actions.filter((action) => allowed.includes(action.allow)).forEach((action) => {
      const button = el('a', `btn ${action.css || ''}`.trim(), action.text);
      if (action.take) {
        button.href = '#';
        button.addEventListener('click', (e) => this.take(e, button));
      } else {
        button.href = `${action.page}?id=${encodeURIComponent(this.bug.code)}`;
      }
      bar.append(this.wrapAction(button, action.who));
    });

    if (allowed.includes('AssignResponsible')) {
      bar.append(this.assignControl());
    }

    const comment = el('a', 'btn secondary', 'Комментировать');
    comment.href = '#comments';
    comment.addEventListener('click', () => setTimeout(() => this.textarea.focus(), 0));
    if (allowed.includes('AddComment')) {
      bar.append(this.wrapAction(comment, 'все'));
    }
    this.form.classList.toggle('is-hidden', !allowed.includes('AddComment'));
    const canAct = state.actions.some((action) => allowed.includes(action.allow));
    bar.append(el('span', 'note', canAct && state.mine ? state.mine : state.note));
  }

  assignControl() {
    const box = el('div', 'act');
    box.append(el('span', 'who', 'Назначить ответственного'));
    this.loadDevelopers().then((developers) => {
      const select = el('select', 'select');
      fillSelect(select, developers, '— Выберите разработчика');
      const button = el('a', 'btn secondary', 'Назначить');
      button.href = '#';
      button.addEventListener('click', (e) => this.assign(e, button, select));
      box.append(select, button);
    }).catch((error) => {
      box.append(el('span', 'note', error.message));
    });
    return box;
  }

  async loadDevelopers() {
    const members = await this.members;
    return members
      .filter((member) => member.role === 'developer')
      .map((member) => ({ value: member.userId, text: `${member.name} ${member.surname}` }));
  }

  async assign(e, button, select) {
    e.preventDefault();
    await runBusy(button, async () => {
      if (!select.value) {
        this.showError('Выберите разработчика');
        return;
      }
      const result = await assignBug(this.bugCode, select.value);
      if (result !== 'assigned') {
        this.showError(result);
        return;
      }
      this.clearError();
      await this.load();
    });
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
      Review: ['yellow', 'Ждёт проверки', `${bug.submittedBy || bug.assignee} передал исправление ${bug.links.map((link) => link.label).join(', ')} в релизе ${bug.fixRelease}${bug.submittedAt ? ', ' + bug.submittedAt : ''}`],
      Rework: ['orange', `Возвращён на доработку ${bug.reworkAt || ''}, ${bug.reworkBy || ''}`, bug.reworkReason || ''],
      Rejected: ['', 'Отклонён тимлидом', `Причина: ${bug.rejectReason || '—'}${bug.rejectComment ? `. ${bug.rejectComment}` : ''}`],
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
        thumb.classList.add('image');
        const image = el('img');
        image.src = file.url;
        image.alt = file.name;
        image.loading = 'lazy';
        image.addEventListener('error', () => {
          thumb.classList.remove('image');
          thumb.replaceChildren(el('span', 'red', file.name.split('.').pop().toUpperCase()));
        });
        thumb.append(image);
      } else {
        thumb.append(el('span', 'red', file.name.split('.').pop().toUpperCase()));
      }
      const meta = el('div', 'meta');
      const fileLink = el('a', '', file.name);
      fileLink.href = file.url;
      fileLink.target = '_blank';
      fileLink.rel = 'noopener';
      meta.append(fileLink, el('div', 'sz', file.size));
      tile.append(thumb, meta);
      return tile;
    });
    if (files.length === 0) {
      files.push(el('div', 'empty-dash', 'Вложений нет.'));
    }
    document.querySelector('#bug-files').replaceChildren(...files);

    const links = bug.links.map((link) => {
      const row = el('div', 'mr');
      const id = el('span', 'id', '⑂ ');
      if (/^https?:\/\//i.test(link.id)) {
        const anchor = el('a', '', link.label);
        anchor.href = link.id;
        anchor.target = '_blank';
        anchor.rel = 'noopener';
        id.append(anchor);
      } else {
        id.append(link.label);
      }
      row.append(id, el('span', 'ttl', link.title));
      return row;
    });
    if (links.length === 0) {
      links.push(el('div', 'empty-dash', 'Ссылок пока нет. Разработчик добавит их при передаче на проверку.'));
    }
    document.querySelector('#bug-links').replaceChildren(...links);
  }

  renderProps() {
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
    this.addProp(props, 'Ответственный', bug.assignee ? this.person(bug.assignee, false) : null, 'не назначен');
    this.addProp(props, 'Релиз исправления', bug.fixRelease);
    this.addProp(props, 'Найден в релизе', bug.foundIn);
    this.addProp(props, 'Автор', this.person(bug.author, true));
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

  person(name, dark) {
    const box = el('span');
    const role = this.roles.get(name) || '';
    box.append(el('span', dark ? 'avatar sm dark' : 'avatar sm', name[0].toUpperCase()), ` ${name}${role ? ` (${role})` : ''}`);
    return box;
  }

  renderComments() {
    document.querySelectorAll('#comments .comment').forEach((comment) => comment.remove());
    for (const comment of this.bug.comments) {
      this.form.before(this.commentElement(comment));
    }
    document.querySelector('#comments-count').textContent = this.bug.comments.length;
    document.querySelector('#me-avatar').textContent = this.me.name[0].toUpperCase();
  }

  commentElement(comment) {
    const role = this.roles.get(comment.author) || '';
    const box = el('div', 'comment');
    box.append(el('span', role === 'Тимлид' ? 'avatar dark' : 'avatar', comment.author[0].toUpperCase()));
    const body = el('div', 'body');
    const head = el('div', 'hd');
    head.append(el('b', '', comment.author), `${role ? role + ', ' : ''}${comment.when}`);
    body.append(head, el('div', 'text', comment.text));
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
    const params = new URLSearchParams(location.search);
    if (params.get('created') !== '1') {
      return;
    }
    params.delete('created');
    const query = params.toString();
    history.replaceState(null, '', `${location.pathname}${query ? `?${query}` : ''}${location.hash}`);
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
    if (this.sendButton.classList.contains('disabled')) {
      return;
    }
    await runBusy(this.sendButton, async () => {
      const result = await addComment(this.bugCode, this.textarea.value.trim());
      if (typeof result === 'string') {
        this.showError(result);
        return;
      }
      this.clearError();
      this.textarea.value = '';
      this.updateButton();
      try {
        const bug = await getBug(this.bugCode);
        if (!bug) {
          this.showError('Комментарий добавлен. Обновите страницу.');
          return;
        }
        this.bug = bug;
        this.renderComments();
      } catch (error) {
        this.showError(`Комментарий добавлен, но карточку не удалось обновить: ${error.message}`);
      }
    });
  }

  showError(text) {
    if (!this.errorBox) {
      this.errorBox = el('div', 'banner red u-mb-24');
      document.querySelector('#actions').after(this.errorBox);
    }
    this.errorBox.textContent = text;
    this.errorBox.classList.remove('is-hidden');
  }

  clearError() {
    if (this.errorBox) {
      this.errorBox.classList.add('is-hidden');
    }
  }

  async take(e, button) {
    e.preventDefault();
    await runBusy(button, async () => {
      const result = await takeBug(this.bugCode);
      if (result !== 'taken') {
        this.showError(result);
        return;
      }
      this.clearError();
      await this.load();
    });
  }
}

new BugCardPage();
