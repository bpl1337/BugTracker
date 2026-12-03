class ProjectNewPage {
  constructor() {
    this.key = document.querySelector('#pn-key');
    this.hint = document.querySelector('#pn-hint');
    this.name = document.querySelector('#pn-name');
    this.keyField = document.querySelector('#pn-key-field');
    this.keyError = document.querySelector('#pn-key-err');
    this.button = document.querySelector('#pn-btn');

    this.key.addEventListener('input', () => this.updateHint());
    this.button.addEventListener('click', (e) => this.create(e));
  }

  updateHint() {
    this.keyField.classList.remove('error');
    this.key.classList.remove('error');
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
    const result = await createProject(this.name.value.trim(), this.key.value);

    if (result === 'created') {
      location.href = this.button.href;
      return;
    }

    this.keyField.classList.add('error');
    this.key.classList.add('error');
    this.keyError.classList.remove('is-hidden');
    this.button.classList.add('disabled');
  }
}

new ProjectNewPage();