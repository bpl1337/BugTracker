class MembersPage {
  constructor() {
    this.rows = document.querySelector('#members-body');
    this.count = document.querySelector('#members-count');
    this.roles = { tester: 'Тестировщик', developer: 'Разработчик' };

    this.load();
  }

  async load() {
    let members;
    try {
      this.me = await getCurrentUser();
      document.querySelector('#member-add').classList.toggle('is-hidden', this.me.role !== 'lead');
      members = await getMembers();
    } catch (error) {
      this.showError(`Не удалось загрузить участников: ${error.message}`);
      return;
    }
    if (this.me.role !== 'lead') {
      document.querySelector('#members-body').closest('table').querySelector('thead th:last-child').remove();
    }
    members.forEach((member) => this.renderRow(member));
    this.count.textContent = members.length;
  }

  showError(text) {
    const row = document.createElement('tr');
    const cell = document.createElement('td');
    cell.colSpan = 3;
    cell.textContent = text;
    row.append(cell);
    this.rows.append(row);
  }

  renderRow(member) {
    const row = document.createElement('tr');
    const avatarClass = member.role === 'lead' ? 'avatar dark' : 'avatar';
    row.innerHTML = `
      <td><div class="person"><span class="${avatarClass}"></span><div><div class="nm"><b></b></div><div class="em"></div></div></div></td>
      <td></td>
      <td></td>
    `;
    row.querySelector('.person span').textContent = member.name[0].toUpperCase();
    row.querySelector('b').textContent = `${member.name} ${member.surname}`;
    row.querySelector('.em').textContent = member.email;

    if (this.me.role !== 'lead') {
      row.children[2].remove();
      row.children[1].textContent = member.roleName;
    } else if (member.role === 'lead') {
      const label = member.email === this.me.email ? 'Тимлид · это вы' : 'Тимлид';
      row.children[1].innerHTML = `<span class="tag-gray">${label}</span>`;
    } else {
      row.children[1].append(this.createRoleSelect(member));
      row.children[2].append(this.createDeleteButton(member, row));
    }

    this.rows.append(row);
  }

  createRoleSelect(member) {
    const select = document.createElement('select');
    select.className = 'select u-w-260px';
    Object.keys(this.roles).forEach((role) => {
      const option = document.createElement('option');
      option.value = role;
      option.textContent = this.roles[role];
      select.append(option);
    });
    select.value = member.role;
    select.addEventListener('change', async () => {
      const result = await changeMemberRole(member.userId, select.value);
      if (result !== 'changed') {
        alert(result);
        select.value = member.role;
      } else {
        member.role = select.value;
      }
    });
    return select;
  }

  createDeleteButton(member, row) {
    const button = document.createElement('a');
    button.href = '#';
    button.className = 'member-del';
    button.title = 'Удалить';
    button.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#d92d20" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/></svg>';
    button.addEventListener('click', async (e) => {
      e.preventDefault();
      if (!confirm(`Удалить ${member.name} из проекта?`)) {
        return;
      }
      const result = await removeMember(member.userId);
      if (result !== 'removed') {
        alert(result);
        return;
      }
      row.remove();
      this.count.textContent = this.rows.querySelectorAll('tr').length;
    });
    return button;
  }
}

new MembersPage();
