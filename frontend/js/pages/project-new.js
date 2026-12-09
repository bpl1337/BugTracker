class ProjectNewPage {
  constructor() {
    this.key = document.querySelector('#pn-key');
    this.hint = document.querySelector('#pn-hint');
    this.name = document.querySelector('#pn-name');
    this.repo = document.querySelector('#pn-repo');
    this.desc = document.querySelector('#pn-desc');
    this.keyField = document.querySelector('#pn-key-field');
    this.keyError = document.querySelector('#pn-key-err');
    this.button = document.querySelector('#pn-btn');

    this.key.addEventListener('input', () => this.updateHint());
    this.name.addEventListener('input', () => clearFieldError(this.name.closest('.field')));
    this.button.addEventListener('click', (e) => this.create(e));
  }

  updateHint() {
    this.keyField.classList.remove('error');
    this.key.classList.remove('error');
    this.keyError.textContent = 'Ключ уже занят';
    this.keyError.classList.add('is-hidden');
    this.button.classList.remove('disabled');

    const key = this.key.value.trim().toUpperCase();
    this.key.value = key;

    if (key === '') {
      this.hint.textContent = '—';
    } else {
      this.hint.textContent = `${key}1, ${key}2, ${key}17…`;
    }
  }

  async create(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      if (this.key.value.trim() === '') {
        this.showKeyError('Укажите ключ проекта.');
        return;
      }
      const result = await createProject(
        this.name.value.trim(),
        this.key.value,
        this.repo.value.trim(),
        this.desc.value.trim()
      );

      if (result === 'created') {
        leavePage(this.button.href);
        return;
      }

      if (result === 'name-required') {
        showFieldError(this.name.closest('.field'), 'Укажите название проекта.');
        return;
      }
      if (result !== 'taken') {
        this.showKeyError(result);
        return;
      }
      this.showKeyError(result);
      this.button.classList.add('disabled');
    });
  }

  showKeyError(text) {
    if (text !== 'taken') {
      this.keyError.textContent = text;
    }
    this.keyField.classList.add('error');
    this.key.classList.add('error');
    this.keyError.classList.remove('is-hidden');
  }
}

new ProjectNewPage();