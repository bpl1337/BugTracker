const personNamePattern = /^\p{L}+(?:[ '’-]\p{L}+)*$/u;
const emailPattern = /^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i;

function passwordError(password) {
  if (password === '') {
    return 'Введите пароль.';
  }
  if (password.length < 6) {
    return 'Пароль должен быть не короче 6 символов.';
  }
  if (password.length > 100) {
    return 'Пароль должен быть не длиннее 100 символов.';
  }
  if (/[^\x21-\x7E]/.test(password)) {
    return 'Пароль может содержать только латинские буквы, цифры и символы без пробелов.';
  }
  if (!/[A-Za-z]/.test(password) || !/[0-9]/.test(password)) {
    return 'Пароль должен содержать хотя бы одну латинскую букву и одну цифру.';
  }
  return null;
}

class RegisterPage {
  constructor() {
    this.name = document.querySelector('#reg-name');
    this.surname = document.querySelector('#reg-surname');
    this.email = document.querySelector('#reg-email');
    this.pass = document.querySelector('#reg-pass');
    this.error = document.querySelector('#reg-error');
    this.button = document.querySelector('#reg-btn');

    this.button.addEventListener('click', (e) => this.register(e));
    submitOnEnter([this.name, this.surname, this.email, this.pass], this.button);
  }

  validate(name, surname, email, password) {
    if (name === '') {
      return 'Укажите имя.';
    }
    if (!personNamePattern.test(name)) {
      return 'Имя может содержать только буквы, дефис и пробел.';
    }
    if (surname === '') {
      return 'Укажите фамилию.';
    }
    if (!personNamePattern.test(surname)) {
      return 'Фамилия может содержать только буквы, дефис и пробел.';
    }
    if (email === '') {
      return 'Укажите почту.';
    }
    if (!emailPattern.test(email)) {
      return 'Укажите почту в формате name@example.com.';
    }
    return passwordError(password);
  }

  async register(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      const name = this.name.value.trim();
      const surname = this.surname.value.trim();
      const email = this.email.value.trim();
      const password = this.pass.value;
      const problem = this.validate(name, surname, email, password);
      if (problem) {
        this.showError(problem);
        return;
      }

      const result = await registerUser(name, surname, email, password);
      if (result === 'registered') {
        leavePage(this.button.href);
        return;
      }
      this.showError(result);
    });
  }

  showError(text) {
    this.error.textContent = text;
    this.error.classList.remove('is-hidden');
  }
}

new RegisterPage();
