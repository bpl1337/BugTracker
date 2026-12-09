class Header {
  constructor() {
    this.bar = document.querySelector('.topbar');
    this.user = this.bar.querySelector('.user');

    this.buildMenu();
    this.bell = this.bar.querySelector('.bell');
    if (this.bell) {
      this.buildBellMenu();
      this.bell.addEventListener('click', (e) => this.toggleBell(e));
    }
    this.user.title = 'Меню пользователя';
    this.user.setAttribute('aria-haspopup', 'menu');
    this.user.setAttribute('aria-expanded', 'false');

    this.user.addEventListener('click', (e) => this.toggleMenu(e));
    document.addEventListener('click', (e) => {
      if (!this.menu.contains(e.target)) {
        this.closeMenu();
      }
      if (this.bellMenu && !this.bellMenu.contains(e.target)) {
        this.closeBell();
      }
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') {
        this.closeMenu();
        this.closeBell();
      }
    });

    this.load();
  }

  buildMenu() {
    this.menu = document.createElement('div');
    this.menu.className = 'user-menu is-hidden';
    this.menu.setAttribute('role', 'menu');

    this.menuName = document.createElement('b');
    this.menuEmail = document.createElement('div');
    this.menuEmail.className = 'email';
    const who = document.createElement('div');
    who.className = 'who';
    who.append(this.menuName, this.menuEmail);

    const logoutLink = document.createElement('a');
    logoutLink.className = 'logout';
    logoutLink.href = this.user.href;
    logoutLink.textContent = 'Выйти';
    logoutLink.setAttribute('role', 'menuitem');
    logoutLink.addEventListener('click', (e) => this.logout(e));

    this.menu.append(who, logoutLink);
    this.bar.append(this.menu);
  }

  toggleMenu(e) {
    e.preventDefault();
    e.stopPropagation();
    if (this.menu.classList.contains('is-hidden')) {
      this.closeBell();
      this.menu.classList.remove('is-hidden');
      this.user.setAttribute('aria-expanded', 'true');
    } else {
      this.closeMenu();
    }
  }

  closeMenu() {
    this.menu.classList.add('is-hidden');
    this.user.setAttribute('aria-expanded', 'false');
  }

  buildBellMenu() {
    this.bellMenu = document.createElement('div');
    this.bellMenu.className = 'user-menu notif-menu is-hidden';
    this.bellMenu.setAttribute('role', 'menu');
    this.bell.setAttribute('aria-haspopup', 'menu');
    this.bell.setAttribute('aria-expanded', 'false');
    this.bar.append(this.bellMenu);
  }

  async toggleBell(e) {
    e.preventDefault();
    e.stopPropagation();
    if (!this.bellMenu.classList.contains('is-hidden')) {
      this.closeBell();
      return;
    }
    this.closeMenu();
    this.bellMenu.classList.remove('is-hidden');
    this.bell.setAttribute('aria-expanded', 'true');
    this.renderNotifications(await getNotifications());
  }

  closeBell() {
    if (this.bellMenu) {
      this.bellMenu.classList.add('is-hidden');
      this.bell.setAttribute('aria-expanded', 'false');
    }
  }

  renderNotifications(list) {
    this.bellMenu.replaceChildren();
    if (list.length === 0) {
      const empty = document.createElement('div');
      empty.className = 'notif-empty';
      empty.textContent = 'Уведомлений нет';
      this.bellMenu.append(empty);
      return;
    }
    list.forEach((item) => {
      const link = document.createElement('a');
      link.className = item.isRead ? 'notif' : 'notif unread';
      link.href = `/pages/bugs/bug.html?id=${encodeURIComponent(item.bugCode)}`;
      link.setAttribute('role', 'menuitem');
      const text = document.createElement('div');
      text.textContent = item.text;
      const when = document.createElement('div');
      when.className = 'when';
      when.textContent = item.when;
      link.append(text, when);
      link.addEventListener('click', () => setStoredProjectKey(item.projectKey));
      this.bellMenu.append(link);
    });
  }

  async load() {
    const me = await getCurrentUser();
    this.user.querySelector('.avatar').textContent = me.name[0].toUpperCase();
    this.user.querySelector('.name').textContent = me.name;
    this.menuName.textContent = me.name;
    this.menuEmail.textContent = me.email;
    const role = this.user.querySelector('.role');
    if (role) {
      role.textContent = me.roleName[0].toUpperCase() + me.roleName.slice(1);
    }

    const project = this.bar.querySelector('.project');
    if (project) {
      const data = await getProject();
      project.firstChild.textContent = data.name;
      project.querySelector('.keybox').textContent = data.key;
    }

    const tabs = document.querySelector('.tabs');
    if (tabs) {
      const counts = await getCounts();
      this.setCount(tabs, 'bugs.html', counts.bugs);
      this.setCount(tabs, 'releases.html', counts.releases);
      this.setCount(tabs, 'members.html', counts.members);
    }

    const bell = this.bar.querySelector('.bell .count');
    if (bell) {
      const unread = await getUnreadCount();
      bell.textContent = unread;
      bell.classList.toggle('is-hidden', unread === 0);
    }
  }

  setCount(tabs, page, count) {
    const tab = [...tabs.querySelectorAll('a')].find((link) => link.getAttribute('href').endsWith(page));
    if (tab) {
      tab.querySelector('.n').textContent = count;
    }
  }

  async logout(e) {
    e.preventDefault();
    const loginPage = e.currentTarget.href;
    await logout();
    location.href = loginPage;
  }
}

new Header();
