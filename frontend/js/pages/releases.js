class ReleasesPage {
  constructor() {
    this.closeButton = document.querySelector('#banner-close');
    this.banner = this.closeButton.closest('.banner');
    this.rows = document.querySelector('#releases-body');
    this.count = document.querySelector('#releases-count');
    this.statuses = {
      Released: { name: 'Выпущен', css: 'st-released' },
      Planning: { name: 'Планируется', css: 'st-planning' }
    };

    this.closeButton.addEventListener('click', (e) => {
      e.preventDefault();
      this.banner.classList.add('is-hidden');
    });

    this.load();
  }

  async load() {
    getCurrentUser()
      .then((me) => {
        document.querySelector('#release-add').classList.toggle('is-hidden', me.role !== 'lead');
      })
      .catch(() => {});

    if (new URLSearchParams(location.search).get('created') === '1') {
      const project = await getProject();
      this.banner.querySelector('b').textContent = project.name;
      this.banner.classList.remove('is-hidden');
    }

    let releases;
    try {
      releases = await getReleases();
    } catch (error) {
      const empty = document.querySelector('#no-releases');
      empty.firstElementChild.textContent = `Не удалось загрузить релизы: ${error.message}`;
      empty.classList.remove('is-hidden');
      return;
    }
    releases.forEach((release) => this.renderRow(release));
    this.count.textContent = releases.length;
    document.querySelector('#no-releases').classList.toggle('is-hidden', releases.length > 0);
  }

  renderRow(release) {
    const status = this.statuses[release.status];
    const row = document.createElement('tr');
    row.innerHTML = `
      <td><b></b></td>
      <td></td>
      <td><span class="badge ${status.css}">${status.name}</span></td>
      <td class="muted"></td>
    `;
    row.querySelector('b').textContent = release.version;
    if (release.date && release.status === 'Planning') {
      row.children[1].textContent = `до ${release.date}`;
    } else if (release.date) {
      row.children[1].textContent = release.date;
    } else {
      row.children[1].textContent = 'дата не задана';
      row.children[1].classList.add('muted');
    }
    row.children[3].textContent = release.fixed;
    document.querySelector('#no-releases').before(row);
  }
}

new ReleasesPage();
