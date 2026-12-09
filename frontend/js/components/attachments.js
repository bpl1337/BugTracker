class Attachments {
  constructor(zone) {
    this.zone = zone;
    this.chips = zone.querySelector('.file-chips');
    this.pick = zone.querySelector('a.link');

    this.input = document.createElement('input');
    this.input.type = 'file';
    this.input.multiple = true;
    this.input.accept = '.png,.jpg,.jpeg,.log,.txt';
    this.input.classList.add('is-hidden');
    zone.append(this.input);

    this.error = document.createElement('div');
    this.error.className = 'err is-hidden';
    zone.append(this.error);

    this.chips.querySelectorAll('.file-chip').forEach((chip) => this.setupChip(chip));

    this.pick.addEventListener('click', (e) => {
      e.preventDefault();
      this.input.click();
    });
    this.input.addEventListener('change', () => {
      this.addFiles([...this.input.files]);
      this.input.value = '';
    });

    zone.addEventListener('dragover', (e) => {
      e.preventDefault();
      zone.classList.add('dragover');
    });
    zone.addEventListener('dragleave', () => zone.classList.remove('dragover'));
    zone.addEventListener('drop', (e) => {
      e.preventDefault();
      zone.classList.remove('dragover');
      this.addFiles([...e.dataTransfer.files]);
    });
  }

  setupChip(chip) {
    chip.querySelector('.x').addEventListener('click', (e) => {
      e.preventDefault();
      chip.remove();
    });
  }

  async addFiles(files) {
    const errors = [];

    for (const file of files) {
      const result = await checkAttachment(file.name, file.size);
      if (this.hasFile(file)) {
        errors.push(`${file.name}: этот файл уже добавлен`);
      } else if (result === 'ok') {
        this.addChip(file);
      } else if (result === 'bad-type') {
        errors.push(`${file.name}: можно только PNG, JPG, LOG или TXT`);
      } else if (result === 'empty') {
        errors.push(`${file.name}: файл пустой`);
      } else {
        errors.push(`${file.name}: файл больше 10 МБ`);
      }
    }

    this.error.textContent = errors.join('. ');
    if (errors.length === 0) {
      this.error.classList.add('is-hidden');
    } else {
      this.error.classList.remove('is-hidden');
    }
  }

  hasFile(file) {
    return [...this.chips.querySelectorAll('.file-chip')].some((chip) => chip.file
      && chip.file.name === file.name
      && chip.file.size === file.size
      && chip.file.lastModified === file.lastModified);
  }

  addChip(file) {
    const chip = document.createElement('span');
    chip.file = file;
    chip.className = 'file-chip';
    chip.innerHTML = '<span class="sz"></span><a class="x" href="#">✕</a>';
    chip.prepend(file.name + ' ');
    chip.querySelector('.sz').textContent = formatFileSize(file.size);
    this.chips.append(chip);
    this.setupChip(chip);
  }
}

document.querySelectorAll('.dropzone').forEach((zone) => new Attachments(zone));
