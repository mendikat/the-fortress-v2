// Amplía las capturas sin salir de la página. Sin JavaScript, el enlace abre la imagen.
{
  const visor = document.getElementById('visor');
  const grande = document.getElementById('grande');
  const leyenda = document.getElementById('leyenda');

  for (const enlace of document.querySelectorAll('figure a')) {
    enlace.addEventListener('click', e => {
      if (e.ctrlKey || e.metaKey || e.shiftKey) return;
      e.preventDefault();
      grande.src = enlace.href;
      grande.alt = enlace.querySelector('img').alt;
      leyenda.textContent = enlace.parentElement.querySelector('figcaption').textContent;
      visor.showModal();
    });
  }
  // un clic fuera de la imagen también cierra
  visor.addEventListener('click', e => { if (e.target === visor) visor.close(); });
}
