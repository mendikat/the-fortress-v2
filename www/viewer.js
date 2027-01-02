// Amplía las capturas sin salir de la página. Sin JavaScript, el enlace abre la imagen.
{
  const get = id => document.getElementById(id);
  const viewer = get('viewer');
  const large = get('large');
  const links = [...document.querySelectorAll('figure a')];
  let at = 0;

  const show = n => {
    at = (n + links.length) % links.length;
    large.src = links[at].href;
    large.alt = links[at].querySelector('img').alt;
    get('caption').textContent = large.alt;
  };
  links.forEach((link, n) => link.addEventListener('click', e => {
    if (e.ctrlKey || e.metaKey || e.shiftKey) return;
    e.preventDefault();
    show(n);
    viewer.showModal();
  }));
  get('prev').addEventListener('click', () => show(at - 1));
  get('next').addEventListener('click', () => show(at + 1));
  get('close').addEventListener('click', () => viewer.close());
  viewer.addEventListener('keydown', e => {
    if (e.key === 'ArrowLeft') show(at - 1);
    if (e.key === 'ArrowRight') show(at + 1);
  });
  // un clic fuera de la imagen también cierra
  viewer.addEventListener('click', e => { if (e.target === viewer) viewer.close(); });

  // «Ver el vídeo» baja hasta él y lo pone en marcha
  get('play').addEventListener('click', () => get('video').play().catch(() => {}));
}
