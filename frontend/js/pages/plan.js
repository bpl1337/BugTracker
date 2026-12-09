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
    this.errors = [];

    this.deadlineTouched = false;
    this.priority.addEventListener('change', () => {
      if (!this.deadlineTouched) {
        this.suggest();
      }
    });
    this.release.addEventListener('change', () => clearFieldError(this.release.closest('.field')));
    this.deadline.addEventListener('input', () => {
      this.deadlineTouched = true;
      this.clearDeadlineError('Формат: ДД.ММ.ГГГГ');
    });
    this.note.addEventListener('input', () => this.clearNoteError());
    this.basis.addEventListener('change', () => this.clearNoteError());
    this.button.addEventListener('click', (e) => this.save(e));

    this.load();
  }

  async load() {
    const bug = await setupBugModal('Plan');
    if (!bug) {
      return;
    }
    try {
      fillSelect(this.release, await releaseOptions(true));
      if (bug.planRelease) {
        this.release.value = bug.planRelease;
      }
    } catch (error) {
      this.showError(error);
    }

    try {
      const members = await getMembers();
      const developers = members
        .filter((member) => member.role === 'developer')
        .map((member) => ({ value: member.userId, text: `${member.name} ${member.surname}` }));
      fillSelect(this.assignee, developers, '— Не назначен');
      const current = members.find((member) => `${member.name} ${member.surname}` === bug.assignee);
      this.assignee.value = current ? current.userId : '';
    } catch (error) {
      this.showError(error);
    }

    this.priority.value = bug.priority;
    if (bug.priorityBasis) {
      this.basis.value = bug.priorityBasis;
      this.note.value = bug.priorityNote;
    }
    if (bug.deadline) {
      this.deadline.value = bug.deadline;
      this.deadlineTouched = true;
      this.clearDeadlineError('Формат: ДД.ММ.ГГГГ');
    } else {
      await this.suggest();
    }
  }

  async suggest() {
    try {
      const date = await suggestDeadline(this.priority.value);
      this.deadline.value = date;
      this.clearDeadlineError(`${date} · предложен для ${this.priority.value}`);
    } catch (error) {
      this.showError(error);
    }
  }

  showError(error) {
    this.errors.push(error && error.message ? error.message : String(error));
    this.error.replaceChildren(...this.errors.map((text) => {
      const line = document.createElement('div');
      line.textContent = text;
      return line;
    }));
    this.error.classList.remove('is-hidden');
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
    await runBusy(this.button, async () => {
      this.error.classList.add('is-hidden');
      this.errors = [];
      if (this.release.value === '') {
        showFieldError(this.release.closest('.field'), 'Выберите релиз (создайте его на вкладке «Релизы»).');
        return;
      }
      const result = await planBug(this.bugCode, {
        priority: this.priority.value,
        basis: this.basis.value,
        note: this.note.value.trim(),
        release: this.release.value,
        deadline: this.deadline.value,
        assignee: this.assignee.value
      });

      if (result === 'planned') {
        leavePage(bugPage(this.bugCode));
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
        this.showError(result);
      }
    });
  }
}

new PlanPage();
