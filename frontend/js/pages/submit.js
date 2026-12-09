class SubmitPage {
  constructor() {
    this.bugCode = getBugCodeFromUrl();
    this.release = document.querySelector('#rel');
    this.linksField = document.querySelector('#mr-field');
    this.bar = this.linksField.querySelector('.mrbar');
    this.addLink = this.bar.querySelector('a');
    this.comment = document.querySelector('#cm');
    this.warn = document.querySelector('#submit-warn');
    this.warnText = this.warn ? this.warn.textContent : 'Без релиза и хотя бы одной ссылки отправить нельзя';
    this.button = document.querySelector('#submit-btn');

    this.linksField.querySelectorAll('.mrrow').forEach((row) => this.setupRow(row));

    this.addLink.addEventListener('click', (e) => {
      e.preventDefault();
      this.addRow('').querySelector('input').focus();
    });
    this.release.addEventListener('change', () => this.updateWarn());
    this.button.addEventListener('click', (e) => this.submit(e));

    this.updateWarn();
    this.load();
  }

  async load() {
    const bug = await setupBugModal('SubmitForReview');
    if (!bug) {
      return;
    }
    let options = [];
    try {
      options = await releaseOptions(true);
    } catch (error) {
      showFieldError(this.release.closest('.field'), `Не удалось загрузить релизы: ${error.message}`);
    }
    const current = bug.fixRelease || bug.planRelease || '';
    if (current && !options.some((option) => option.value === current)) {
      options.unshift({ value: current, text: current });
    }
    fillSelect(this.release, options, 'Выберите релиз');
    this.release.options[0].disabled = true;
    this.release.value = current;
    this.comment.value = '';

    bug.links.forEach((link) => this.useRecent(link.id));
    this.updateWarn();
  }

  setupRow(row) {
    const input = row.querySelector('input');
    input.addEventListener('input', () => this.updateWarn());

    const remove = row.querySelector('.x');
    if (remove) {
      remove.addEventListener('click', (e) => {
        e.preventDefault();
        this.removeRow(row);
      });
    }
  }

  addRow(value) {
    const row = document.createElement('div');
    row.className = 'mrrow';
    row.innerHTML = '<input class="input" placeholder="!67 или ссылка на коммит"><a class="x" href="#" aria-label="Удалить">×</a>';
    row.querySelector('input').value = value;
    this.bar.before(row);
    this.setupRow(row);
    this.updateWarn();
    return row;
  }

  removeRow(row) {
    if (this.linksField.querySelectorAll('.mrrow').length > 1) {
      row.remove();
    } else {
      row.querySelector('input').value = '';
    }
    this.updateWarn();
  }

  useRecent(link) {
    const links = this.getLinks();
    if (links.includes(link)) {
      return;
    }

    const empty = [...this.linksField.querySelectorAll('.mrrow input')].find((input) => input.value.trim() === '');
    if (empty) {
      empty.value = link;
      this.updateWarn();
    } else {
      this.addRow(link);
    }
  }

  getLinks() {
    const inputs = this.linksField.querySelectorAll('.mrrow input');
    return [...inputs].map((input) => input.value.trim()).filter((value) => value !== '');
  }

  updateWarn() {
    if (!this.warn) {
      return;
    }
    this.warn.textContent = this.warnText;
    if (this.release.value === '' || this.getLinks().length === 0) {
      this.warn.classList.remove('is-hidden');
    } else {
      this.warn.classList.add('is-hidden');
    }
  }

  async submit(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      const result = await submitFix(this.bugCode, {
        release: this.release.value,
        links: this.getLinks(),
        comment: this.comment.value.trim()
      });

      if (result === 'submitted') {
        leavePage(bugPage(this.bugCode));
        return;
      }

      if (!this.warn) {
        this.warn = document.createElement('div');
        this.warn.className = 'banner yellow u-mb-0';
        this.warn.textContent = this.warnText;
        this.comment.closest('.field').after(this.warn);
      }
      this.warn.textContent = result === 'incomplete' ? this.warnText : result;
      this.warn.classList.remove('is-hidden');
    });
  }
}

new SubmitPage();
