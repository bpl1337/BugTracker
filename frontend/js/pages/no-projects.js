getCurrentProject()
  .then((project) => {
    if (project && !project.denied) {
      location.replace('../bugs/bugs.html');
    }
  })
  .catch(() => {});
