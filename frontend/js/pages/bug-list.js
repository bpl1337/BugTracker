class BugListPage {
  constructor() {
    this.chips = document.querySelectorAll('[data-filter]');
    this.emptyRow = document.querySelector('#no-bugs');
    this.search = document.querySelector('#bug-search');
    this.filter = 'All';
    this.requestId = 0;
    this.timer = null;

    this.chips.forEach((chip) => {
      chip.addEventListener('click', (e) => {
        e.preventDefault();
        this.selectChip(chip);
      });
    });

    this.search.addEventListener('input', () => {
      clearTimeout(this.timer);
      this.timer = setTimeout(() => this.applyFilters(), 300);
    });

    this.load();
  }

  async load() {
    const requestId = ++this.requestId;
    let list;
    try {
      const [me, bugs] = await Promise.all([getCurrentUser(), getBugs()]);
      list = bugs;
      document.querySelector('#bug-add').classList.toggle('is-hidden', me.role !== 'tester');
    } catch (error) {
      document.querySelector('#bug-summary').textContent = '';
      if (requestId === this.requestId) {
        this.showEmpty(`Не удалось загрузить баги: ${error.message}`);
      }
      return;
    }
    this.updateCounts(list);
    if (requestId === this.requestId) {
      this.updateSummary(list);
      this.renderRows(list);
      this.emptyRow.classList.toggle('is-hidden', list.length > 0);
    }
  }

  showEmpty(text) {
    this.emptyRow.firstElementChild.textContent = text;
    this.emptyRow.classList.remove('is-hidden');
  }

  renderRows(list) {
    list.forEach((bug) => {
      const row = document.createElement('tr');
      const safeCode = this.escape(bug.code);
      const safeTitle = this.escape(bug.title);
      const safeAssignee = this.escape(bug.assignee || '—');

      const link = `bug.html?id=${encodeURIComponent(bug.code)}`;
      row.classList.add('clickable');
      const code = `<a class="rowlink" href="${link}">${safeCode}</a>`;
      const title = `<a class="rowlink" href="${link}">${safeTitle}</a>`;

      const shortDeadline = bug.deadline ? bug.deadline.slice(0, 5) : '—';
      let deadline = `<td>${shortDeadline}</td>`;
      if (bug.overdue) {
        row.classList.add('overdue');
        deadline = `<td class="overdue-text">${shortDeadline} · просрочен</td>`;
      }

      const status = statuses[bug.status];

      row.innerHTML = `
        <td class="code">${code}</td>
        <td>${title}</td>
        <td><span class="prio ${bug.priority.toLowerCase()}">${bug.priority}</span></td>
        <td><span class="badge ${status.css}">${status.name}</span></td>
        <td>${safeAssignee}</td>
        ${deadline}
      `;

      this.emptyRow.before(row);
    });
  }

  updateCounts(list) {
    const overdue = list.filter((bug) => bug.overdue);
    document.querySelector('#bugs-count').textContent = list.length;
    document.querySelector('#overdue-count').textContent = overdue.length;
  }

  updateSummary(list) {
    const overdue = list.filter((bug) => bug.overdue);
    const bugWord = this.plural(list.length, 'баг', 'бага', 'багов');
    const lateWord = this.plural(overdue.length, 'просрочен', 'просрочены', 'просрочено');
    let summary = `${list.length} ${bugWord}, из них ${overdue.length} ${lateWord}`;
    if (list.length === 0) {
      summary = 'Багов не найдено';
    } else if (overdue.length === 0) {
      summary = `${list.length} ${bugWord}`;
    }
    document.querySelector('#bug-summary').textContent = summary;
  }

  plural(n, one, few, many) {
    const last = n % 10;
    const lastTwo = n % 100;
    if (last === 1 && lastTwo !== 11) {
      return one;
    }
    if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) {
      return few;
    }
    return many;
  }

  escape(text) {
    return String(text)
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;')
      .replaceAll('"', '&quot;')
      .replaceAll("'", '&#39;');
  }

  selectChip(chip) {
    this.chips.forEach((item) => item.classList.remove('active'));
    chip.classList.add('active');
    this.filter = chip.dataset.filter;
    this.applyFilters();
  }

  async applyFilters() {
    clearTimeout(this.timer);
    const requestId = ++this.requestId;
    const query = this.search.value.trim();
    let list;
    try {
      list = await getBugs(this.filter, query);
    } catch (error) {
      if (requestId === this.requestId) {
        this.clearRows();
        document.querySelector('#bug-summary').textContent = '';
        this.showEmpty(`Не удалось загрузить баги: ${error.message}`);
      }
      return;
    }
    if (requestId !== this.requestId) {
      return;
    }
    this.clearRows();
    this.updateSummary(list);
    this.renderRows(list);
    this.emptyRow.firstElementChild.textContent = query || this.filter !== 'All' ? 'Ничего не найдено' : 'Багов нет';
    this.emptyRow.classList.toggle('is-hidden', list.length > 0);
  }

  clearRows() {
    document.querySelectorAll('#bug-rows tr:not(#no-bugs)').forEach((row) => row.remove());
  }
}

new BugListPage();
