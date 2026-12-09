const storedProjectKeyName = 'bugtrack.currentProjectKey';

function getStoredProjectKey() {
  return localStorage.getItem(storedProjectKeyName);
}

function setStoredProjectKey(key) {
  if (key === null) {
    localStorage.removeItem(storedProjectKeyName);
  } else {
    localStorage.setItem(storedProjectKeyName, key);
  }
}

const roleNames = { lead: 'Тимлид', tester: 'Тестировщик', developer: 'Разработчик' };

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

function isoToDisplay(iso) {
  if (!iso) {
    return null;
  }
  const parts = String(iso).slice(0, 10).split('-');
  return `${parts[2]}.${parts[1]}.${parts[0]}`;
}

function displayToIso(date) {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function parseServerDateTime(iso) {
  if (!iso) {
    return null;
  }
  const text = String(iso);
  const hasZone = /(Z|[+-]\d{2}:?\d{2})$/i.test(text);
  return new Date(hasZone ? text : `${text}Z`);
}

function formatClock(date) {
  return `${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`;
}

function formatStamp(iso) {
  const date = parseServerDateTime(iso);
  if (!date) {
    return '';
  }
  return `${formatDate(date).slice(0, 5)}, ${formatClock(date)}`;
}

function formatMoment(iso) {
  return formatStamp(iso).replace(', ', ' в ');
}

function formatFileSize(size) {
  if (size < 1024 * 1024) {
    return `${Math.max(1, Math.round(size / 1024))} КБ`;
  }
  return `${(size / 1024 / 1024).toFixed(1)} МБ`;
}

async function suggestDeadline(priority) {
  const result = await authorizedRequest('GET', `/api/suggestions/deadline?priority=${encodeURIComponent(priority)}`);
  if (!result.ok) {
    throw new Error(result.error);
  }
  return isoToDisplay(result.data.deadline);
}

let currentUserPromise = null;

async function sendRequest(url, options) {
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

async function apiRequest(method, url, body) {
  const options = { method: method, headers: {} };
  if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }
  return sendRequest(url, options);
}

async function authorizedRequest(method, url, body) {
  const result = await apiRequest(method, url, body);
  if (result.status === 401) {
    location.href = '/pages/auth/login.html';
    return new Promise(() => {});
  }
  return result;
}

async function uploadAttachment(url, file) {
  const extension = file.name.split('.').pop().toLowerCase();
  const form = new FormData();
  form.append('file', file);
  form.append('kind', ['png', 'jpg', 'jpeg'].includes(extension) ? 'Screenshot' : 'Log');
  const result = await sendRequest(url, { method: 'POST', body: form });
  if (result.status === 401) {
    location.href = '/pages/auth/login.html';
    return new Promise(() => {});
  }
  return result;
}

async function loginUser(email, password) {
  const result = await apiRequest('POST', '/api/account/login', { email: email, password: password });
  if (result.ok) {
    currentUserPromise = null;
    currentProjectPromise = null;
    setStoredProjectKey(null);
    return 'ok';
  }
  return result.error;
}

async function logout() {
  await apiRequest('POST', '/api/account/logout');
  currentUserPromise = null;
  currentProjectPromise = null;
  setStoredProjectKey(null);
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
    fullName: `${result.data.name} ${result.data.surname}`,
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
  const result = await apiRequest('POST', '/api/account/register', {
    name: name,
    surname: surname,
    email: email,
    password: password
  });
  if (result.ok) {
    currentUserPromise = null;
    currentProjectPromise = null;
    setStoredProjectKey(null);
    return 'registered';
  }
  return result.error;
}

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
  const storedKey = getStoredProjectKey();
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
    setStoredProjectKey(list.data[0].key);
    return mapProject(list.data[0]);
  }
  const result = await apiRequest('GET', `/api/projects/${encodeURIComponent(storedKey)}`);
  if (result.ok) {
    return mapProject(result.data);
  }
  if (result.status === 403 || result.status === 404) {
    setStoredProjectKey(null);
    return { denied: true };
  }
  if (result.status === 401) {
    location.href = '/pages/auth/login.html';
    return new Promise(() => {});
  }
  throw new Error(result.error);
}

