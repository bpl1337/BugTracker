class ReleaseAddPage {
  constructor() {
    this.version = document.querySelector('#ra-version');
    this.versionField = document.querySelector('#ra-version-field');
    this.date = document.querySelector('#ra-date');
    this.dateField = document.querySelector('#ra-date-field');
    this.dateHint = document.querySelector('#ra-date-hint');
    this.button = document.querySelector('#ra-btn');

    this.version.addEventListener('input', () => this.clearErrors());
    this.date.addEventListener('input', () => this.clearErrors());
    this.button.addEventListener('click', (e) => this.add(e));
  }

  clearErrors() {
    clearFieldError(this.versionField);
    clearFieldError(this.dateField);
    this.dateHint.classList.remove('is-hidden');
  }

  async add(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      const result = await addRelease(this.version.value.trim(), this.date.value.trim());

      if (typeof result === 'object') {
        leavePage('releases.html');
        return;
      }

      if (result === 'version-required') {
        showFieldError(this.versionField, 'Укажите версию релиза.');
      } else if (result === 'version-format') {
        showFieldError(this.versionField, 'Версия должна быть в формате 1.0 или 1.0.1.');
      } else if (result === 'version-taken') {
        showFieldError(this.versionField, 'Релиз с такой версией уже есть.');
      } else if (result === 'date-format' || result === 'date-past') {
        let text = 'Введите дату в формате ДД.ММ.ГГГГ, например 08.10.2026.';
        if (result === 'date-past') {
          text = 'Дата в прошлом. Выберите сегодняшнюю или более позднюю дату.';
        }
        this.dateHint.classList.add('is-hidden');
        showFieldError(this.dateField, text);
      } else {
        showFieldError(this.versionField, result);
      }
    });
  }
}

new ReleaseAddPage();
