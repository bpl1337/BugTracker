class ReleasesPage {
  constructor() {
    this.closeButton = document.querySelector('#banner-close');
    this.banner = this.closeButton.closest('.banner');
    this.rows = document.querySelector('#releases-body');
    this.count = document.querySelector('#releases-count');
    this.emptyRow = document.querySelector('#no-releases');
    this.isLead = false;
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
    let releases;
    try {
      const me = await getCurrentUser();
      this.isLead = me.role === 'lead';
      document.querySelector('#release-add').classList.toggle('is-hidden', !this.isLead);

      if (new URLSearchParams(location.search).get('created') === '1') {
        const project = await getProject();
        this.banner.querySelector('b').textContent = project.name;
        this.banner.classList.remove('is-hidden');
      }

      releases = await getReleases();
    } catch (error) {
      this.showEmpty(`Не удалось загрузить релизы: ${error.message}`);
      return;
    }
    this.render(releases);
  }

  render(releases) {
    this.clearRows();
    releases.forEach((release) => this.renderRow(release));
    this.count.textContent = releases.length;
    this.emptyRow.classList.toggle('is-hidden', releases.length > 0);
  }

  showEmpty(text) {
    this.emptyRow.firstElementChild.textContent = text;
    this.emptyRow.classList.remove('is-hidden');
  }

  renderRow(release) {
    const status = this.statuses[release.status];
    const row = document.createElement('tr');
    row.innerHTML = `
      <td><b></b></td>
      <td></td>
      <td><span class="badge ${status.css}">${status.name}</span></td>
      <td class="muted"></td>
      <td></td>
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
    if (this.isLead && release.status === 'Planning') {
      const button = document.createElement('a');
      button.className = 'btn secondary';
      button.href = '#';
      button.textContent = 'Выпустить';
      button.addEventListener('click', (e) => this.release(e, button, release.version));
      row.children[4].append(button);
    }
    this.emptyRow.before(row);
  }

  async release(e, button, version) {
    e.preventDefault();
    if (!confirm(`Выпустить релиз ${version}? Отменить это нельзя, в него больше нельзя будет планировать баги.`)) {
      return;
    }
    await runBusy(button, async () => {
      const result = await releaseVersion(version);
      if (result !== 'released') {
        this.showRowError(button.parentElement, result);
        try {
          this.render(await getReleases());
          const row = [...this.rows.querySelectorAll('tr:not(#no-releases)')]
            .find((item) => item.querySelector('b').textContent === version);
          if (row) {
            this.showRowError(row.children[4], result);
          }
        } catch (error) {
          this.showRowError(button.parentElement, `${result} (список не обновлён: ${error.message})`);
        }
        return;
      }
      try {
        this.render(await getReleases());
      } catch (error) {
        this.clearRows();
        this.showEmpty(`Не удалось загрузить релизы: ${error.message}`);
      }
    });
  }

  clearRows() {
    this.rows.querySelectorAll('tr:not(#no-releases)').forEach((row) => row.remove());
  }

  showRowError(cell, text) {
    let message = cell.querySelector('.err');
    if (!message) {
      message = document.createElement('div');
      message.className = 'err';
      cell.append(message);
    }
    message.textContent = text;
  }
}

new ReleasesPage();
