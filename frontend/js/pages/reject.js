class RejectPage {
  constructor() {
    this.bugCode = getBugCodeFromUrl();
    this.reason = document.querySelector('#why');
    this.duplicate = document.querySelector('#dup');
    this.duplicateField = document.querySelector('#dup-field');
    this.duplicateHint = document.querySelector('#dup-hint');
    this.comment = document.querySelector('#cm');
    this.commentRequired = document.querySelector('#cm-req');
    this.note = document.querySelector('#reject-note');
    this.error = document.querySelector('#reject-error');
    this.button = document.querySelector('#reject-btn');

    this.reason.addEventListener('change', () => this.updateFields());
    this.duplicate.addEventListener('change', () => this.updateFields());
    this.comment.addEventListener('input', () => clearFieldError(this.comment.closest('.field')));
    this.button.addEventListener('click', (e) => this.reject(e));

    this.load();
  }

  async load() {
    const bug = await setupBugModal('Reject');
    if (!bug) {
      return;
    }
    let failure = '';
    try {
      const others = (await getBugs())
        .filter((item) => item.code !== bug.code)
        .map((item) => ({ value: item.code, text: `${item.code} · ${item.title}` }));
      fillSelect(this.duplicate, others, '— Выберите баг');

      const similar = await findSimilar(bug.title);
      this.similar = similar.find((item) => item.code !== bug.code) || null;
      this.duplicate.value = '';
    } catch (error) {
      failure = error && error.message ? error.message : String(error);
    }
    this.comment.value = '';
    this.note.textContent = `Баг перейдёт в статус «Отклонён». ${bug.author} (автор) получит уведомление.`;
    this.updateFields();
    if (failure) {
      this.error.textContent = failure;
      this.error.classList.remove('is-hidden');
    }
  }

  updateFields() {
    if (this.reason.value === 'Duplicate') {
      this.duplicateField.classList.remove('is-hidden');
    } else {
      this.duplicateField.classList.add('is-hidden');
    }
    this.commentRequired.classList.toggle('is-hidden', this.reason.value !== 'Other');

    if (this.duplicate.value === '' && this.similar) {
      const pick = document.createElement('a');
      pick.href = '#';
      pick.textContent = 'выбрать';
      pick.addEventListener('click', (e) => {
        e.preventDefault();
        this.duplicate.value = this.similar.code;
        this.updateFields();
      });
      this.duplicateHint.replaceChildren(`Похоже на ${this.similar.code} «${this.similar.title}» — `, pick);
      this.duplicateHint.classList.remove('is-hidden');
    } else if (this.duplicate.value === '') {
      this.duplicateHint.classList.add('is-hidden');
    } else {
      const link = document.createElement('a');
      link.href = bugPage(this.duplicate.value);
      link.textContent = this.duplicate.value;
      this.duplicateHint.replaceChildren('Автор получит ссылку на ', link);
      this.duplicateHint.classList.remove('is-hidden');
    }

    clearFieldError(this.duplicateField);
    clearFieldError(this.comment.closest('.field'));
  }

  async reject(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      this.error.classList.add('is-hidden');
      const result = await rejectBug(this.bugCode, {
        reason: this.reason.value,
        duplicateOf: this.duplicate.value,
        comment: this.comment.value.trim()
      });

      if (result === 'rejected') {
        leavePage(bugPage(this.bugCode));
      } else if (result === 'duplicate-required') {
        showFieldError(this.duplicateField, 'Выберите баг, дубликатом которого является этот.');
      } else if (result === 'comment-required') {
        showFieldError(this.comment.closest('.field'), 'Напишите комментарий: автор должен понять причину.');
      } else if (this.reason.value === 'Duplicate') {
        showFieldError(this.duplicateField, result);
      } else {
        showFieldError(this.comment.closest('.field'), result);
      }
    });
  }
}

new RejectPage();