async function getProjects() {
  const result = await authorizedRequest('GET', '/api/projects');
  if (!result.ok) {
    throw new Error(result.error);
  }
  return result.data.map(mapProject);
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
  if (!name) {
    return 'name-required';
  }
  const result = await apiRequest('POST', '/api/projects', {
    name: name,
    key: key,
    repositoryUrl: repositoryUrl,
    description: description
  });
  if (result.ok) {
    setStoredProjectKey(result.data.key);
    currentProjectPromise = null;
    return 'created';
  }
  if (result.error === 'Ключ уже занят.') {
    return 'taken';
  }
  return result.error;
}

async function getCounts() {
  const project = await getProject();
  const base = `/api/projects/${encodeURIComponent(project.key)}`;
  const results = await Promise.all([
    authorizedRequest('GET', `${base}/bugs`),
    authorizedRequest('GET', `${base}/releases`),
    authorizedRequest('GET', `${base}/members`)
  ]);
  const failed = results.find((result) => !result.ok);
  if (failed) {
    throw new Error(failed.error);
  }
  return {
    bugs: results[0].data.length,
    releases: results[1].data.length,
    members: results[2].data.length
  };
}

async function getUnreadCount() {
  const result = await apiRequest('GET', '/api/notifications/unread-count');
  return result.ok ? result.data.count : null;
}

async function getNotifications() {
  const result = await authorizedRequest('GET', '/api/notifications');
  if (!result.ok) {
    throw new Error(result.error);
  }
  return result.data.map((item) => ({
    id: item.id,
    text: item.text,
    when: formatMoment(item.createdAt),
    isRead: item.isRead,
    projectKey: item.projectKey,
    bugCode: item.bugCode
  }));
}

async function markNotificationRead(id) {
  const result = await authorizedRequest('POST', `/api/notifications/${encodeURIComponent(id)}/read`);
  return result.ok;
}

async function markAllNotificationsRead() {
  const result = await authorizedRequest('POST', '/api/notifications/read-all');
  return result.ok;
}

const serverStatuses = { InReview: 'Review', NeedsRework: 'Rework' };

function toClientStatus(status) {
  return serverStatuses[status] || status;
}

const basisTexts = {
  BlocksDelivery: 'Блокирует сдачу проекта',
  BreaksKeyScenario: 'Ломает ключевой сценарий',
  TeacherRequest: 'Просьба преподавателя',
  Other: 'Другое'
};

const rejectionTexts = {
  NotReproducible: 'Не воспроизводится',
  Other: 'Не является багом'
};

const codeChangeTexts = { MergeRequest: 'MR', Commit: 'Коммит' };

function statusText(status) {
  const known = statuses[toClientStatus(status)];
  return known ? known.name : status;
}

function changeText(label, oldValue, newValue) {
  if (oldValue) {
    return `${label} ${oldValue} → ${newValue}`;
  }
  return `${label} ${newValue}`;
}

function historyText(entry) {
  const actor = entry.actor;
  const oldValue = entry.oldValue;
  const newValue = entry.newValue;
  switch (entry.field) {
    case 'Status':
      if (!oldValue) {
        return `${actor} создал баг, статус «${statusText(newValue)}»`;
      }
      return `${actor}: статус «${statusText(oldValue)}» → «${statusText(newValue)}»`;
    case 'Priority':
      return `${actor}: ${changeText('приоритет', oldValue, newValue)}`;
    case 'PriorityBasis':
      return `${actor}: ${changeText('основание', oldValue && basisTexts[oldValue], basisTexts[newValue] || newValue)}`;
    case 'PriorityNote':
      return `${actor}: ${changeText('пояснение к основанию', oldValue, newValue)}`;
    case 'PlannedIn':
      return `${actor}: ${changeText('релиз', oldValue, newValue)}`;
    case 'Deadline':
      return `${actor}: ${changeText('дедлайн', isoToDisplay(oldValue), isoToDisplay(newValue))}`;
    case 'Assignee':
      return `${actor}: ${changeText('ответственный', oldValue, newValue)}`;
    case 'RejectionReason':
      return `${actor}: причина отклонения «${rejectionReasonText(newValue, null)}»`;
    case 'DuplicateOf':
      return `${actor}: дубликат ${newValue}`;
    case 'RejectionComment':
      return `${actor}: комментарий к отклонению «${newValue}»`;
    case 'FixedIn':
      return `${actor}: ${changeText('релиз исправления', oldValue, newValue)}`;
    case 'CodeChanges':
      return `${actor}: добавил ссылки ${newValue}`;
    case 'ReturnReason':
      return `${actor}: причина возврата «${newValue}»`;
    default:
      return `${actor}: ${entry.field} ${oldValue ? `${oldValue} → ` : ''}${newValue || ''}`.trim();
  }
}

