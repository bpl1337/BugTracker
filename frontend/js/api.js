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
    currentProjectPromise = null;
    saveData('currentProjectKey', null);
  }
  return result.ok;
}

async function logout() {
  await apiRequest('POST', '/api/account/logout');
  currentUserPromise = null;
  currentProjectPromise = null;
  saveData('currentProjectKey', null);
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
  let project = null;
  try {
    project = await getCurrentProject();
  } catch (e) {
    project = null;
  }
  const role = project && !project.denied ? project.role : null;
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
    currentProjectPromise = null;
    saveData('currentProjectKey', null);
    return 'registered';
  }
  if (result.error === 'Пользователь с такой почтой уже зарегистрирован.') {
    return 'exists';
  }
  return result.error;
}

// ---------- Проект ----------

const serverRoles = { Teamlead: 'lead', Developer: 'developer', Tester: 'tester' };

let currentProjectPromise = null;

function mapProject(data) {
  return {
    key: data.key,
    name: data.name,
    repositoryUrl: data.repositoryUrl,
    description: data.description,
    role: serverRoles[data.role]
  };
}

async function loadCurrentProject() {
  const storedKey = loadData('currentProjectKey', null);
  if (!storedKey) {
    const list = await apiRequest('GET', '/api/projects');
    if (list.status === 401) {
      location.href = '/pages/auth/login.html';
      return new Promise(() => {});
    }
    if (!list.ok) {
      throw new Error(list.error);
    }
    if (list.data.length === 0) {
      return null;
    }
    saveData('currentProjectKey', list.data[0].key);
    return mapProject(list.data[0]);
  }
  const result = await apiRequest('GET', `/api/projects/${encodeURIComponent(storedKey)}`);
  if (result.ok) {
    return mapProject(result.data);
  }
  if (result.status === 403 || result.status === 404) {
    saveData('currentProjectKey', null);
    return { denied: true };
  }
  if (result.status === 401) {
    location.href = '/pages/auth/login.html';
    return new Promise(() => {});
  }
  throw new Error(result.error);
}

function getCurrentProject() {
  if (!currentProjectPromise) {
    currentProjectPromise = loadCurrentProject().catch((e) => {
      currentProjectPromise = null;
      throw e;
    });
  }
  return currentProjectPromise;
}

async function getProject() {
  const project = await getCurrentProject();
  if (project === null) {
    location.href = '/pages/projects/no-projects.html';
    return new Promise(() => {});
  }
  if (project.denied) {
    location.href = '/pages/projects/no-access.html';
    return new Promise(() => {});
  }
  return project;
}

async function createProject(name, key, repositoryUrl, description) {
  const result = await apiRequest('POST', '/api/projects', {
    name: name,
    key: key,
    repositoryUrl: repositoryUrl,
    description: description
  });
  if (result.ok) {
    saveData('currentProjectKey', result.data.key);
    currentProjectPromise = null;
    return 'created';
  }
  if (result.error === 'Ключ уже занят.') {
    return 'taken';
  }
  return result.error;
}

async function getCounts() {
  return {
    bugs: loadData('bugs', bugs).length,
    releases: (await getReleases()).length,
    members: (await getMembers()).length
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

const clientRoles = { lead: 'Teamlead', developer: 'Developer', tester: 'Tester' };

async function getMembers() {
  const project = await getProject();
  const result = await apiRequest('GET', `/api/projects/${encodeURIComponent(project.key)}/members`);
  if (!result.ok) {
    throw new Error(result.error);
  }
  return result.data.map((member) => ({
    userId: member.userId,
    name: member.name,
    surname: member.surname,
    email: member.email,
    role: serverRoles[member.role],
    roleName: roleNames[serverRoles[member.role]]
  }));
}

async function addMember(email, role) {
  const project = await getProject();
  const result = await apiRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/members`, {
    email: email,
    role: clientRoles[role]
  });
  if (result.ok) {
    return 'added';
  }
  if (result.status === 404) {
    return 'not-found';
  }
  if (result.error === 'Этот пользователь уже участник проекта.') {
    return 'exists';
  }
  return result.error;
}

async function changeMemberRole(userId, role) {
  const project = await getProject();
  const result = await apiRequest('PUT', `/api/projects/${encodeURIComponent(project.key)}/members/${encodeURIComponent(userId)}/role`, {
    role: clientRoles[role]
  });
  if (result.ok) {
    return 'changed';
  }
  return result.error;
}

async function removeMember(userId) {
  const project = await getProject();
  const result = await apiRequest('DELETE', `/api/projects/${encodeURIComponent(project.key)}/members/${encodeURIComponent(userId)}`);
  if (result.ok) {
    return 'removed';
  }
  return result.error;
}

// ---------- Релизы ----------

function isoToDisplay(iso) {
  const parts = iso.split('-');
  return `${parts[2]}.${parts[1]}.${parts[0]}`;
}

function displayToIso(date) {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function mapRelease(release) {
  return {
    version: release.version,
    date: release.dueDate ? isoToDisplay(release.dueDate) : null,
    status: release.isReleased ? 'Released' : 'Planning'
  };
}

async function getReleases() {
  const project = await getProject();
  const result = await apiRequest('GET', `/api/projects/${encodeURIComponent(project.key)}/releases`);
  if (!result.ok) {
    throw new Error(result.error);
  }
  const list = loadData('bugs', bugs);
  return result.data.map(mapRelease).map((release) => {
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
  if (!version) {
    return 'version-required';
  }
  if (!/^[0-9]+\.[0-9]+(\.[0-9]+)?$/.test(version)) {
    return 'version-format';
  }
  const parsed = parseDate(date);
  if (!parsed) {
    return 'date-format';
  }
  const project = await getProject();
  const result = await apiRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/releases`, {
    version: version,
    dueDate: displayToIso(parsed)
  });
  if (result.ok) {
    return mapRelease(result.data);
  }
  if (result.error === 'Дата релиза не может быть в прошлом.') {
    return 'date-past';
  }
  if (result.error.startsWith('Релиз ') && result.error.includes('уже есть')) {
    return 'version-taken';
  }
  return result.error;
}
