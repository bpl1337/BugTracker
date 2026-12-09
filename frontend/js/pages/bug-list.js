class BugListPage {
  constructor() {
    this.chips = document.querySelectorAll('[data-filter]');
    this.emptyRow = document.querySelector('#no-bugs');
    this.search = document.querySelector('#bug-search');
    this.filter = 'All';

    this.chips.forEach((chip) => {
      chip.addEventListener('click', (e) => {
        e.preventDefault();
        this.selectChip(chip);
      });
    });

    this.load();
  }

  async load() {
    let list;
    try {
      list = await getBugs();
    } catch (error) {
      document.querySelector('#bug-summary').textContent = '';
      this.emptyRow.firstElementChild.textContent = `Не удалось загрузить баги: ${error.message}`;
      this.emptyRow.classList.remove('is-hidden');
      return;
    }
    this.me = (await getCurrentUser()).fullName;
    this.renderRows(list);
    this.updateCounts(list);
    this.rows = document.querySelectorAll('#bug-rows tr[data-filters]');
    this.search.addEventListener('input', () => this.applyFilters());
  }

  renderRows(list) {
    list.forEach((bug) => {
      const row = document.createElement('tr');
      row.dataset.filters = this.getFilters(bug);
      row.dataset.search = `${bug.code} ${bug.title}`.toLowerCase();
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
    const bugWord = this.plural(list.length, 'баг', 'бага', 'багов');
    const lateWord = this.plural(overdue.length, 'просрочен', 'просрочены', 'просрочено');
    document.querySelector('#bug-summary').textContent = `${list.length} ${bugWord}, из них ${overdue.length} ${lateWord}`;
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

  getFilters(bug) {
    let filters = 'All';
    if (bug.assignee === this.me) {
      filters += ' Mine';
    }
    if (bug.assignee === null) {
      filters += ' Free';
    }
    if (bug.status === 'New') {
      filters += ' NeedsTriage';
    }
    if (bug.status === 'Review') {
      filters += ' AwaitingReview';
    }
    if (bug.overdue) {
      filters += ' Overdue';
    }
    return filters;
  }

  selectChip(chip) {
    this.chips.forEach((item) => item.classList.remove('active'));
    chip.classList.add('active');
    this.filter = chip.dataset.filter;
    this.applyFilters();
  }

  applyFilters() {
    const query = this.search.value.trim().toLowerCase();

    let count = 0;
    this.rows.forEach((row) => {
      const fitsChip = row.dataset.filters.includes(this.filter);
      const fitsSearch = row.dataset.search.includes(query);
      if (fitsChip && fitsSearch) {
        row.classList.remove('is-hidden');
        count++;
      } else {
        row.classList.add('is-hidden');
      }
    });

    if (count === 0) {
      this.emptyRow.classList.remove('is-hidden');
    } else {
      this.emptyRow.classList.add('is-hidden');
    }
  }
}

new BugListPage();