function rejectionReasonText(reason, duplicateOf) {
  if (!reason) {
    return null;
  }
  if (reason === 'Duplicate') {
    return duplicateOf ? `Дубликат ${duplicateOf}` : 'Дубликат';
  }
  return rejectionTexts[reason] || reason;
}

function basisText(basis, note) {
  if (!basis) {
    return null;
  }
  const name = basisTexts[basis] || basis;
  return note ? `${name}: ${note}` : name;
}

function codeChangeLabel(change) {
  const tail = change.url.replace(/\/+$/, '').split('/').pop();
  if (change.kind === 'MergeRequest') {
    return /^\d+$/.test(tail) ? `!${tail}` : change.url;
  }
  return tail.length > 7 ? tail.slice(0, 7) : tail;
}

function mapBugListItem(item) {
  return {
    code: item.code,
    title: item.title,
    status: toClientStatus(item.status),
    priority: item.priority,
    severity: item.severity,
    assignee: item.assignee || null,
    deadline: isoToDisplay(item.deadline),
    fixedIn: item.fixedIn || null,
    overdue: item.isOverdue
  };
}

function mapComment(comment) {
  return {
    id: comment.id,
    author: comment.author,
    when: formatStamp(comment.createdAt),
    text: comment.text
  };
}

function lastHistoryEntry(history, field, newValue) {
  const found = history.filter((item) => item.field === field && item.newValue === newValue);
  return found.length > 0 ? found[found.length - 1] : null;
}

function mapBugDetails(data, projectKey) {
  const status = toClientStatus(data.status);
  const history = data.history || [];
  const submitted = lastHistoryEntry(history, 'Status', 'InReview');
  const closed = lastHistoryEntry(history, 'Status', 'Closed');
  const notFixed = (data.verifications || []).filter((item) => item.result === 'NotFixed');
  const rework = notFixed.length > 0 ? notFixed[notFixed.length - 1] : null;
  const attachmentBase = `/api/projects/${encodeURIComponent(projectKey)}/bugs/${encodeURIComponent(data.code)}/attachments`;

  return {
    code: data.code,
    title: data.title,
    status: status,
    priority: data.priority,
    severity: data.severity,
    assignee: data.assignee || null,
    author: data.author,
    createdAt: formatMoment(data.createdAt),
    basis: basisText(data.priorityBasis, data.priorityNote),
    priorityBasis: data.priorityBasis || null,
    priorityNote: data.priorityNote || '',
    planRelease: data.plannedIn || null,
    deadline: isoToDisplay(data.deadline),
    fixRelease: data.fixedIn || null,
    foundIn: data.foundIn || null,
    description: data.description,
    steps: data.steps || [],
    expected: data.expectedResult,
    actual: data.actualResult,
    overdue: data.isOverdue,
    rejectReason: rejectionReasonText(data.rejectionReason, data.duplicateOf),
    rejectComment: data.rejectionComment || null,
    returnCount: data.returnCount,
    attachments: (data.attachments || []).map((file) => ({
      id: file.id,
      name: file.fileName,
      size: formatFileSize(file.sizeBytes),
      url: `${attachmentBase}/${encodeURIComponent(file.id)}`
    })),
    links: (data.codeChanges || []).map((change) => ({
      id: change.url,
      label: codeChangeLabel(change),
      title: codeChangeTexts[change.kind] || change.kind
    })),
    comments: (data.comments || []).map(mapComment),
    history: history.map((item) => ({ when: formatStamp(item.changedAt), text: historyText(item) })),
    submittedBy: submitted ? submitted.actor : null,
    submittedAt: submitted ? formatMoment(submitted.changedAt) : null,
    closedBy: closed ? closed.actor : null,
    closedAt: closed ? formatMoment(closed.changedAt) : null,
    reworkBy: rework ? rework.tester : null,
    reworkAt: rework ? formatMoment(rework.verifiedAt) : null,
    reworkReason: rework ? rework.returnReason : null,
    allowedActions: data.allowedActions || []
  };
}

