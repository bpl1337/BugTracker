function showFieldError(field, text) {
  let message = field.querySelector('.err');
  if (!message) {
    message = document.createElement('div');
    message.className = 'err';
    field.append(message);
  }
  message.textContent = text;
  message.classList.remove('is-hidden');
  field.classList.add('error');
}

function clearFieldError(field) {
  field.classList.remove('error');
  const message = field.querySelector('.err');
  if (message) {
    message.classList.add('is-hidden');
  }
}

function fillSelect(select, items, placeholder) {
  select.replaceChildren();
  if (placeholder !== undefined) {
    const option = document.createElement('option');
    option.value = '';
    option.textContent = placeholder;
    select.append(option);
  }
  items.forEach((item) => {
    const option = document.createElement('option');
    option.value = item.value;
    option.textContent = item.text;
    select.append(option);
  });
}

async function releaseOptions(onlyPlanned) {
  const releases = await getReleases();
  return releases
    .filter((release) => !onlyPlanned || release.status === 'Planning')
    .map((release) => ({ value: release.version, text: release.label }));
}

let leavingPage = false;

window.addEventListener('pageshow', (e) => {
  if (e.persisted) {
    leavingPage = false;
    document.querySelectorAll('.btn.busy').forEach((button) => {
      button.classList.remove('busy');
      button.removeAttribute('aria-busy');
    });
  }
});

function submitOnEnter(inputs, button) {
  inputs.forEach((input) => {
    input.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') {
        e.preventDefault();
        button.click();
      }
    });
  });
}

function leavePage(url) {
  leavingPage = true;
  location.href = url;
}

async function runBusy(button, action) {
  if (button.classList.contains('busy')) {
    return undefined;
  }
  button.classList.add('busy');
  button.setAttribute('aria-busy', 'true');
  try {
    return await action();
  } finally {
    if (!leavingPage) {
      button.classList.remove('busy');
      button.removeAttribute('aria-busy');
    }
  }
}
