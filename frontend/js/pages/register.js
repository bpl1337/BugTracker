class RegisterPage {
  constructor() {
    this.name = document.querySelector('#reg-name');
    this.surname = document.querySelector('#reg-surname');
    this.email = document.querySelector('#reg-email');
    this.pass = document.querySelector('#reg-pass');
    this.error = document.querySelector('#reg-error');
    this.button = document.querySelector('#reg-btn');

    this.button.addEventListener('click', (e) => this.register(e));
  }

  async register(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      if (this.name.value.trim() === '') {
        this.showError('Укажите имя.');
        return;
      }
      if (this.email.value.trim() === '') {
        this.showError('Укажите почту.');
        return;
      }
      const result = await registerUser(this.name.value.trim(), this.surname.value.trim(), this.email.value.trim(), this.pass.value);

      if (result === 'registered') {
        leavePage(this.button.href);
        return;
      }

      if (result === 'exists') {
        this.error.textContent = 'Пользователь с такой почтой уже зарегистрирован.';
      } else if (result === 'surname-required') {
        this.error.textContent = 'Укажите фамилию.';
      } else if (result === 'short-password') {
        this.error.textContent = 'Пароль должен быть не короче 6 символов.';
      } else {
        this.error.textContent = result;
      }
      this.error.classList.remove('is-hidden');
    });
  }

  showError(text) {
    this.error.textContent = text;
    this.error.classList.remove('is-hidden');
  }
}

new RegisterPage();
