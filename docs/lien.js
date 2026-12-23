// Rempli à la mise en ligne, quand l'installateur est vraiment disponible.
const LIEN = ''
if (LIEN) { const a = document.getElementById('dl'); a.href = LIEN; a.textContent = 'Télécharger le launcher'; a.removeAttribute('aria-disabled') }
