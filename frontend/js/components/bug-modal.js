function getBugCodeFromUrl() {
  return new URLSearchParams(location.search).get('id');
}

function bugPage(bugCode) {
  return `../bugs/bug.html?id=${encodeURIComponent(bugCode)}`;
}

async function setupBugModal(action) {
  const code = getBugCodeFromUrl();
  const back = bugPage(code);

  document.querySelector('.modal-bg').src = back;
  document.querySelectorAll('.overlay, .modal .close, .modal-foot .btn.secondary').forEach((link) => {
    link.href = back;
  });

  document.title = document.title.replace('B17', code);
  const heading = document.querySelector('.modal-head h2');
  heading.textContent = heading.textContent.replace('B17', code);
  let bug = null;
  let error = `Баг ${code} не найден.`;
  try {
    bug = await getBug(code);
  } catch (e) {
    error = `Не удалось загрузить баг: ${e.message}`;
  }
  const sub = document.querySelector('.modal-head .sub');
  if (!bug) {
    showBugModalError(error);
    return null;
  }
  if (sub) {
    sub.textContent = `${bug.code} · ${bug.title}`;
  }
  if (action && !bug.allowedActions.includes(action)) {
    showBugModalError('Это действие сейчас вам недоступно: его выполняет другая роль или у бага уже другой статус.', back);
    return null;
  }
  return bug;
}

function showBugModalError(text, back = '../bugs/bugs.html') {
  const banner = document.createElement('div');
  banner.className = 'banner red u-mb-0';
  banner.textContent = text;
  document.querySelector('.modal-body').replaceChildren(banner);

  const sub = document.querySelector('.modal-head .sub');
  if (sub) {
    sub.textContent = '';
  }
  document.querySelectorAll('.modal-foot .btn:not(.secondary)').forEach((button) => button.classList.add('is-hidden'));
  document.querySelectorAll('.overlay, .modal .close, .modal-foot .btn.secondary').forEach((link) => {
    link.href = back;
  });
}
