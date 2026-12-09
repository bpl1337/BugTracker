class VerifyPage {
  constructor() {
    this.bugCode = getBugCodeFromUrl();
    this.options = document.querySelectorAll('.option[data-result]');
    this.release = document.querySelector('#rel');
    this.reason = document.querySelector('#why');
    this.reasonField = document.querySelector('#why-field');
    this.button = document.querySelector('#verify-btn');
    this.result = document.querySelector('.option.checked').dataset.result;

    this.options.forEach((option) => {
      option.addEventListener('click', (e) => {
        e.preventDefault();
        this.choose(option);
      });
    });
    this.reason.addEventListener('input', () => clearFieldError(this.reasonField));
    this.button.addEventListener('click', (e) => this.verify(e));

    this.load();
  }

  async load() {
    const bug = await setupBugModal('Verify');
    if (!bug) {
      return;
    }
    let options = [];
    try {
      options = await releaseOptions(false);
    } catch (error) {
      showFieldError(this.release.closest('.field'), `Не удалось загрузить релизы: ${error.message}`);
    }
    fillSelect(this.release, options);
    this.release.value = bug.fixRelease || '';
    const sub = document.querySelector('.modal-head .sub');
    if (bug.links.length > 0) {
      sub.textContent = `${bug.code} · исправление ${bug.links.map((link) => link.label).join(', ')}, автор ${bug.assignee || '—'}`;
    }
  }

  choose(option) {
    this.options.forEach((item) => item.classList.remove('checked'));
    option.classList.add('checked');
    this.result = option.dataset.result;

    if (this.result === 'NotFixed') {
      this.reasonField.classList.remove('is-hidden');
      this.reason.focus();
    } else {
      this.reasonField.classList.add('is-hidden');
    }
    clearFieldError(this.reasonField);
  }

  async verify(e) {
    e.preventDefault();
    await runBusy(this.button, async () => {
      const result = await verifyFix(this.bugCode, {
        result: this.result,
        release: this.release.value,
        reason: this.reason.value.trim()
      });

      if (result === 'saved') {
        leavePage(bugPage(this.bugCode));
      } else if (result === 'reason-required') {
        showFieldError(this.reasonField, 'Напишите, что всё ещё не работает.');
      } else if (this.result === 'NotFixed') {
        showFieldError(this.reasonField, result);
      } else {
        showFieldError(this.release.closest('.field'), result);
      }
    });
  }
}

new VerifyPage();
