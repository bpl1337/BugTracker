class ReleasesPage {
  constructor() {
    this.closeButton = document.querySelector('#banner-close');
    this.banner = this.closeButton.closest('.banner');
    this.addButton = document.querySelector('#release-add');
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
    this.addButton.addEventListener('click', (e) => this.add(e));

    this.load();
  }

  async load() {
    if (new URLSearchParams(location.search).get('created') === '1') {
      const project = await getProject();
      this.banner.querySelector('b').textContent = project.name;
      this.banner.classList.remove('is-hidden');
    }

    const releases = await getReleases();
    releases.forEach((release) => this.renderRow(release));
    this.count.textContent = releases.length;
  }

  renderRow(release) {
    const status = this.statuses[release.status];
    const row = document.createElement('tr');
    row.innerHTML = `
      <td><b></b></td>
      <td></td>
      <td><span class="badge ${status.css}">${status.name}</span></td>
      <td class="muted"></td>
      <td><a class="more" href="#">···</a></td>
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
    this.rows.append(row);
  }

  async add(e) {
    e.preventDefault();
    const release = await addRelease();
    this.renderRow(release);
    this.count.textContent = this.rows.querySelectorAll('tr').length;
  }
}

new ReleasesPage();
