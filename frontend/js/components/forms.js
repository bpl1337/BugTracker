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

// Заполнить <select> вариантами: items — массив { value, text }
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

// Релизы для выпадающих списков. onlyPlanned — только те, что ещё не выпущены
async function releaseOptions(onlyPlanned) {
  const releases = await getReleases();
  return releases
    .filter((release) => !onlyPlanned || release.status === 'Planning')
    .map((release) => ({ value: release.version, text: release.label }));
}
