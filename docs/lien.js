// Toujours la dernière version publiée du launcher.
const LIEN = 'https://github.com/palyex/experiment-launcher/releases/latest/download/Experiment-Launcher-Setup.exe'
if (LIEN) { const a = document.getElementById('dl'); a.href = LIEN; a.textContent = 'Télécharger le launcher'; a.removeAttribute('aria-disabled') }
