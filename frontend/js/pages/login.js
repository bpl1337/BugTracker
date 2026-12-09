class LoginPage {
  constructor() {
    this.email = document.querySelector('#login-email');
    this.pass = document.querySelector('#login-pass');
    this.button = document.querySelector('#login-btn');
    this.error = document.querySelector('#login-error');

    this.email.addEventListener('input', () => this.updateButton());
    this.pass.addEventListener('input', () => this.updateButton());
    this.button.addEventListener('click', (e) => this.login(e));
    submitOnEnter([this.email, this.pass], this.button);

    this.updateButton();
    this.skipIfSignedIn();
  }

  async skipIfSignedIn() {
    const result = await apiRequest('GET', '/api/account/me');
    if (result.ok) {
      location.replace(this.button.href);
    }
  }

  updateButton() {
    if (this.email.value === '' || this.pass.value === '') {
      this.button.classList.add('disabled');
    } else {
      this.button.classList.remove('disabled');
    }
  }

  async login(e) {
    e.preventDefault();
    if (this.button.classList.contains('disabled')) {
      return;
    }
    await runBusy(this.button, async () => {
      const result = await loginUser(this.email.value, this.pass.value);
      if (result === 'ok') {
        leavePage(this.button.href);
      } else {
        this.error.textContent = result;
        this.error.classList.remove('is-hidden');
      }
    });
  }
}

new LoginPage();
