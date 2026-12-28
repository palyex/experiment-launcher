// Dessine les icônes et ombres de l'interface.
//   npm pack lucide-static && tar xzf lucide-static-*.tgz
//   node generer_icones.js package/icons        -> Assets/AIIndustry/UI/Images/{Icones,Applications,Ombre.png}
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
const lucide = process.argv[2], sortie = path.join(__dirname, '../Assets/AIIndustry/UI/Images');
const glyphes = `sun moon cloud cloud-sun cloud-moon cloud-rain cloud-lightning cloud-fog x minus square copy shopping-cart search lock truck check triangle-alert zap cpu memory-stick gpu power box circuit-board fan hard-drive cable star package play cloud-upload cloud-off wallet trash-2 plus arrow-left monitor layers image code mic message-square-text gauge sparkles info house folder-open wand-sparkles shopping-bag plug clock trending-up badge-check rotate-ccw log-out settings chevron-right thermometer snowflake receipt flame ethernet-port hand move pencil book-open landmark newspaper scale book-marked flower-2 camera shirt clapperboard car croissant gamepad-2 piggy-bank stethoscope utensils radio palette train-front lightbulb armchair door-closed brick-wall grid-2x2 handshake hourglass party-popper paint-roller users user-x gift disc-3 rainbow wrench circle-dot footprints crown glasses backpack scissors smile paw-print`.split(' ');
// Absents de Lucide, dessinés avec le même trait.
const propres = { pantalon: '<path d="M6 3h12l1.5 18h-5.6L12 10.5 10.1 21H4.5z"/><path d="M5.8 7h12.4"/><path d="M12 3v4"/>' };
// Une icône d'application = une plaque de couleur pleine et un objet simple, éclairé par le haut.
const plaque = (a, b, corps) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="256" height="256"><defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient><filter id="o" x="-30%" y="-30%" width="160%" height="170%"><feDropShadow dx="0" dy="3" stdDeviation="3" flood-color="#0a1024" flood-opacity=".32"/></filter></defs><rect x="6" y="6" width="116" height="116" rx="29" fill="url(#g)"/><path d="M35 7.2h58a27.8 27.8 0 0 1 27.8 27.8" fill="none" stroke="#fff" stroke-opacity=".35" stroke-width="1.6"/><g filter="url(#o)">${corps}</g></svg>`;
const applications = {
  Boutique: plaque('#ff8a63', '#e4512f', `<path d="M34 50h60l-5 44a8 8 0 0 1-8 7H47a8 8 0 0 1-8-7z" fill="#fff"/><path d="M49 57V43a15 15 0 0 1 30 0v14" fill="none" stroke="#fff" stroke-width="7" stroke-linecap="round"/><path d="M49 57v-7M79 57v-7" stroke="#e4512f" stroke-width="7" stroke-linecap="round"/><path d="M52 74c5 10 19 10 24 0" fill="none" stroke="#e4512f" stroke-width="6" stroke-linecap="round"/>`),
  Atelier: plaque('#4c7dff', '#2647d8', `<path d="M64 30 L92 46 V80 L64 97 L36 80 V46Z" fill="none" stroke="#fff" stroke-width="6" stroke-linejoin="round"/><path d="M64 63 36 46M64 63l28-17M64 63v34" stroke="#fff" stroke-width="6" stroke-linecap="round"/><g fill="#ffc36b"><circle cx="64" cy="30" r="9"/><circle cx="92" cy="80" r="9"/><circle cx="36" cy="80" r="9"/></g><circle cx="64" cy="63" r="11" fill="#fff"/>`),
  Terminal: plaque('#3a4356', '#171c29', `<path d="M36 44l20 19-20 19" fill="none" stroke="#7df0b2" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/><path d="M66 84h27" stroke="#fff" stroke-width="9" stroke-linecap="round"/>`),
  Moniteur: plaque('#2fc7a4', '#0c8a77', `<path d="M27 68h15l10-27 17 50 11-33 6 10h15" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`),
  Energie: plaque('#b6dc4a', '#6fa21c', `<path d="M71 26 38 70h22l-5 32 35-46H67z" fill="#fff" stroke="#fff" stroke-width="5" stroke-linejoin="round"/>`),
  Banque: plaque('#ffce63', '#ee9b1f', `<rect x="30" y="42" width="68" height="50" rx="10" fill="#fff"/><path d="M30 58h68" stroke="#ee9b1f" stroke-width="8"/><rect x="40" y="73" width="20" height="8" rx="4" fill="#ee9b1f"/><circle cx="84" cy="77" r="6" fill="#ee9b1f"/>`),
  Reglages: plaque('#a3aec4', '#66728c', `<g stroke="#fff" stroke-width="7" stroke-linecap="round"><path d="M36 46h56M36 64h56M36 82h56"/></g><g fill="#fff"><circle cx="76" cy="46" r="10"/><circle cx="50" cy="64" r="10"/><circle cx="82" cy="82" r="10"/></g><g fill="#66728c"><circle cx="76" cy="46" r="4.5"/><circle cx="50" cy="64" r="4.5"/><circle cx="82" cy="82" r="4.5"/></g>`),
  Immobilier: plaque('#5ad0f5', '#1a86cf', `<path d="M30 64 64 34l34 30" fill="none" stroke="#fff" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/><path d="M40 62v30a5 5 0 0 0 5 5h38a5 5 0 0 0 5-5V62L64 41z" fill="#fff"/><path d="M56 97V78a4 4 0 0 1 4-4h8a4 4 0 0 1 4 4v19z" fill="#1a86cf"/>`),
  Clients: plaque('#ff9cc0', '#d83f7c', `<path d="M33 40h62a9 9 0 0 1 9 9v30a9 9 0 0 1-9 9H66L49 102V88H33a9 9 0 0 1-9-9V49a9 9 0 0 1 9-9z" fill="#fff"/><path d="M48 65l11 11 21-23" fill="none" stroke="#d83f7c" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`),
  Style: plaque('#3fd9c8', '#0f8fa0', `<rect x="31" y="32" width="56" height="25" rx="8" fill="#fff"/><path d="M87 44h9a5 5 0 0 1 5 5v11a5 5 0 0 1-5 5H69a5 5 0 0 0-5 5v7" fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/><rect x="56" y="76" width="16" height="27" rx="6" fill="#ffc36b"/>`),
  Vehicules: plaque('#ff7a6b', '#c92f4b', `<path d="M27 72c0-7 4-10 10-11l8-2 9-14c2-3 5-5 9-5h16c4 0 7 2 9 5l7 13c5 1 8 5 8 10v13a4 4 0 0 1-4 4H31a4 4 0 0 1-4-4z" fill="#fff"/><path d="M58 58l6-9h8v9zM78 49h3l5 9h-8z" fill="#c92f4b"/><g fill="#2a2036"><circle cx="45" cy="84" r="11"/><circle cx="85" cy="84" r="11"/></g><g fill="#ffd08a"><circle cx="45" cy="84" r="4.5"/><circle cx="85" cy="84" r="4.5"/></g>`),
  Bonus: plaque('#ffb35c', '#e8552f', `<rect x="32" y="60" width="64" height="38" rx="7" fill="#fff"/><rect x="27" y="46" width="74" height="18" rx="6" fill="#fff"/><path d="M64 46v52" stroke="#e8552f" stroke-width="9"/><path d="M27 64h74" stroke="#e8552f" stroke-width="3"/><path d="M64 45c-6-15-24-15-22-5 1 5 12 6 22 5zM64 45c6-15 24-15 22-5-1 5-12 6-22 5z" fill="none" stroke="#fff" stroke-width="6" stroke-linejoin="round"/>`),
  Guide: plaque('#a583ff', '#6a43dc', `<path d="M64 46c-9-8-20-9-31-8v46c11-1 22 0 31 8 9-8 20-9 31-8V38c-11-1-22 0-31 8z" fill="#fff"/><path d="M64 46v46" stroke="#6a43dc" stroke-width="5"/><path d="M42 54c5 0 9 1 13 3M42 66c5 0 9 1 13 3M86 54c-5 0-9 1-13 3M86 66c-5 0-9 1-13 3" stroke="#6a43dc" stroke-width="4" stroke-linecap="round" fill="none"/>`),
};
(async () => {
  const nav = await chromium.launch(), page = await nav.newPage();
  const image = async (html, taille, fichier) => {
    fs.mkdirSync(path.dirname(fichier), { recursive: true });
    await page.setViewportSize({ width: taille, height: taille });
    await page.setContent(`<style>body{margin:0;background:transparent}svg{display:block;width:${taille}px;height:${taille}px}</style>${html}`);
    await page.screenshot({ path: fichier, omitBackground: true });
  };
  for (const g in propres) await image(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${propres[g]}</svg>`, 64, path.join(sortie, 'Icones', g + '.png'));
  for (const g of glyphes) await image(fs.readFileSync(path.join(lucide, g + '.svg'), 'utf8').replace('currentColor', '#fff'), 64, path.join(sortie, 'Icones', g + '.png'));
  for (const [nom, svg] of Object.entries(applications)) await image(svg, 192, path.join(sortie, 'Applications', nom + '.png'));
  // Ombre étirable (bords fixes de 64 pixels) : l'interface de Unity n'a pas d'ombres portées.
  await image('<div style="position:absolute;inset:48px;border-radius:16px;box-shadow:0 12px 34px rgba(8,12,30,.5),0 2px 8px rgba(8,12,30,.35)"></div>', 160, path.join(sortie, 'Ombre.png'));
  await nav.close();
})();
