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
    this.addStepLink.addEventListener('click', (e) => {
      e.preventDefault();
      this.addStep();
    });
    this.severity.addEventListener('change', () => this.updatePriority());
    this.similarTimer = null;
    this.errorText = this.errorBox.textContent;
    this.loadReleases();
    this.updatePriority();
  }

  async loadReleases() {
    const releases = await getReleases();
    const select = document.querySelector('#rel');
    select.replaceChildren(...releases.map((release) => new Option(release.version, release.version)));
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
    const suggested = await suggestPriority(this.severity.value);

    this.priority.querySelectorAll('option').forEach((option) => {
      if (option.value === suggested) {
        option.textContent = `${option.value} · подставлен автоматически`;
      } else {
        option.textContent = option.value;
      }
    });
    this.priority.value = suggested;

    if (this.severity.value === 'Blocker') {
      this.severity.classList.add('danger-text');
    } else {
      this.severity.classList.remove('danger-text');
    }
  }

  async submit(e) {
    e.preventDefault();
    if (this.createdCode) {
      location.href = `bug.html?id=${encodeURIComponent(this.createdCode)}&created=1`;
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

    if (hasEmpty) {
      this.errorBox.textContent = this.errorText;
      this.errorBox.classList.remove('is-hidden');
      return;
    }
    this.errorBox.classList.add('is-hidden');

    const steps = [...document.querySelectorAll('#steps-field .step-row input')]
      .map((input) => input.value.trim())
      .filter((step) => step !== '');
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
      this.errorBox.textContent = bug;
      this.errorBox.classList.remove('is-hidden');
      return;
    }
    if (bug.attachmentErrors.length > 0) {
      this.createdCode = bug.code;
      this.errorBox.textContent = `Баг ${bug.code} создан, но файлы не загрузились: ${bug.attachmentErrors.join('; ')}`;
      this.errorBox.classList.remove('is-hidden');
      this.button.textContent = 'Открыть баг';
      return;
    }
    location.href = `bug.html?id=${encodeURIComponent(bug.code)}&created=1`;
  }

  scheduleSimilar() {
    clearTimeout(this.similarTimer);
    this.similarTimer = setTimeout(() => this.checkSimilar(), 300);
  }

  async checkSimilar() {
    const found = await findSimilar(this.title.value);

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
