// Toujours la dernière version publiée du launcher. L'ancien nom de fichier reste valable pour les liens déjà partagés.
const VERS = 'https://github.com/palyex/experiment-launcher/releases/latest/download/'
const a = document.getElementById('dl'); a.href = VERS + 'Experiment-Launcher-Setup.exe'; a.textContent = 'Télécharger le launcher'; a.removeAttribute('aria-disabled')
fetch('https://api.github.com/repos/palyex/experiment-launcher/releases/latest').then(r => r.json()).then(r => { if (r.assets.some(x => x.name === 'VYRA-Setup.exe')) a.href = VERS + 'VYRA-Setup.exe' }).catch(() => {})
