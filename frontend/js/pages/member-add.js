class MemberAddPage {
  constructor() {
    this.email = document.querySelector('#ma-email');
    this.field = document.querySelector('#ma-field');
    this.error = document.querySelector('#ma-err');
    this.button = document.querySelector('#ma-btn');
    this.options = document.querySelectorAll('.option[data-role]');
    this.banner = document.querySelector('#ma-banner');

    this.button.addEventListener('click', (e) => this.add(e));
    this.email.addEventListener('input', () => this.clearError());
    this.options.forEach((option) => {
      option.addEventListener('click', () => this.chooseRole(option));
    });
  }

  chooseRole(option) {
    this.options.forEach((item) => item.classList.remove('checked'));
    option.classList.add('checked');
  }

  clearError() {
    this.banner.classList.add('is-hidden');
    this.field.classList.remove('error');
    this.error.classList.add('is-hidden');
  }

  async add(e) {
    e.preventDefault();
    const role = document.querySelector('.option[data-role].checked').dataset.role;
    const result = await addMember(this.email.value.trim(), role);

    if (result === 'added') {
      const roleName = document.querySelector('.option[data-role].checked').textContent.trim();
      this.banner.textContent = `Участник добавлен. Роль: ${roleName}.`;
      this.banner.classList.remove('is-hidden');
      this.email.value = '';
      document.querySelector('.modal-bg').contentWindow.location.reload();
      return;
    }

    if (result === 'exists') {
      this.error.textContent = 'Этот пользователь уже участник проекта.';
    } else if (result === 'not-found') {
      this.error.textContent = 'Пользователь с такой почтой не найден.';
    } else {
      this.error.textContent = result;
    }
    this.field.classList.add('error');
    this.error.classList.remove('is-hidden');
  }
}

new MemberAddPage();
