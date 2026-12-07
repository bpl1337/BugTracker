// «Сервер» на время разработки.
// Данные хранятся в localStorage браузера и переживают перезагрузку страницы.
// Когда бэкенд Семена будет готов, тела функций заменятся на fetch(...).
// Страницы при этом не меняются: они знают только имена функций и их ответы.

// ---------- Хранилище ----------

const storagePrefix = 'bugtrack.';

function loadData(key, initial) {
  const saved = localStorage.getItem(storagePrefix + key);
  if (saved === null) {
    return JSON.parse(JSON.stringify(initial));
  }
  return JSON.parse(saved);
}

function saveData(key, value) {
  localStorage.setItem(storagePrefix + key, JSON.stringify(value));
}

// Вернуть демо-данные к началу: вызвать в консоли браузера resetDemoData()
function resetDemoData() {
  Object.keys(localStorage)
    .filter((key) => key.startsWith(storagePrefix))
    .forEach((key) => localStorage.removeItem(key));
}

// ---------- Начальные данные ----------

const initialProject = { name: 'Shop', key: 'B' };

const initialUsers = [
  { name: 'Lid', surname: 'Лидов', email: 'lid@student.tsu.ru', password: 'demo' },
  { name: 'Курбан', surname: 'Курбанов', email: 'kurban@student.tsu.ru', password: 'demo' },
  { name: 'Семен', surname: 'Семенов', email: 'semen@student.tsu.ru', password: 'demo' },
  { name: 'dev2', surname: 'Второй', email: 'dev2@student.tsu.ru', password: 'demo' }
];

const initialMembers = [
  { name: 'Lid', email: 'lid@student.tsu.ru', role: 'lead' },
  { name: 'Курбан', email: 'kurban@student.tsu.ru', role: 'tester' },
  { name: 'Семен', email: 'semen@student.tsu.ru', role: 'developer' }
];

const initialReleases = [
  { version: '1.0', date: '01.10.2026', status: 'Released' },
  { version: '1.1', date: '15.10.2026', status: 'Planning' }
];

const roleNames = { lead: 'Тимлид', tester: 'Тестировщик', developer: 'Разработчик' };

// ---------- Даты ----------

// «Сегодня» для демо: по сценарию проекта это 06.10.2026. Настоящую дату знает сервер.
const demoToday = new Date(2026, 9, 6);

function formatDate(date) {
  const day = String(date.getDate()).padStart(2, '0');
  const month = String(date.getMonth() + 1).padStart(2, '0');
  return `${day}.${month}.${date.getFullYear()}`;
}

function parseDate(text) {
  const match = String(text).trim().match(/^(\d{2})\.(\d{2})\.(\d{4})$/);
  if (!match) {
    return null;
  }
  const day = Number(match[1]);
  const month = Number(match[2]) - 1;
  const date = new Date(Number(match[3]), month, day);
  if (date.getDate() !== day || date.getMonth() !== month) {
    return null;
  }
  return date;
}

