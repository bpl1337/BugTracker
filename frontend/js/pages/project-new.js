const projectKeyPattern = /^[A-Za-z][A-Za-z0-9]{0,9}$/;

class ProjectNewPage {
  constructor() {
    this.key = document.querySelector('#pn-key');
    this.hint = document.querySelector('#pn-hint');
    this.name = document.querySelector('#pn-name');
    this.repo = document.querySelector('#pn-repo');
    this.desc = document.querySelector('#pn-desc');
    this.keyField = document.querySelector('#pn-key-field');
    this.keyHint = document.querySelector('#pn-key-hint');
    this.keyError = document.querySelector('#pn-key-err');
    this.error = document.querySelector('#pn-error');
    this.button = document.querySelector('#pn-btn');

    this.key.addEventListener('input', () => this.updateHint());
    this.name.addEventListener('input', () => clearFieldError(this.name.closest('.field')));
    this.button.addEventListener('click', (e) => this.create(e));
  }

  updateHint() {
    this.keyField.classList.remove('error');
    this.key.classList.remove('error');
    this.keyError.classList.add('is-hidden');
    this.keyHint.classList.remove('is-hidden');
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
      this.error.classList.add('is-hidden');
      const name = this.name.value.trim();
      const key = this.key.value.trim();
      let invalid = false;
      if (name === '') {
        showFieldError(this.name.closest('.field'), 'Укажите название проекта.');
        invalid = true;
      }
      if (key === '') {
        this.showKeyError('Укажите ключ проекта.');
        invalid = true;
      } else if (!projectKeyPattern.test(key)) {
        this.showKeyError('Ключ проекта: от 1 до 10 латинских букв и цифр, начинается с буквы.');
        invalid = true;
      }
      if (invalid) {
        return;
      }

      const result = await createProject(name, key, this.repo.value.trim(), this.desc.value.trim());
      if (result === 'created') {
        leavePage(this.button.href);
        return;
      }
      if (result === 'taken') {
        this.showKeyError('Ключ уже занят.');
        this.button.classList.add('disabled');
        return;
      }
      if (result.startsWith('Ключ')) {
        this.showKeyError(result);
        return;
      }
      if (result.startsWith('Название')) {
        showFieldError(this.name.closest('.field'), result);
        return;
      }
      this.error.textContent = result;
      this.error.classList.remove('is-hidden');
    });
  }

  showKeyError(text) {
    this.keyError.textContent = text;
    this.keyHint.classList.add('is-hidden');
    this.keyField.classList.add('error');
    this.key.classList.add('error');
    this.keyError.classList.remove('is-hidden');
  }
}

new ProjectNewPage();
