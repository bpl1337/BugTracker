class PasswordEye {
  constructor(wrap) {
    this.input = wrap.querySelector('input');
    this.eye = wrap.querySelector('.eye');

    this.eye.addEventListener('click', () => this.toggle());
  }

  toggle() {
    if (this.input.type === 'password') {
      this.input.type = 'text';
      this.eye.title = 'Скрыть пароль';
    } else {
      this.input.type = 'password';
      this.eye.title = 'Показать пароль';
    }
  }
}

document.querySelectorAll('.pass-wrap').forEach((wrap) => new PasswordEye(wrap));
