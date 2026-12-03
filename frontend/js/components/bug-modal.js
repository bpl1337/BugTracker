// Окно действия над багом: plan.html?id=B17, reject.html?id=B17 и т.д.
// Берёт номер бага из адреса и подставляет его в фон окна, «Отмена», «×» и подзаголовок.

function getBugCodeFromUrl() {
  return new URLSearchParams(location.search).get('id');
}

function bugPage(bugCode) {
  return `../bugs/bug.html?id=${encodeURIComponent(bugCode)}`;
}

async function setupBugModal() {
  const code = getBugCodeFromUrl();
  const back = bugPage(code);

  document.querySelector('.modal-bg').src = back;
  document.querySelectorAll('.overlay, .modal .close, .modal-foot .btn.secondary').forEach((link) => {
    link.href = back;
  });

  document.title = document.title.replace('B17', code);
  const heading = document.querySelector('.modal-head h2');
  heading.textContent = heading.textContent.replace('B17', code);
  const bug = await getBug(code);
  const sub = document.querySelector('.modal-head .sub');
  if (bug && sub) {
    sub.textContent = `${bug.code} · ${bug.title}`;
  }
  return bug;
}
