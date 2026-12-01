class BugListPage {
  constructor() {
    this.chips = document.querySelectorAll('[data-filter]');
    this.emptyRow = document.querySelector('#no-bugs');

    this.chips.forEach((chip) => {
      chip.addEventListener('click', (e) => {
        e.preventDefault();
        this.selectChip(chip);
      });
    });

    this.load();
  }

  async load() {
    const list = await getBugs();
    this.renderRows(list);
    this.rows = document.querySelectorAll('#bug-rows tr[data-filters]');
  }

  renderRows(list) {
    list.forEach((bug) => {
      const row = document.createElement('tr');
      row.dataset.filters = this.getFilters(bug);

      let code = bug.code;
      let title = bug.title;
      if (bug.page) {
        row.classList.add('clickable');
        code = `<a class="rowlink" href="${bug.page}">${bug.code}</a>`;
        title = `<a class="rowlink" href="${bug.page}">${bug.title}</a>`;
      }

      let deadline = `<td>${bug.deadline}</td>`;
      if (bug.overdue) {
        row.classList.add('overdue');
        deadline = `<td class="overdue-text">${bug.deadline} · просрочен</td>`;
      }

      const status = statuses[bug.status];

      row.innerHTML = `
        <td class="code">${code}</td>
        <td>${title}</td>
        <td><span class="prio ${bug.priority.toLowerCase()}">${bug.priority}</span></td>
        <td><span class="badge ${status.css}">${status.name}</span></td>
        <td>${bug.assignee || '—'}</td>
        ${deadline}
      `;

      this.emptyRow.before(row);
    });
  }

  getFilters(bug) {
    let filters = 'All';
    if (bug.assignee === currentUser) {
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

    let count = 0;
    this.rows.forEach((row) => {
      if (row.dataset.filters.includes(chip.dataset.filter)) {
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