async function bugsUrl() {
  const project = await getProject();
  return `/api/projects/${encodeURIComponent(project.key)}/bugs`;
}

async function getBugs(filter, query) {
  const params = new URLSearchParams();
  if (filter && filter !== 'All') {
    params.set('filter', filter);
  }
  if (typeof query === 'string' && query !== '') {
    params.set('query', query);
  }
  const queryString = params.toString();
  const url = await bugsUrl();
  const result = await authorizedRequest('GET', queryString ? `${url}?${queryString}` : url);
  if (!result.ok) {
    throw new Error(result.error);
  }
  return result.data.map(mapBugListItem);
}

async function getBug(bugCode) {
  const project = await getProject();
  const result = await authorizedRequest('GET', `/api/projects/${encodeURIComponent(project.key)}/bugs/${encodeURIComponent(bugCode)}`);
  if (result.status === 404) {
    return null;
  }
  if (!result.ok) {
    throw new Error(result.error);
  }
  return mapBugDetails(result.data, project.key);
}

async function findSimilar(title) {
  if (!title || title.trim() === '') {
    return [];
  }
  const result = await authorizedRequest('GET', `${await bugsUrl()}/similar?title=${encodeURIComponent(title.trim())}`);
  if (!result.ok) {
    return [];
  }
  return result.data.map(mapBugListItem);
}

async function suggestPriority(severity) {
  const result = await authorizedRequest('GET', `/api/suggestions/priority?severity=${encodeURIComponent(severity)}`);
  if (!result.ok) {
    throw new Error(result.error);
  }
  return result.data.priority;
}

async function checkAttachment(fileName, sizeBytes) {
  const allowed = ['png', 'jpg', 'jpeg', 'log', 'txt'];
  const extension = fileName.split('.').pop().toLowerCase();
  if (!allowed.includes(extension)) {
    return 'bad-type';
  }
  if (sizeBytes === 0) {
    return 'empty';
  }
  if (sizeBytes > 10 * 1024 * 1024) {
    return 'too-big';
  }
  return 'ok';
}

async function createBug(newBug) {
  const project = await getProject();
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/bugs`, {
    title: newBug.title,
    description: newBug.description,
    steps: newBug.steps,
    expectedResult: newBug.expected,
    actualResult: newBug.actual,
    severity: newBug.severity,
    priority: newBug.priority,
    foundIn: newBug.foundIn || null
  });
  if (!result.ok) {
    return result.error;
  }

  const bug = mapBugDetails(result.data, project.key);
  bug.attachmentErrors = [];
  for (const file of newBug.attachments || []) {
    const upload = await uploadAttachment(`/api/projects/${encodeURIComponent(project.key)}/bugs/${encodeURIComponent(bug.code)}/attachments`, file);
    if (!upload.ok) {
      bug.attachmentErrors.push(`${file.name}: ${upload.error}`);
    }
  }
  return bug;
}

async function addComment(bugCode, text) {
  const project = await getProject();
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/bugs/${encodeURIComponent(bugCode)}/comments`, { text: text });
  if (!result.ok) {
    return result.error;
  }
  return mapComment(result.data);
}

