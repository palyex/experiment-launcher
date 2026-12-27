'use strict'
const $ = s => document.querySelector(s); const main = $('#main'); const dlg = $('#dlg')
// `jeu` : l'espace ouvert, ou null sur l'écran de choix. `S` réunit l'état commun (compte, launcher) et celui de ce jeu.
let tout = null; let jeu = null; let S = null; let view = 'lib'; let mode = 'in'; let guest = false; let shot = 0; let draft = null; let drawn = ''
// Tout texte passe par textContent : rien de ce que publie l'admin n'est interprété comme du code.
const h = (tag, a = {}, ...kids) => {
  const e = document.createElement(tag)
  for (const [k, v] of Object.entries(a)) { if (v == null || v === false) continue; if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k in e && k !== 'list') e[k] = v; else e.setAttribute(k, v === true ? '' : v) }
  e.append(...kids.flat(9).filter(k => k != null && k !== false)); return e
}
const toast = (text, bad) => { const t = $('#toast'); t.textContent = text; t.className = 'on' + (bad ? ' bad' : ''); clearTimeout(toast.t); toast.t = setTimeout(() => { t.className = '' }, bad ? 7000 : 4000) }
const call = (name, arg) => xl.call(name, arg, jeu || undefined)
const run = async (name, arg) => { try { const r = await call(name, arg); if (r?.ok) toast(r.ok); return r } catch (e) { toast(e.message.replace(/^Error: /, ''), true) } }
const size = b => b == null ? '–' : b >= 1e9 ? (b / 1e9).toFixed(1).replace('.', ',') + ' Go' : b >= 1e6 ? Math.round(b / 1e6) + ' Mo' : Math.max(1, Math.round(b / 1e3)) + ' Ko'
const dur = s => s == null || !isFinite(s) ? '' : s < 50 ? 'moins d’une minute' : s < 3600 ? `environ ${Math.max(1, Math.round(s / 60))} min` : `environ ${Math.floor(s / 3600)} h ${String(Math.round(s % 3600 / 60)).padStart(2, '0')}`
const img = (url, a = {}) => { const i = h('img', { alt: '', ...a }); i.hidden = true; (/^img\//.test(url) ? Promise.resolve(url) : xl.call('media', url)).then(u => { i.src = u; i.hidden = false }).catch(() => {}); return i }
const pct = j => j.total ? Math.min(1, j.done / j.total) : 0

const cut = (t, f, a = {}) => h('button', { className: 'cut', onclick: f, ...a }, t)
const buy = (t, f, a = {}) => h('button', { className: 'buy', onclick: f, ...a }, t)
const ai = () => jeu === 'ai-industry'
const LIB = () => [['une', 'À la une'], ['jeu', 'Le jeu'], ['shots', S.content.trailer ? 'Trailer et captures' : 'Captures'], ['news', 'Nouveautés'], ['infos', 'Informations'], ['files', 'Fichiers du jeu']].map(l => [...l, false, l[0] === 'news' && updatable()])
let sec = 'une'; let cat = null; let item = null
const rail = (list, cur, set) => h('nav', { className: 'rail' }, list.map(([k, n, g, dot]) => h('button', { className: g ? 'g' : '', 'aria-current': k === cur ? 'true' : null, onclick: () => { set(k); render(true) } }, n, dot && h('i'))))
const total = () => S.release ? S.release.files.reduce((a, f) => a + f.size, 0) : 0
const updatable = () => !!(S.installed && S.release && (S.release.version !== S.installed.version || S.toDownload > 0))

function countdown () {
  const c = S.content.countdown; const left = c?.at ? new Date(c.at) - Date.now() : 0; if (!(left > 0)) return null
  const s = Math.floor(left / 1000); const d = Math.floor(s / 86400); const p = n => String(n).padStart(2, '0')
  return h('div', { className: 'count' }, c.label || 'Prochaine mise à jour', h('b', {}, `${d ? d + ' j ' : ''}${p(Math.floor(s / 3600) % 24)} h ${p(Math.floor(s / 60) % 60)} min ${p(s % 60)} s`))
}
// Panneau de droite : comme la vitrine du jeu, un titre, un état, un seul gros bouton.
function panel () {
  const j = S.job; const r = S.release; const i = S.installed; const update = updatable()
  if (j) {
    const names = { prepare: 'Préparation', verify: 'Vérification', download: i ? 'Mise à jour' : 'Installation', apply: 'Mise en place', retry: 'Nouvel essai' }
    return [h('h2', {}, j.paused ? 'En pause' : names[j.phase], j.total ? h('span', { className: 'or' }, ` ${Math.floor(pct(j) * 100)} %`) : ''), h('div', { className: 'pg' }, h('i', { style: `width:${pct(j) * 100}%` })),
      h('p', {}, j.total ? `${size(j.done)} sur ${size(j.total)}` : 'Un instant…', !j.paused && j.phase === 'download' && j.speed ? `, ${size(j.speed)}/s, ${dur(j.eta)}` : ''),
      j.paused ? [buy('Reprendre', () => run('install')), h('button', { className: 'link', onclick: () => run('cancel') }, 'Annuler')] : j.phase === 'apply' ? null : cut('Mettre en pause', () => run('pause'))]
  }
  const est = b => { const sp = S.speed || 6.25e6; return `${dur(b / sp)}${S.speed ? '' : ' en 50 Mb/s'}` }
  const out = [countdown(), !ai() && (sec !== 'une' || view !== 'lib') && h('h2', {}, S.content.title)]
  if (S.content.price) out.push(h('p', { className: 'or' }, S.content.price))
  if (S.running) out.push(buy('Jeu en cours', null, { disabled: true }))
  else if (update) out.push(h('p', {}, `Version ${r.version} : ${size(S.toDownload)}, ${est(S.toDownload)}`), buy('Mettre à jour', () => run('install')), cut('Jouer sans mettre à jour', () => run('play')))
  else if (i) out.push(h('p', {}, `Version ${i.version}, ${size(i.size)}`), buy('Jouer', () => run('play')))
  else if (r) out.push(h('p', {}, `${size(S.toDownload ?? total())} à télécharger, ${est(S.toDownload ?? total())}`), h('p', { className: 'path' }, S.dir, h('br'), `${size(S.freeBytes)} libres sur ce disque`), buy('Installer', () => { if (S.accounts && !S.user) { guest = false; render(true) } else run('install') }), cut('Choisir le dossier', () => run('chooseDir')))
  else out.push(h('p', {}, S.offline ? 'Connexion impossible. Vérifie Internet pour installer le jeu.' : 'Le bouton s’activera ici dès la sortie.'), buy('Bientôt disponible', null, { disabled: true }))
  return out
}
function trailerBox () {
  const c = S.content; const box = h('div', { className: 'stage' }, c.hero && img(c.hero))
  if (c.trailer) { const b = buy('Lire le trailer', async () => { b.disabled = true; b.textContent = 'Chargement…'; try { box.replaceChildren(h('video', { src: /^https:\/\/(palyex\.github\.io|github\.com)\//.test(c.trailer) ? c.trailer : await xl.call('media', c.trailer), controls: true, autoplay: true, onerror: () => { toast('Le trailer ne se charge pas. Vérifie ta connexion Internet.', true); box.replaceWith(trailerBox()) } })) } catch (e) { toast(e.message, true); b.disabled = false; b.textContent = 'Lire le trailer' } }); b.classList.add('lire'); box.append(b) }
  return box
}
// Titre néon de la miniature : le mot en blanc, le numéro en tube rouge.
const neon = () => { if (ai()) return h('h1', { className: 'titre' }, S.content.title); const m = /^(.*?)\s*(\d+)$/.exec(S.content.title) || [0, S.content.title, '']; return h('h1', { className: 'neon', 'aria-label': S.content.title }, h('span', {}, m[1]), m[2] && h('i', {}, m[2])) }
function library () {
  if (ai() && sec === 'une') return bureau(null)
  const c = S.content; const r = S.release; const i = S.installed; let mid
  if (sec === 'jeu') mid = [h('p', { className: 'desc' }, c.description), c.chapters?.length > 0 && h('div', { className: 'chap gap' }, c.chapters.map(([u, t, d]) => h('div', {}, img(u), h('div', {}, h('h3', {}, t), h('p', {}, d)))))]
  else if (sec === 'shots') {
    const n = Math.min(shot, c.shots.length); const items = [c.hero, ...c.shots]
    mid = [n === 0 ? trailerBox() : h('div', { className: 'stage' }, img(c.shots[n - 1], { alt: 'Capture du jeu' })), h('div', { className: 'grid shots gap' }, items.map((u, x) => h('button', { className: 'card', 'aria-label': x ? `Capture ${x}` : c.trailer ? 'Trailer' : 'Image principale', 'aria-current': x === n ? 'true' : null, onclick: () => { shot = x; render(true) } }, u && img(u), !x && c.trailer && h('span', {}, 'Trailer'))))]
  } else if (sec === 'news') mid = [c.news && [h('h2', {}, 'Dernières nouvelles'), h('p', { className: 'desc' }, c.news)], r?.notes && [h('h2', { className: 'gap' }, `Version ${r.version}`), h('p', { className: 'desc' }, r.notes)], !c.news && !r?.notes && [h('h2', {}, 'Nouveautés'), h('p', { className: 'desc' }, 'Les nouveautés de chaque mise à jour s’afficheront ici.')]]
  else if (sec === 'infos') mid = [h('h2', {}, 'Informations'), h('dl', {}, [...c.facts, ['Prix', c.price], ...(r ? [['Taille du jeu', size(total())], ['Version', r.version]] : [])].filter(f => f[1]).map(([k, v]) => h('div', {}, h('dt', {}, k), h('dd', {}, v)))), h('p', { className: 'desc cred gap' }, c.credits)]
  else if (sec === 'files') {
    const line = (t, d, b, f, off) => h('div', { className: 'line' }, h('div', {}, h('b', {}, t), h('span', {}, d)), cut(b, f, { disabled: off || !!S.job || S.running }))
    mid = [h('h2', {}, 'Fichiers du jeu'), line('Dossier d’installation', S.dir, i ? 'Ouvrir le dossier' : 'Choisir le dossier', () => run(i ? 'openDir' : 'chooseDir')), line('Mises à jour automatiques', S.auto ? 'Le jeu se met à jour tout seul.' : 'Tu lances toi-même les mises à jour du jeu.', S.auto ? 'Désactiver' : 'Activer', () => run('setAuto', !S.auto)), line('Vérifier les fichiers', 'Répare le jeu s’il manque quelque chose.', 'Vérifier', () => run('install', true), !i || !r), line('Désinstaller', ai() ? 'Retire le jeu de ce PC.' : 'Tes sauvegardes sont gardées.', 'Désinstaller', () => run('uninstall'), !i)]
  } else return [h('div', { className: 'body une' }, rail(LIB(), sec, k => { sec = k; shot = 0 }), h('div', { className: 'mid' }, neon(), h('p', { className: 'tag' }, c.tagline), h('aside', { className: 'side', id: 'act' }, panel())), h('div', { className: 'bande' }, [c.shots[0], ...c.shots.slice(1, 4)].map((u, x) => h('button', { className: 'card', 'aria-label': x ? `Voir la capture ${x + 1}` : 'Voir le trailer', onclick: () => { sec = 'shots'; shot = x ? x + 1 : 0; render(true) } }, img(u), !x && h('span', {}, '▶ Trailer')))))]
  if (ai()) return bureau(mid)
  return [h('div', { className: 'body' }, rail(LIB(), sec, k => { sec = k; shot = 0 }), h('div', { className: 'mid' }, mid.flat ? mid.flat(3) : mid), h('aside', { className: 'side', id: 'act' }, panel()))]
}
// Espace AI INDUSTRY : la même colonne que le menu du jeu, la chambre à côté.
function bureau (mid) {
  const c = S.content
  return [h('div', { className: 'bureau' }, h('div', { className: 'colonne' }, neon(), h('p', { className: 'tag' }, c.tagline), rail(LIB(), sec, k => { sec = k; shot = 0 }), h('aside', { className: 'side', id: 'act' }, panel())),
    mid ? h('div', { className: 'mid' }, mid.flat(3)) : h('div', { className: 'vitrine' }, c.shots.slice(0, 4).map((u, x) => h('button', { className: 'card', 'aria-label': `Voir la capture ${x + 1}`, onclick: () => { sec = 'shots'; shot = x + 1; render(true) } }, img(u)))))]
}
// Écran de démarrage : deux portes, une par jeu.
const PORTES = [['experiment09', 'img/hero.jpg'], ['ai-industry', 'img/ai-industry/hero.jpg']]
function situation (g) {
  if (g.job) return g.job.paused ? 'Installation en pause' : `Installation, ${Math.floor(pct(g.job) * 100)} %`
  if (g.running) return 'Jeu en cours'
  if (g.installed) return g.release && g.release.version !== g.installed.version ? `Mise à jour ${g.release.version} disponible` : `Installé, version ${g.installed.version}`
  return g.release ? `Pas encore installé, ${size(g.toDownload ?? g.release.files.reduce((a, f) => a + f.size, 0))}` : tout.booting ? '' : g.offline ? 'Connexion impossible' : 'Bientôt disponible'
}
// L'image de la porte suit celle publiée pour le jeu ; à défaut, celle fournie avec le launcher.
function vue (url, fond) { const i = h('img', { src: fond, alt: '' }); if (url && !/^img\//.test(url)) xl.call('media', url).then(u => { i.onerror = () => { i.onerror = null; i.src = fond }; i.src = u }).catch(() => {}); return i }
function choix () {
  let c = main.querySelector('.choix')
  if (!c) {
    c = h('div', { className: 'choix', role: 'group', 'aria-label': 'Choisis ton jeu' }, PORTES.map(([id, fond]) => { const g = tout.jeux[id]; const m = /^(.*?)\s*(\d+)$/.exec(g.nom)
      return h('button', { className: 'porte', id: 'porte-' + id, 'aria-label': g.nom, onclick: e => entrer(id, e.currentTarget) }, vue(g.content.hero, fond), h('span', { className: 'nom' }, m ? h('span', { className: 'neon' }, h('span', {}, m[1]), h('i', {}, m[2])) : h('span', { className: 'titre' }, g.nom), h('span', { className: 'etat' }))) }))
    main.replaceChildren(c)
  }
  for (const [id] of PORTES) c.querySelector(`#porte-${id} .etat`).textContent = situation(tout.jeux[id])
}
// La porte choisie s'ouvre sur toute la fenêtre, puis son launcher apparaît.
function entrer (id, porte) {
  if (main.querySelector('.ouverte')) return
  porte.classList.add('ouverte'); setTimeout(() => ouvrir(id), matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 420)
}
function ouvrir (id) {
  const avant = jeu; jeu = id; view = 'lib'; sec = 'une'; shot = 0; draft = null; guest = false; mode = 'in'; drawn = ''; dlg.close(); reunir(); render(true); main.scrollTop = 0
  if (!id) $('#porte-' + avant)?.focus({ focusVisible: false })
}
const reunir = () => { S = tout && { ...tout, ...(jeu ? tout.jeux[jeu] : {}) } }
function shop () {
  const B = window.BOUTIQUE
  if (!B) return [h('div', { className: 'body' }, h('div'), h('div', { className: 'mid' }, h('h2', {}, 'Boutique'), h('p', { className: 'desc' }, 'Les articles s’afficheront ici. En attendant, la boutique est ouverte dans le menu principal du jeu.')), h('div'))]
  cat ??= B.cats[0][0]; const list = B.items.filter(x => x.cat === cat); if (!list.includes(item)) item = list[0]
  const price = x => x.price ? h('span', { className: 'jet' }, img('img/boutique/jeton.webp'), x.price.toLocaleString('fr-FR')) : x.price === 0 ? 'Offert avec le jeu' : 'Prix à voir dans le jeu'
  return [h('div', { className: 'body' }, rail(B.cats.map(c => [c[0], c[1], c[0] === 'packs']), cat, k => { cat = k; item = null }),
    h('div', { className: 'mid' }, h('div', { className: 'grid' }, list.map(x => h('button', { className: 'card r' + (x.rare || 0), 'aria-current': x === item ? 'true' : null, onclick: () => { item = x; render(true) } }, h('span', { className: 'p' }, x.img && img('img/boutique/' + x.img)), h('span', { className: 't' }, x.name, h('small', { className: 'or' }, price(x))))))),
    h('aside', { className: 'side' }, item && [h('div', { className: 'stage', style: 'background:none;aspect-ratio:1.05' }, item.img && img('img/boutique/' + item.img, { style: 'object-fit:contain' })), h('h2', {}, item.name), h('p', {}, item.desc || ''), h('p', { className: 'or' }, price(item)), S.installed ? buy(item.price === 0 ? 'Ouvrir le jeu' : 'Acheter dans le jeu', () => run('play'), { disabled: S.running || !!S.job }) : buy('Installe d’abord le jeu', null, { disabled: true }), h('p', {}, 'Tes jetons et tes objets sont pour l’instant enregistrés dans le jeu.')]))]
}
function auth () {
  const err = h('div', { className: 'err', role: 'alert' }); const up = mode === 'up'; const f = {}
  const field = (k, label, type, ac, hint) => h('label', {}, label, hint && h('small', {}, ' ' + hint), f[k] = h('input', { type, autocomplete: ac, required: true }))
  const act = async (b, name, arg) => { const old = b.textContent; b.disabled = true; b.textContent = name === 'google' ? 'Continue dans ton navigateur…' : 'Un instant…'; err.textContent = ''; try { const r = await call(name, arg); if (r?.confirm) { mode = 'in'; render(true); toast('Compte créé. Ouvre l’e-mail reçu pour confirmer ton adresse.') } } catch (e) { err.textContent = e.message; b.disabled = false; b.textContent = old } }
  let sub
  return [h('div', { className: 'auth' }, h('div', { className: 'l' }, neon(), h('p', { className: 'tag' }, S.content.tagline), ai() && h('p', { className: 'tag' }, 'Le même compte VYRA sert pour tes deux jeux.')),
    h('form', { onsubmit: e => { e.preventDefault(); act(sub, up ? 'signUp' : 'signIn', { email: f.email.value.trim(), password: f.password.value, pseudo: f.pseudo?.value.trim() }) } }, h('h2', {}, up ? 'Créer un compte' : 'Se connecter'),
      S.google && [h('button', { type: 'button', className: 'cut', onclick: e => act(e.target, 'google') }, 'Continuer avec Google'), h('div', { className: 'ou' }, 'ou avec une adresse e-mail')],
      up && field('pseudo', 'Pseudo', 'text', 'username', '(visible des autres joueurs)'), field('email', 'Adresse e-mail', 'email', 'email'), field('password', 'Mot de passe', 'password', up ? 'new-password' : 'current-password', up ? '(8 caractères minimum)' : ''),
      err, sub = h('button', { className: 'buy' }, up ? 'Créer mon compte' : 'Se connecter'),
      h('p', {}, up ? 'Déjà un compte ? ' : 'Pas encore de compte ? ', h('button', { type: 'button', className: 'link', onclick: () => { mode = up ? 'in' : 'up'; render(true) } }, up ? 'Se connecter' : 'En créer un')),
      h('p', {}, h('button', { type: 'button', className: 'link', onclick: () => { guest = true; render(true) } }, S.installed ? 'Jouer hors connexion' : 'Voir le jeu sans compte'))))]
}
function admin () {
  draft ??= structuredClone(S.content); const d = draft; const txt = (k, label, area, hint) => h('label', {}, label, hint && h('small', {}, ' ' + hint), h(area ? 'textarea' : 'input', { value: d[k] || '', oninput: e => { d[k] = e.target.value } }))
  const local = iso => { if (!iso) return ''; const t = new Date(iso); return new Date(t - t.getTimezoneOffset() * 6e4).toISOString().slice(0, 16) }
  const pick = kind => async e => { const b = e.target; const o = b.textContent; b.disabled = true; b.textContent = 'Envoi en cours…'; const u = await run('adminMedia', kind); b.disabled = false; b.textContent = o; if (u?.length) { if (kind === 'shots') d.shots = [...d.shots, ...u]; else d[kind] = u[0]; render(true); toast('Ajouté. Clique sur « Publier la page » pour le montrer aux joueurs.') } }
  const key = h('input', { type: 'password', autocomplete: 'off' }); const v = {}
  const keyForm = h('div', {}, h('p', {}, 'Elle permet d’envoyer les images et les fichiers du jeu. Elle est chiffrée et reste sur ce PC.'), h('label', {}, 'Clé', key), h('button', { className: 'buy', onclick: async e => { e.target.disabled = true; const r = await run('adminKey', key.value); e.target.disabled = false; if (r) { key.value = ''; shown(true) } } }, 'Enregistrer la clé'))
  const keyOk = h('div', { className: 'two', hidden: true }, h('span', {}, 'Une clé est enregistrée sur ce PC.'), h('button', { className: 'cut', onclick: () => shown(false) }, 'Changer la clé'))
  const shown = ok => { keyOk.hidden = !ok; keyForm.hidden = ok }
  const keyBox = h('div', { className: 'box' }, h('h3', {}, 'Clé d’envoi GitHub'), keyOk, keyForm)
  xl.call('adminInfo').then(i => shown(i.key)).catch(() => {})
  const fold = h('span', {}, 'Aucun dossier choisi')
  return [h('div', { className: 'body', style: 'grid-template-columns:minmax(0,900px);justify-content:center' }, h('div', { className: 'mid' }, h('p', { className: 'desc' }, 'Ce que tu publies ici est visible par tous les joueurs.'), keyBox,
    h('div', { className: 'box' }, h('h3', {}, 'Nouvelle version du jeu'), h('p', {}, 'Choisis le dossier des nouveaux fichiers décompressés. Seuls les fichiers modifiés sont envoyés, et les joueurs gardent leurs sauvegardes.'),
      h('div', { className: 'row' }, h('label', {}, 'Numéro de version', v.version = h('input', { placeholder: '1.1.0' })), h('label', {}, 'Disponible à partir du ', h('small', {}, '(vide : tout de suite)'), v.at = h('input', { type: 'datetime-local' }))),
      h('label', {}, 'Nouveautés', v.notes = h('textarea', {})), h('p', {}, h('button', { className: 'cut', onclick: async () => { const p = await run('adminPickGame'); if (p) { v.dir = p; fold.textContent = p } } }, 'Choisir le dossier'), ' ', fold),
      h('button', { className: 'buy', id: 'pubb', onclick: () => { if (!v.dir) return toast('Choisis d’abord le dossier du jeu.', true); run('adminPublish', { dir: v.dir, version: v.version.value.trim(), notes: v.notes.value, availableAt: v.at.value ? new Date(v.at.value).toISOString() : null }) } }, 'Publier la version'), h('p', { id: 'pubp' })),
    h('div', { className: 'box' }, h('h3', {}, 'Images et trailer'), [['hero', 'Grande image'], ['trailer', 'Trailer'], ['shots', 'Captures']].map(([k, n]) => h('div', {}, h('label', {}, n), h('div', { className: 'pics' }, (k === 'shots' ? d.shots : d[k] ? [d[k]] : []).map((u, x) => h('figure', {}, k === 'trailer' ? h('div', { className: 'v' }, 'Vidéo en place') : img(u), h('button', { className: 'link', onclick: () => { if (k === 'shots') d.shots.splice(x, 1); else d[k] = ''; render(true) } }, 'Retirer')))), h('p', {}, h('button', { className: 'cut', onclick: pick(k) }, k === 'shots' ? 'Ajouter des captures' : 'Choisir un fichier'))))),
    h('div', { className: 'box' }, h('h3', {}, 'Textes'), txt('title', 'Titre'), txt('tagline', 'Accroche'), txt('description', 'Description', true), txt('news', 'Dernières nouvelles', true), txt('price', 'Prix affiché')),
    h('div', { className: 'box' }, h('h3', {}, 'Compte à rebours'), h('div', { className: 'row' }, h('label', {}, 'Titre', h('input', { value: d.countdown?.label || '', oninput: e => { d.countdown = { ...d.countdown, label: e.target.value } } })), h('label', {}, 'Date et heure ', h('small', {}, '(vide : masqué)'), h('input', { type: 'datetime-local', value: local(d.countdown?.at), onchange: e => { d.countdown = { ...d.countdown, at: e.target.value ? new Date(e.target.value).toISOString() : null } } })))),
    h('button', { className: 'buy', onclick: async () => { if (await run('adminSave', d)) { draft = null; render(true) } } }, 'Publier la page')))]
}
function account () {
  const n = h('input', { value: S.user.pseudo, maxLength: 20 })
  dlg.replaceChildren(h('h2', {}, 'Mon compte'), h('label', {}, 'Pseudo', n), h('div', { className: 'two' }, h('button', { className: 'buy', disabled: S.user.offline, onclick: async () => { try { await xl.call('rename', n.value.trim()); dlg.close(); toast('Pseudo enregistré.') } catch (e) { toast(e.message, true) } } }, 'Enregistrer'), h('button', { className: 'link', onclick: () => { dlg.close(); guest = false; view = 'lib'; run('signOut') } }, 'Se déconnecter'), h('button', { className: 'link', onclick: () => dlg.close() }, 'Fermer'))); dlg.showModal()
}
// Mise à jour du launcher : téléchargée toute seule, puis redémarrage après 10 s si rien n'est en cours.
let wait = 10; let later = false
const occupe = () => !!S.pub || Object.values(tout.jeux).some(g => g.job)
const free = () => !occupe() && !Object.values(tout.jeux).some(g => g.running) && view !== 'admin' && !$('#dlg').open && ![...document.querySelectorAll('input')].some(i => i.value)
function strip () {
  const u = S.launcherUpdate; const b = $('#strip')
  if (!u || later) return b.replaceChildren()
  if (!u.ready) return b.replaceChildren(h('span', {}, `Mise à jour ${u.version} du launcher : téléchargement ${u.pct} %`), h('div', { className: 'pg' }, h('i', { style: `width:${u.pct}%` })))
  b.replaceChildren(h('span', {}, `Mise à jour ${u.version} du launcher prête. ${free() ? `Redémarrage dans ${wait} s.` : 'Elle s’installera dès que tu auras fini.'}`), h('button', { className: 'link', disabled: occupe(), onclick: () => run('restartUpdate') }, 'Redémarrer maintenant'), h('button', { className: 'link', onclick: () => { later = true; strip() } }, 'Plus tard'))
}
setInterval(() => { if (!S?.launcherUpdate?.ready || later) return; if (!free()) wait = 10; else if (--wait <= 0) { wait = 10; run('restartUpdate') } strip() }, 1000)
function go (v) { view = v; if (v !== 'admin') draft = null; render(true); main.scrollTop = 0 }
function render (force) {
  if (!S) return
  document.body.dataset.jeu = jeu || 'choix'; $('#retour').hidden = !jeu
  if (!jeu) {
    document.body.dataset.sec = 'choix'; if (!$('#nav .vyra')) $('#nav').replaceChildren(h('img', { className: 'vyra', src: 'img/vyra.png', alt: 'VYRA' })); $('#fond').className = ''; $('#fond').replaceChildren(); render.bg = null
    $('#who').replaceChildren(...[S.user?.offline && h('span', {}, 'Hors connexion'), S.user && cut(S.user.pseudo, account)].filter(Boolean))
    strip(); choix(); return
  }
  if (S.booting && !S.installed) { main.replaceChildren(); return }
  if (view === 'admin' && !S.user?.admin) view = 'lib'
  const needAuth = S.accounts && !S.user && !guest
  $('#nav').replaceChildren(...(needAuth || ai() ? [] : [['lib', 'Bibliothèque'], ['shop', 'Boutique'], ...(S.user?.admin ? [['admin', 'Administration']] : [])].map(([k, n]) => h('button', { 'aria-current': view === k ? 'page' : null, onclick: () => go(k) }, n))))
  $('#who').replaceChildren(...[(S.offline || S.user?.offline) && h('span', {}, 'Hors connexion'), S.user ? cut(S.user.pseudo, account) : S.accounts && !needAuth && cut('Se connecter', () => { guest = false; render(true) })].filter(Boolean))
  strip()
  const bgk = S.content.hero || 'img/hero.jpg'; document.body.dataset.sec = needAuth ? 'une' : view === 'lib' ? sec : view
  if (bgk !== render.bg) { render.bg = bgk; $('#fond').className = bgk ? 'img' : ''; $('#fond').replaceChildren(...(bgk ? [img(bgk)] : [])) }
  // On ne redessine la page que si elle change ; la progression ne met à jour que sa barre.
  const sig = JSON.stringify([view, needAuth, mode, S.content, S.release?.version, S.user, S.offline, S.installed, S.dir, !!S.job, S.running, S.auto])
  if (force || sig !== drawn) { if (force || !(view === 'admin' && drawn && !needAuth) && !(needAuth && main.querySelector('.auth'))) { const y = main.scrollTop; main.replaceChildren(...(needAuth ? auth() : view === 'shop' ? shop() : view === 'admin' ? admin() : library())); main.scrollTop = y } drawn = sig } else bar()
  const p = $('#pubp'); if (p) { p.textContent = S.pub ? `${S.pub.phase === 'verify' ? 'Lecture des fichiers' : 'Envoi'} : ${Math.floor(pct(S.pub) * 100)} % (${size(S.pub.done)} sur ${size(S.pub.total)})` : ''; $('#pubb').disabled = !!S.pub }
}
function bar () {
  const a = $('#act'); if (!a) return
  const n = h('div', {}, panel()); if (a.innerHTML === n.innerHTML) return
  const o = [...a.children]; const w = [...n.children]
  if (o.length === w.length && o.every((e, x) => e.tagName === w[x].tagName)) o.forEach((e, x) => { if (e.outerHTML !== w[x].outerHTML) e.replaceWith(w[x]) }); else a.replaceChildren(...w)
}
$('#winb').addEventListener('click', e => e.target.dataset.w && xl.call('win', e.target.dataset.w))
$('#retour').addEventListener('click', () => ouvrir(null))
const recu = s => { tout = s; reunir(); render() }
xl.onState(recu); xl.onToast(t => toast(t.text, t.bad)); xl.call('state').then(s => { $('#bar span').textContent = 'VYRA ' + s.appVersion; recu(s) })
setInterval(() => { if (jeu && S && !S.job && !document.querySelector('#act :focus')) bar() }, 1000)
// Flèches du clavier dans les captures.
addEventListener('keydown', e => { if (!jeu || view !== 'lib' || sec !== 'shots' || !/^Arrow(Left|Right)$/.test(e.key) || e.target.matches('input,textarea,video')) return; const n = S.content.shots.length + 1; shot = (shot + (e.key === 'ArrowRight' ? 1 : n - 1)) % n; render(true) })
