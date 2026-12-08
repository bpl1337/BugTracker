class PlanPage {
  constructor() {
    this.bugCode = getBugCodeFromUrl();
    this.priority = document.querySelector('#prio');
    this.basis = document.querySelector('#basis');
    this.note = document.querySelector('#note');
    this.release = document.querySelector('#rel');
    this.deadline = document.querySelector('#dl');
    this.deadlineField = document.querySelector('#dl-field');
    this.deadlineMsg = document.querySelector('#dl-msg');
    this.assignee = document.querySelector('#who');
    this.button = document.querySelector('#plan-save');

    this.priority.addEventListener('change', () => this.suggest());
    this.deadline.addEventListener('input', () => this.clearDeadlineError('Формат: ДД.ММ.ГГГГ'));
    this.note.addEventListener('input', () => this.clearNoteError());
    this.basis.addEventListener('change', () => this.clearNoteError());
    this.button.addEventListener('click', (e) => this.save(e));

    this.load();
  }

  async load() {
    const bug = await setupBugModal();
    fillSelect(this.release, await releaseOptions(true));
    if (bug.planRelease) {
      this.release.value = bug.planRelease;
    }

    const members = await getMembers();
    const developers = members
      .filter((member) => member.role === 'developer')
      .map((member) => ({ value: member.userId, text: `${member.name} (${member.roleName})` }));
    fillSelect(this.assignee, developers, '— Не назначен');
    const current = members.find((member) => `${member.name} ${member.surname}` === bug.assignee);
    this.assignee.value = current ? current.userId : '';

    this.priority.value = bug.priority;
    if (bug.deadline) {
      this.deadline.value = bug.deadline;
      this.clearDeadlineError('Формат: ДД.ММ.ГГГГ');
    } else {
      await this.suggest();
    }
  }

  async suggest() {
    const date = await suggestDeadline(this.priority.value);
    this.deadline.value = date;
    this.clearDeadlineError(`${date} · предложен для ${this.priority.value}`);
  }

  clearDeadlineError(hint) {
    this.deadlineField.classList.remove('error');
    this.deadlineMsg.className = 'hint';
    this.deadlineMsg.textContent = hint;
    this.button.classList.remove('disabled');
  }

  clearNoteError() {
    clearFieldError(this.note.closest('.field'));
    this.button.classList.remove('disabled');
  }

  async save(e) {
    e.preventDefault();
    const result = await planBug(this.bugCode, {
      priority: this.priority.value,
      basis: this.basis.value,
      note: this.note.value.trim(),
      release: this.release.value,
      deadline: this.deadline.value,
      assignee: this.assignee.value
    });

    if (result === 'planned') {
      location.href = bugPage(this.bugCode);
      return;
    }

    if (result === 'note-required') {
      showFieldError(this.note.closest('.field'), 'Напишите пояснение: выбрано основание «Другое».');
    } else {
      let text = 'Введите дату в формате ДД.ММ.ГГГГ, например 08.10.2026.';
      if (result !== 'deadline-format') {
        text = result;
      }
      this.deadlineField.classList.add('error');
      this.deadlineMsg.className = 'err';
      this.deadlineMsg.textContent = text;
    }
    this.button.classList.add('disabled');
  }
}

new PlanPage();
