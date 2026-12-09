class BugNewPage {
  constructor() {
    this.fields = document.querySelectorAll('#title, #desc, #exp, #act');
    this.errorBox = document.querySelector('#form-error');
    this.button = document.querySelector('#submit-btn');
    this.title = document.querySelector('#title');
    this.similarChip = document.querySelector('#similar-chip');
    this.similarHint = document.querySelector('#similar-hint');
    this.addStepLink = document.querySelector('#add-step');
    this.severity = document.querySelector('#sev');
    this.priority = document.querySelector('#prio');

    this.button.addEventListener('click', (e) => this.submit(e));
    this.title.addEventListener('input', () => this.scheduleSimilar());
    document.querySelector('#steps-field').addEventListener('input', () => {
      document.querySelector('#steps-field').classList.remove('error');
    });
    this.addStepLink.addEventListener('click', (e) => {
      e.preventDefault();
      this.addStep();
    });
    this.severity.addEventListener('change', () => this.updatePriority());
    this.similarTimer = null;
    this.errorText = this.errorBox.textContent;
    this.loadReleases();
    this.updatePriority();
    this.checkRole();
  }

  async checkRole() {
    try {
      const me = await getCurrentUser();
      if (me.role !== 'tester') {
        this.showError('Баги могут заводить только тестировщики этого проекта.');
        this.button.classList.add('disabled');
      }
    } catch (error) {
      this.showLoadError(`Не удалось загрузить профиль: ${error.message}`);
    }
  }

  showError(text) {
    this.errorBox.textContent = text;
    this.errorBox.classList.remove('is-hidden');
    this.errorBox.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }

  async loadReleases() {
    const select = document.querySelector('#rel');
    let releases = [];
    try {
      releases = await getReleases();
    } catch (error) {
      this.showLoadError(`Не удалось загрузить релизы: ${error.message}`);
    }
    select.replaceChildren(new Option('— не указан', ''), ...releases.map((release) => new Option(release.version, release.version)));
  }

  showLoadError(text) {
    this.errorBox.textContent = text;
    this.errorBox.classList.remove('is-hidden');
  }

  addStep() {
    const number = document.querySelectorAll('#steps-field .step-row').length + 1;
    const row = document.createElement('div');
    row.className = 'step-row';
    row.innerHTML = `<span class="num">${number}</span><input class="input" type="text">`;
    this.addStepLink.before(row);
    row.querySelector('input').focus();
  }

  async updatePriority() {
    try {
      const suggested = await suggestPriority(this.severity.value);

      this.priority.querySelectorAll('option').forEach((option) => {
        if (option.value === suggested) {
          option.textContent = `${option.value} · авто`;
        } else {
          option.textContent = option.value;
        }
      });
      this.priority.value = suggested;
    } catch (error) {
      this.showLoadError(`Не удалось подобрать приоритет: ${error.message}`);
    }

    if (this.severity.value === 'Blocker') {
      this.severity.classList.add('danger-text');
    } else {
      this.severity.classList.remove('danger-text');
    }
  }

  async submit(e) {
    e.preventDefault();
    if (this.button.classList.contains('disabled')) {
      return;
    }
    await runBusy(this.button, async () => {
      if (this.createdCode) {
        leavePage(`bug.html?id=${encodeURIComponent(this.createdCode)}&created=1`);
        return;
      }
      let hasEmpty = false;

      this.fields.forEach((input) => {
        const field = input.closest('.field');
        if (input.value.trim() === '') {
          field.classList.add('error');
          hasEmpty = true;
        } else {
          field.classList.remove('error');
        }
      });

      const steps = [...document.querySelectorAll('#steps-field .step-row input')]
        .map((input) => input.value.trim())
        .filter((step) => step !== '');
      document.querySelector('#steps-field').classList.toggle('error', steps.length === 0);

      if (hasEmpty || steps.length === 0) {
        this.showError(this.errorText);
        return;
      }
      this.errorBox.classList.add('is-hidden');
      const attachments = [...document.querySelectorAll('.dropzone .file-chip')]
        .map((chip) => chip.file)
        .filter((file) => file);

      const bug = await createBug({
        title: this.title.value.trim(),
        description: document.querySelector('#desc').value.trim(),
        steps: steps,
        expected: document.querySelector('#exp').value.trim(),
        actual: document.querySelector('#act').value.trim(),
        severity: this.severity.value,
        priority: this.priority.value,
        foundIn: document.querySelector('#rel').value,
        attachments: attachments
      });
      if (typeof bug === 'string') {
        this.showError(bug);
        return;
      }
      if (bug.attachmentErrors.length > 0) {
        this.createdCode = bug.code;
        this.showError(`Баг ${bug.code} создан, но файлы не загрузились: ${bug.attachmentErrors.join('; ')}`);
        this.button.textContent = 'Открыть баг';
        return;
      }
      leavePage(`bug.html?id=${encodeURIComponent(bug.code)}&created=1`);
    });
  }

  scheduleSimilar() {
    clearTimeout(this.similarTimer);
    this.similarTimer = setTimeout(() => this.checkSimilar(), 300);
  }

  async checkSimilar() {
    const title = this.title.value;
    let found = [];
    try {
      found = await findSimilar(title);
    } catch (error) {
      found = [];
    }
    if (title !== this.title.value) {
      return;
    }

    if (found.length === 0) {
      this.similarChip.classList.add('is-hidden');
      this.similarHint.classList.add('is-hidden');
      return;
    }

    const bug = found[0];
    this.similarChip.textContent = `Похоже: ${bug.code}`;
    this.similarChip.href = `bug.html?id=${encodeURIComponent(bug.code)}`;
    this.similarHint.textContent = `${bug.code} «${bug.title}» уже заведён, статус «${statuses[bug.status].name}». Проверьте, не дубликат ли это.`;
    this.similarChip.classList.remove('is-hidden');
    this.similarHint.classList.remove('is-hidden');
  }
}

new BugNewPage();