async function postBugAction(bugCode, action, body, success) {
  const project = await getProject();
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/bugs/${encodeURIComponent(bugCode)}/${action}`, body);
  if (result.ok) {
    return success;
  }
  return result.error;
}

async function planBug(bugCode, plan) {
  if (plan.basis === 'Other' && plan.note === '') {
    return 'note-required';
  }
  const deadline = parseDate(plan.deadline);
  if (deadline === null) {
    return 'deadline-format';
  }
  return postBugAction(bugCode, 'plan', {
    priority: plan.priority,
    basis: plan.basis,
    note: plan.note,
    release: plan.release,
    deadline: displayToIso(deadline),
    assigneeUserId: plan.assignee || null
  }, 'planned');
}

async function rejectBug(bugCode, reject) {
  if (reject.reason === 'Duplicate' && reject.duplicateOf === '') {
    return 'duplicate-required';
  }
  if (reject.reason === 'Other' && reject.comment === '') {
    return 'comment-required';
  }
  return postBugAction(bugCode, 'reject', {
    reason: reject.reason,
    duplicateOf: reject.reason === 'Duplicate' ? reject.duplicateOf : null,
    comment: reject.comment
  }, 'rejected');
}

async function assignBug(bugCode, userId) {
  return postBugAction(bugCode, 'assign', { userId: userId }, 'assigned');
}

async function takeBug(bugCode) {
  return postBugAction(bugCode, 'take', undefined, 'taken');
}

async function submitFix(bugCode, fix) {
  if (fix.release === '' || fix.links.length === 0) {
    return 'incomplete';
  }
  return postBugAction(bugCode, 'submit', {
    release: fix.release,
    links: fix.links,
    comment: fix.comment
  }, 'submitted');
}

async function verifyFix(bugCode, check) {
  if (check.result === 'NotFixed' && check.reason === '') {
    return 'reason-required';
  }
  return postBugAction(bugCode, 'verify', {
    result: check.result,
    release: check.result === 'Fixed' ? check.release || null : null,
    reason: check.result === 'NotFixed' ? check.reason : null
  }, 'saved');
}

const clientRoles = { lead: 'Teamlead', developer: 'Developer', tester: 'Tester' };

async function getMembers() {
  const project = await getProject();
  const result = await authorizedRequest('GET', `/api/projects/${encodeURIComponent(project.key)}/members`);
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
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/members`, {
    email: email,
    role: clientRoles[role]
  });
  if (result.ok) {
    return 'added';
  }
  if (result.error === 'Этот пользователь уже участник проекта.') {
    return 'exists';
  }
  return result.error;
}

async function changeMemberRole(userId, role) {
  const project = await getProject();
  const result = await authorizedRequest('PUT', `/api/projects/${encodeURIComponent(project.key)}/members/${encodeURIComponent(userId)}/role`, {
    role: clientRoles[role]
  });
  if (result.ok) {
    return 'changed';
  }
  return result.error;
}

async function removeMember(userId) {
  const project = await getProject();
  const result = await authorizedRequest('DELETE', `/api/projects/${encodeURIComponent(project.key)}/members/${encodeURIComponent(userId)}`);
  if (result.ok) {
    return 'removed';
  }
  return result.error;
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
  const result = await authorizedRequest('GET', `/api/projects/${encodeURIComponent(project.key)}/releases`);
  if (!result.ok) {
    throw new Error(result.error);
  }
  const list = await getBugs();
  return result.data.map(mapRelease).map((release) => {
    const fixed = list.filter((bug) => bug.status === 'Closed' && bug.fixedIn === release.version);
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

async function releaseVersion(version) {
  const project = await getProject();
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/releases/${encodeURIComponent(version)}/release`);
  return result.ok ? 'released' : result.error;
}

async function addRelease(version, date) {
  if (!version) {
    return 'version-required';
  }
  if (!/^[0-9]+\.[0-9]+(\.[0-9]+)?$/.test(version)) {
    return 'version-format';
  }
  let dueDate = null;
  if (date) {
    const parsed = parseDate(date);
    if (!parsed) {
      return 'date-format';
    }
    dueDate = displayToIso(parsed);
  }
  const project = await getProject();
  const result = await authorizedRequest('POST', `/api/projects/${encodeURIComponent(project.key)}/releases`, {
    version: version,
    dueDate: dueDate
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
