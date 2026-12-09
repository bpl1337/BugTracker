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
    this.error = document.querySelector('#plan-error');

    this.priority.addEventListener('change', () => this.suggest());
    this.deadline.addEventListener('input', () => this.clearDeadlineError('Формат: ДД.ММ.ГГГГ'));
    this.note.addEventListener('input', () => this.clearNoteError());
    this.basis.addEventListener('change', () => this.clearNoteError());
    this.button.addEventListener('click', (e) => this.save(e));

    this.load();
  }

  async load() {
    const bug = await setupBugModal();
    if (!bug) {
      return;
    }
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
    if (bug.priorityBasis) {
      this.basis.value = bug.priorityBasis;
      this.note.value = bug.priorityNote;
    }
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
    this.error.classList.add('is-hidden');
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
      this.button.classList.add('disabled');
    } else if (result === 'deadline-format') {
      this.deadlineField.classList.add('error');
      this.deadlineMsg.className = 'err';
      this.deadlineMsg.textContent = 'Введите дату в формате ДД.ММ.ГГГГ, например 08.10.2026.';
      this.button.classList.add('disabled');
    } else {
      this.error.textContent = result;
      this.error.classList.remove('is-hidden');
    }
  }
}

new PlanPage();