// Отметка времени для истории: дата из демо, время настоящее
function stamp() {
  const now = new Date();
  const time = `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
  return `${formatDate(demoToday).slice(0, 5)}, ${time}`;
}

async function getToday() {
  return formatDate(demoToday);
}

async function suggestDeadline(priority) {
  const days = { P1: 2, P2: 4, P3: 9 };
  const date = new Date(demoToday);
  date.setDate(date.getDate() + days[priority]);
  return formatDate(date);
}

// ---------- Сессия и пользователи ----------

let currentUserPromise = null;

async function apiRequest(method, url, body) {
  const options = { method: method, headers: {} };
  if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }

  let response;
  try {
    response = await fetch(url, options);
  } catch (e) {
    return { ok: false, status: 0, data: null, error: 'Сервер недоступен.' };
  }

  let data = null;
  const contentType = response.headers.get('Content-Type') || '';
  if (contentType.includes('json')) {
    const text = await response.text();
    if (text) {
      try {
        data = JSON.parse(text);
      } catch (e) {
        data = null;
      }
    }
  }

  let error = null;
  if (!response.ok) {
    error = 'Не удалось выполнить запрос.';
    if (data) {
      const messages = data.errors ? Object.values(data.errors).flat() : [];
      if (data.detail) {
        error = data.detail;
      } else if (messages.length > 0) {
        error = messages[0];
      } else if (data.title) {
        error = data.title;
      }
    }
  }
  return { ok: response.ok, status: response.status, data: data, error: error };
}

async function loginUser(email, password) {
  const result = await apiRequest('POST', '/api/account/login', { email: email, password: password });
  if (result.ok) {
    currentUserPromise = null;
  }
  return result.ok;
}

async function logout() {
  await apiRequest('POST', '/api/account/logout');
  currentUserPromise = null;
}

async function loadCurrentUser() {
  const result = await apiRequest('GET', '/api/account/me');
  if (result.status === 401) {
    currentUserPromise = null;
    location.href = '/pages/auth/login.html';
    return new Promise(() => {});
  }
  if (!result.ok) {
    currentUserPromise = null;
    throw new Error(result.error);
  }
  const email = result.data.email;
  const member = loadData('members', initialMembers).find((item) => item.email === email);
  const role = member ? member.role : null;
  return {
    name: result.data.name,
    surname: result.data.surname,
    email: email,
    role: role,
    roleName: role ? roleNames[role] : 'не в проекте'
  };
}

function getCurrentUser() {
  if (!currentUserPromise) {
    currentUserPromise = loadCurrentUser();
  }
  return currentUserPromise;
}

async function registerUser(name, surname, email, password) {
  if (!surname) {
    return 'surname-required';
  }
  if (password.length < 6) {
    return 'short-password';
  }
  const result = await apiRequest('POST', '/api/account/register', {
    name: name,
    surname: surname,
    email: email,
    password: password
  });
  if (result.ok) {
    currentUserPromise = null;
    return 'registered';
  }
  if (result.error === 'Пользователь с такой почтой уже зарегистрирован.') {
    return 'exists';
  }
  return result.error;
}

// ---------- Проект ----------

async function getProject() {
  return loadData('project', initialProject);
}

async function createProject(name, key) {
  const takenKeys = ['A', 'TEST'];
  if (takenKeys.includes(key)) {
    return 'taken';
  }
  saveData('project', { name: name, key: key });
  return 'created';
}

async function getCounts() {
  return {
    bugs: loadData('bugs', bugs).length,
    releases: loadData('releases', initialReleases).length,
    members: loadData('members', initialMembers).length
  };
}

// ---------- Баги ----------

function isOverdue(bug) {
  const deadline = parseDate(bug.deadline);
  if (deadline === null || bug.status === 'Closed' || bug.status === 'Rejected') {
    return false;
  }
  return deadline < demoToday;
}

function withOverdue(bug) {
  return { ...bug, overdue: isOverdue(bug) };
}

async function getBugs() {
  return loadData('bugs', bugs).map(withOverdue);
}

async function getBug(bugCode) {
  const bug = loadData('bugs', bugs).find((item) => item.code === bugCode);
  return bug ? withOverdue(bug) : null;
}

async function getMemberRole(name) {
  const member = loadData('members', initialMembers).find((item) => item.name === name);
  return member ? roleNames[member.role] : '';
}

// Меняет баг, дописывает строку в историю и сохраняет
function updateBug(bugCode, changes, historyText) {
  const list = loadData('bugs', bugs);
  const bug = list.find((item) => item.code === bugCode);
  Object.assign(bug, changes);
  if (historyText) {
    bug.history.push({ when: stamp(), text: historyText });
  }
  saveData('bugs', list);
  return bug;
}

async function findSimilar(title) {
  const words = title.toLowerCase().split(' ').filter((word) => word.length > 3);
  return loadData('bugs', bugs).filter((bug) => {
    if (bug.status !== 'Closed') {
      return false;
    }
    const bugTitle = bug.title.toLowerCase();
    return words.some((word) => bugTitle.includes(word));
  });
}

async function suggestPriority(severity) {
  const priorities = { Blocker: 'P1', Major: 'P2', Minor: 'P3' };
  return priorities[severity];
}

async function checkAttachment(fileName, sizeBytes) {
  const allowed = ['png', 'jpg', 'jpeg', 'log', 'txt'];
  const extension = fileName.split('.').pop().toLowerCase();
  if (!allowed.includes(extension)) {
    return 'bad-type';
  }
  if (sizeBytes > 10 * 1024 * 1024) {
    return 'too-big';
  }
  return 'ok';
}

async function createBug(newBug) {
  const list = loadData('bugs', bugs);
  const project = loadData('project', initialProject);
  const number = loadData('nextBugNumber', 18);
  const me = await getCurrentUser();
  const when = stamp();

  const bug = {
    code: `${project.key}${number}`,
    title: newBug.title,
    priority: newBug.priority,
    severity: newBug.severity,
    status: 'New',
    assignee: null,
    author: me.name,
    createdAt: when.replace(', ', ' в '),
    basis: null,
    planRelease: null,
    deadline: null,
    fixRelease: null,
    foundIn: newBug.foundIn,
    description: newBug.description,
    steps: newBug.steps,
    expected: newBug.expected,
    actual: newBug.actual,
    attachments: newBug.attachments,
    links: [],
    comments: [],
    history: [
      { when: when, text: `${me.name} создал баг, статус «Новый»` },
      { when: when, text: `Установлены приоритет ${newBug.priority} и серьёзность «${severities[newBug.severity].name}»` }
    ]
  };
  if (bug.attachments.length > 0) {
    bug.history.push({ when: when, text: `Приложены файлы: ${bug.attachments.map((file) => file.name).join(', ')}` });
  }

  list.unshift(bug);
  saveData('bugs', list);
  saveData('nextBugNumber', number + 1);
  return bug;
}

async function addComment(bugCode, text) {
  const me = await getCurrentUser();
  const comment = { author: me.name, when: stamp(), text: text };
  const list = loadData('bugs', bugs);
  list.find((item) => item.code === bugCode).comments.push(comment);
  saveData('bugs', list);
  return comment;
}

// ---------- Действия с багом ----------

async function planBug(bugCode, plan) {
  if (plan.basis === 'Other' && plan.note === '') {
    return 'note-required';
  }
  const deadline = parseDate(plan.deadline);
  if (deadline === null) {
    return 'deadline-format';
  }
  if (deadline < demoToday) {
    return 'deadline-past';
  }

  const me = await getCurrentUser();
  const basisNames = { BlocksDelivery: 'Блокирует сдачу проекта', Other: `Другое: ${plan.note}` };
  updateBug(bugCode, {
    status: 'Planned',
    priority: plan.priority,
    basis: basisNames[plan.basis],
    planRelease: plan.release,
    deadline: formatDate(deadline),
    assignee: plan.assignee || null
  }, `${me.name} запланировал исправление: релиз ${plan.release}, дедлайн ${formatDate(deadline)}, статус «Запланирован»`);
  return 'planned';
}

async function rejectBug(bugCode, reject) {
  if (reject.reason === 'Duplicate' && reject.duplicateOf === '') {
    return 'duplicate-required';
  }
  if (reject.reason !== 'Duplicate' && reject.comment === '') {
    return 'comment-required';
  }

  const me = await getCurrentUser();
  const reasons = {
    Duplicate: `Дубликат ${reject.duplicateOf}`,
    NotReproducible: 'Не воспроизводится',
    Other: 'Не является багом'
  };
  updateBug(bugCode, {
    status: 'Rejected',
    rejectReason: reasons[reject.reason],
    planRelease: null,
    deadline: null
  }, `${me.name} отклонил баг, причина: ${reasons[reject.reason]}, статус «Отклонён»`);
  if (reject.comment !== '') {
    await addComment(bugCode, reject.comment);
  }
  return 'rejected';
}

async function takeBug(bugCode) {
  const me = await getCurrentUser();
  const bug = loadData('bugs', bugs).find((item) => item.code === bugCode);
  const assignee = bug.assignee || me.name;
  updateBug(bugCode, { status: 'InProgress', assignee: assignee }, `${assignee} взял баг в работу, статус «В работе»`);
  return 'taken';
}

async function submitFix(bugCode, fix) {
  if (fix.release === '' || fix.links.length === 0) {
    return 'incomplete';
  }

  const me = await getCurrentUser();
  const bug = loadData('bugs', bugs).find((item) => item.code === bugCode);
  const links = bug.links.slice();
  fix.links.forEach((id) => {
    if (!links.some((link) => link.id === id)) {
      links.push({ id: id, title: fix.comment || 'Исправление', state: 'open' });
    }
  });
  const again = bug.status === 'Rework' ? 'повторно ' : '';
  updateBug(bugCode, {
    status: 'Review',
    fixRelease: fix.release,
    links: links,
    submittedBy: me.name,
    submittedAt: stamp().replace(', ', ' в ')
  }, `${me.name} ${again}передал исправление ${fix.links.join(', ')} на проверку в релизе ${fix.release}, статус «На проверке»`);
  return 'submitted';
}

async function verifyFix(bugCode, check) {
  if (check.result === 'NotFixed' && check.reason === '') {
    return 'reason-required';
  }

  const me = await getCurrentUser();
  const when = stamp().replace(', ', ' в ');
  if (check.result === 'Fixed') {
    const bug = loadData('bugs', bugs).find((item) => item.code === bugCode);
    const links = bug.links.map((link) => ({ ...link, state: 'merged' }));
    updateBug(bugCode, {
      status: 'Closed',
      fixRelease: check.release,
      links: links,
      closedBy: me.name,
      closedAt: when
    }, `${me.name} подтвердил исправление в релизе ${check.release}, статус «Закрыт»`);
  } else {
    updateBug(bugCode, {
      status: 'Rework',
      reworkBy: me.name,
      reworkAt: when,
      reworkReason: check.reason
    }, `${me.name} вернул баг на доработку, статус «На доработке»`);
  }
  return 'saved';
}

// ---------- Участники ----------

async function getMembers() {
  return loadData('members', initialMembers).map((member) => ({ ...member, roleName: roleNames[member.role] }));
}

async function addMember(email, role) {
  const members = loadData('members', initialMembers);
  if (members.some((member) => member.email === email)) {
    return 'exists';
  }
  const user = loadData('users', initialUsers).find((item) => item.email === email);
  if (!user) {
    return 'not-found';
  }
  members.push({ name: user.name, email: email, role: role });
  saveData('members', members);
  return 'added';
}

async function changeMemberRole(email, role) {
  const members = loadData('members', initialMembers);
  members.find((member) => member.email === email).role = role;
  saveData('members', members);
  return 'changed';
}

async function removeMember(email) {
  const members = loadData('members', initialMembers);
  saveData('members', members.filter((member) => member.email !== email));
  return 'removed';
}

// ---------- Релизы ----------

async function getReleases() {
  const list = loadData('bugs', bugs);
  return loadData('releases', initialReleases).map((release) => {
    const fixed = list.filter((bug) => bug.status === 'Closed' && bug.fixRelease === release.version);
    let label = release.version;
    if (release.date) {
      label = `${release.version} (до ${release.date.slice(0, 5)})`;
    }
    return {
      ...release,
      label: label,
      fixed: fixed.length === 0 ? '—' : `${fixed.length} (${fixed.map((bug) => bug.code).join(', ')})`
    };
  });
}

async function addRelease(version, date) {
  const releases = loadData('releases', initialReleases);
  if (!version) {
    return 'version-required';
  }
  if (releases.some((item) => item.version === version)) {
    return 'version-taken';
  }
  const released = parseDate(date);
  if (!released) {
    return 'date-format';
  }
  if (released < demoToday) {
    return 'date-past';
  }
  const release = { version: version, date: formatDate(released), status: 'Planning' };
  releases.push(release);
  saveData('releases', releases);
  return release;
}
