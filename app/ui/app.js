'use strict'
const $ = s => document.querySelector(s); const main = $('#main'); const dlg = $('#dlg')
let S = null; let view = 'lib'; let mode = 'in'; let guest = false; let shot = 0; let draft = null; let drawn = ''
// Tout texte passe par textContent : rien de ce que publie l'admin n'est interprété comme du code.
const h = (tag, a = {}, ...kids) => {
  const e = document.createElement(tag)
  for (const [k, v] of Object.entries(a)) { if (v == null || v === false) continue; if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k in e && k !== 'list') e[k] = v; else e.setAttribute(k, v === true ? '' : v) }
  e.append(...kids.flat().filter(k => k != null && k !== false)); return e
}
const toast = (text, bad) => { const t = $('#toast'); t.textContent = text; t.className = 'on' + (bad ? ' bad' : ''); clearTimeout(toast.t); toast.t = setTimeout(() => { t.className = '' }, bad ? 7000 : 4000) }
const run = async (name, arg) => { try { const r = await xl.call(name, arg); if (r?.ok) toast(r.ok); return r } catch (e) { toast(e.message.replace(/^Error: /, ''), true) } }
const size = b => b == null ? '–' : b >= 1e9 ? (b / 1e9).toFixed(1).replace('.', ',') + ' Go' : b >= 1e6 ? Math.round(b / 1e6) + ' Mo' : Math.max(1, Math.round(b / 1e3)) + ' Ko'
const dur = s => s == null || !isFinite(s) ? '' : s < 50 ? 'moins d’une minute' : s < 3600 ? `environ ${Math.max(1, Math.round(s / 60))} min` : `environ ${Math.floor(s / 3600)} h ${String(Math.round(s % 3600 / 60)).padStart(2, '0')}`
const img = (url, a = {}) => { const i = h('img', { alt: '', ...a }); i.hidden = true; xl.call('media', url).then(u => { i.src = u; i.hidden = false }).catch(() => {}); return i }
const svg = (html, cls) => { const t = document.createElement('template'); t.innerHTML = html; const e = t.content.firstElementChild; if (cls) e.setAttribute('class', cls); return e }
const corridor = () => svg(`<svg viewBox="0 0 1200 430" preserveAspectRatio="xMidYMid slice"><rect width="1200" height="430" fill="#28514a"/><path d="M0 0H1200L760 150H560Z" fill="#1f423c"/><path d="M0 0L560 150V262L0 430Z" fill="#47766b"/><path d="M0 235L560 205V262L0 430Z" fill="#1a3631"/><path d="M1200 0L760 150V262L1200 430Z" fill="#3b675d"/><path d="M1200 235L760 205V262L1200 430Z" fill="#162f2a"/><path d="M0 430L560 262H760L1200 430Z" fill="#122622"/><rect x="560" y="150" width="200" height="112" fill="#0c1a17"/><path d="M618 170h84v92h-84z" fill="#050c0a"/><path d="M560 60h200l-26 14H588z" fill="#e6eadb"/><path d="M606 108h108l-12 7h-84z" fill="#a9bfb2"/><path d="M880 109l70-24v216l-70-27z" fill="#122622"/><path d="M330 88l84 23v142l-84 22z" fill="#122622"/><path d="M898 150l34-10v36l-34 8z" fill="#e8bc4a"/><text x="902" y="174" font-family="Cond" font-weight="700" font-size="25" fill="#1c1a10" transform="skewY(-15) translate(0 242)">09</text></svg>`, 'corridor')
// Cassette : la bande passe de la bobine gauche à la droite au rythme du téléchargement.
function tape () {
  const reel = x => `<g class="r"><circle cx="${x}" cy="37" r="8" fill="#e6eadb"/><path d="M${x} 29v16M${x - 7} 33l14 8M${x - 7} 41l14-8" stroke="#122622" stroke-width="2.6"/></g>`
  return svg(`<svg viewBox="0 0 176 78"><rect width="176" height="78" rx="5" fill="#e8bc4a"/><rect x="12" y="8" width="152" height="54" rx="3" fill="#1c1a10"/><circle id="ta" cx="58" cy="37" r="22" fill="#6b4a32"/><circle id="tb" cx="118" cy="37" r="10" fill="#6b4a32"/>${reel(58)}${reel(118)}<path d="M44 78l5-12h78l5 12z" fill="#c79b30"/></svg>`, 'tape')
}
const pct = j => j.total ? Math.min(1, j.done / j.total) : 0

function countdown () {
  const c = S.content.countdown; const left = c?.at ? new Date(c.at) - Date.now() : 0; if (!(left > 0)) return null
  const s = Math.floor(left / 1000); const d = Math.floor(s / 86400); const p = n => String(n).padStart(2, '0')
  return h('div', { className: 'count' }, c.label || 'Prochaine mise à jour', h('b', {}, `${d ? d + ' j ' : ''}${p(Math.floor(s / 3600) % 24)} h ${p(Math.floor(s / 60) % 60)} min ${p(s % 60)} s`))
}
function actionBar () {
  const j = S.job; const r = S.release; const i = S.installed; const total = r ? r.files.reduce((a, f) => a + f.size, 0) : 0; const update = i && r && (r.version !== i.version || S.toDownload > 0)
  if (j) {
    const names = { prepare: 'Préparation', verify: 'Vérification des fichiers', download: i ? 'Mise à jour' : 'Installation', apply: 'Mise en place', retry: 'Connexion coupée, nouvel essai' }
    const t = tape(); const k = pct(j); t.querySelector('#ta').setAttribute('r', 24 - 13 * k); t.querySelector('#tb').setAttribute('r', 11 + 13 * k); if (j.paused || j.phase === 'retry') t.classList.add('off')
    return [t, h('div', { className: 'meta' }, h('b', {}, j.paused ? 'En pause' : names[j.phase], j.total ? ` : ${Math.floor(k * 100)} %` : ''), j.total ? `${size(j.done)} sur ${size(j.total)}` : 'Un instant…', !j.paused && j.phase === 'download' && j.speed ? `, ${size(j.speed)}/s, ${dur(j.eta)}` : ''),
      h('div', { className: 'acts' }, j.paused ? h('button', { className: 'btn y', onclick: () => run('install') }, 'Reprendre') : j.phase === 'apply' ? null : h('button', { className: 'btn', onclick: () => run('pause') }, 'Mettre en pause'), j.paused ? h('button', { className: 'link', onclick: () => run('cancel') }, 'Annuler') : null)]
  }
  const est = b => { const sp = S.speed || 6.25e6; return `${dur(b / sp)}${S.speed ? ' à ta vitesse habituelle' : ' avec une connexion de 50 Mb/s'}` }
  const sub = []
  if (!i && r) sub.push(h('b', {}, `${size(S.toDownload ?? total)} à télécharger, ${est(S.toDownload ?? total)}`), h('div', { className: 'path', title: S.dir }, `Dossier : ${S.dir} (${size(S.freeBytes)} libres) `), h('button', { className: 'link', onclick: () => run('chooseDir') }, 'Choisir un autre dossier'))
  else if (!r && !i) sub.push(h('b', {}, S.offline ? 'Connexion impossible' : 'Le jeu n’est pas encore sorti'), S.offline ? 'Vérifie Internet pour installer le jeu.' : 'Le bouton s’activera ici dès sa sortie.')
  else sub.push(h('b', {}, update ? `Version ${r.version} disponible : ${size(S.toDownload)}, ${est(S.toDownload)}` : `Version ${i.version}, ${size(i.size)} sur le disque`), h('div', { className: 'acts' }, update ? h('button', { className: 'link', disabled: S.running, onclick: () => run('play') }, 'Jouer sans mettre à jour') : null, h('button', { className: 'link', onclick: () => run('openDir') }, 'Ouvrir le dossier'), r ? h('button', { className: 'link', disabled: S.running, onclick: () => run('install', true) }, 'Vérifier les fichiers') : null, h('button', { className: 'link', disabled: S.running, onclick: () => run('uninstall') }, 'Désinstaller')))
  const b = S.running ? h('button', { className: 'big', disabled: true }, 'Jeu en cours') : update ? h('button', { className: 'big', onclick: () => run('install') }, 'Mettre à jour') : i ? h('button', { className: 'big', onclick: () => run('play') }, 'Jouer') : h('button', { className: 'big', disabled: !r, onclick: () => { if (S.accounts && !S.user) { guest = false; render(true) } else run('install') } }, r ? 'Installer' : 'Bientôt')
  return [b, h('div', { className: 'meta' }, sub), countdown()]
}
function stage () {
  const c = S.content; const items = [...(c.trailer ? [{ v: c.trailer }] : []), ...c.shots.map(s => ({ s }))]; if (!items.length) return null
  shot = Math.min(shot, items.length - 1); const cur = items[shot]; const box = h('div', { className: 'stage' })
  if (cur.s) box.append(img(cur.s, { alt: 'Capture du jeu' }))
  else { if (c.hero) box.append(img(c.hero)); const b = h('button', { className: 'big', onclick: async () => { b.disabled = true; b.textContent = 'Chargement…'; try { const u = await xl.call('media', cur.v); box.replaceChildren(h('video', { src: u, controls: true, autoplay: true })) } catch (e) { toast(e.message, true); b.disabled = false; b.textContent = 'Lire le trailer' } } }, 'Lire le trailer'); box.append(b) }
  return h('section', {}, box, items.length > 1 && h('div', { className: 'thumbs' }, items.map((it, n) => h('button', { 'aria-current': n === shot ? 'true' : null, 'aria-label': it.s ? `Capture ${n + (c.trailer ? 0 : 1)}` : 'Trailer', onclick: () => { shot = n; render(true) } }, it.s ? img(it.s) : 'Trailer'))))
}
function library () {
  const c = S.content; const r = S.release
  return [h('div', { className: 'hero' + (c.hero ? ' has' : '') }, c.hero ? img(c.hero) : corridor(), h('div', { className: 't' }, h('h1', {}, c.title), h('p', {}, c.tagline))),
    h('div', { className: 'act', id: 'act' }, actionBar()),
    h('div', { className: 'cols' }, h('div', {}, stage(), h('section', {}, h('h2', {}, 'Le jeu'), h('p', { className: 'desc' }, c.description)), c.news && h('section', {}, h('h2', {}, 'Dernières nouvelles'), h('p', { className: 'desc' }, c.news)), r?.notes && h('section', {}, h('h2', {}, `Nouveautés de la version ${r.version}`), h('p', { className: 'desc' }, r.notes))),
      h('aside', {}, c.price && h('div', { className: 'tag' }, c.price), h('dl', {}, [...c.facts, ...(r ? [['Taille du jeu', size(r.files.reduce((a, f) => a + f.size, 0))], ['Version', r.version]] : [])].map(([k, v]) => h('div', {}, h('dt', {}, k), h('dd', {}, v))))))]
}
const shop = () => [h('div', { className: 'page' }, h('h2', {}, 'Boutique'), h('p', {}, 'La boutique s’ouvrira ici quand le compte du launcher sera relié au jeu. En attendant, tes jetons et tes objets se trouvent dans la boutique du menu principal du jeu.'), h('button', { className: 'btn', onclick: () => go('lib') }, 'Retour à la bibliothèque'))]
function auth () {
  const err = h('div', { className: 'err', role: 'alert' }); const up = mode === 'up'; const f = {}
  const field = (k, label, type, ac, hint) => h('label', {}, label, hint && h('small', {}, ' ' + hint), f[k] = h('input', { type, autocomplete: ac, required: true }))
  const act = async (b, name, arg) => { const old = b.textContent; b.disabled = true; b.textContent = name === 'google' ? 'Continue dans ton navigateur…' : 'Un instant…'; err.textContent = ''; try { const r = await xl.call(name, arg); if (r?.confirm) { mode = 'in'; render(true); toast('Compte créé. Ouvre l’e-mail reçu pour confirmer ton adresse.') } } catch (e) { err.textContent = e.message; b.disabled = false; b.textContent = old } }
  let sub
  return [h('div', { className: 'auth' }, h('div', { className: 'l' }, S.content.hero ? img(S.content.hero) : corridor(), h('h1', {}, S.content.title)),
    h('form', { onsubmit: e => { e.preventDefault(); act(sub, up ? 'signUp' : 'signIn', { email: f.email.value.trim(), password: f.password.value, pseudo: f.pseudo?.value.trim() }) } }, h('h2', {}, up ? 'Créer un compte' : 'Se connecter'),
      S.google && [h('button', { type: 'button', className: 'btn', onclick: e => act(e.target, 'google') }, 'Continuer avec Google'), h('div', { className: 'or' }, 'ou avec une adresse e-mail')],
      up && field('pseudo', 'Pseudo', 'text', 'username', '(visible des autres joueurs)'), field('email', 'Adresse e-mail', 'email', 'email'), field('password', 'Mot de passe', 'password', up ? 'new-password' : 'current-password', up ? '(8 caractères minimum)' : ''),
      err, sub = h('button', { className: 'btn y' }, up ? 'Créer mon compte' : 'Se connecter'),
      h('p', {}, up ? 'Déjà un compte ? ' : 'Pas encore de compte ? ', h('button', { type: 'button', className: 'link', onclick: () => { mode = up ? 'in' : 'up'; render(true) } }, up ? 'Se connecter' : 'En créer un')),
      h('p', {}, h('button', { type: 'button', className: 'link', onclick: () => { guest = true; render(true) } }, S.installed ? 'Jouer hors connexion' : 'Voir le jeu sans compte'))))]
}
function admin () {
  draft ??= structuredClone(S.content); const d = draft; const txt = (k, label, area, hint) => h('label', {}, label, hint && h('small', {}, ' ' + hint), h(area ? 'textarea' : 'input', { value: d[k] || '', oninput: e => { d[k] = e.target.value } }))
  const local = iso => { if (!iso) return ''; const t = new Date(iso); return new Date(t - t.getTimezoneOffset() * 6e4).toISOString().slice(0, 16) }
  const pick = kind => async e => { const b = e.target; const o = b.textContent; b.disabled = true; b.textContent = 'Envoi en cours…'; const u = await run('adminMedia', kind); b.disabled = false; b.textContent = o; if (u?.length) { if (kind === 'shots') d.shots = [...d.shots, ...u]; else d[kind] = u[0]; render(true); toast('Ajouté. Clique sur « Publier la page » pour le montrer aux joueurs.') } }
  const key = h('input', { type: 'password', autocomplete: 'off' }); const v = {}
  const keyBox = h('div', { className: 'box', hidden: true }, h('h3', {}, 'Clé d’envoi GitHub'), h('p', {}, 'Elle permet d’envoyer les images et les fichiers du jeu. Elle est chiffrée et reste sur ce PC.'), h('label', {}, 'Clé', key), h('button', { className: 'btn y', onclick: async () => { if (await run('adminKey', key.value)) keyBox.hidden = true } }, 'Enregistrer la clé'))
  xl.call('adminInfo').then(i => { keyBox.hidden = i.key }).catch(() => {})
  const fold = h('span', {}, 'Aucun dossier choisi')
  return [h('div', { className: 'page' }, h('h2', {}, 'Administration'), h('p', {}, 'Ce que tu publies ici est visible par tous les joueurs.'), keyBox,
    h('div', { className: 'box' }, h('h3', {}, 'Nouvelle version du jeu'), h('p', {}, 'Choisis le dossier des nouveaux fichiers décompressés. Seuls les fichiers modifiés sont envoyés, et les joueurs gardent leurs sauvegardes.'),
      h('div', { className: 'row' }, h('label', {}, 'Numéro de version', v.version = h('input', { placeholder: '1.1.0' })), h('label', {}, 'Disponible à partir du ', h('small', {}, '(vide : tout de suite)'), v.at = h('input', { type: 'datetime-local' }))),
      h('label', {}, 'Nouveautés', v.notes = h('textarea', {})), h('p', {}, h('button', { className: 'btn', onclick: async () => { const p = await run('adminPickGame'); if (p) { v.dir = p; fold.textContent = p } } }, 'Choisir le dossier'), ' ', fold),
      h('button', { className: 'btn y', id: 'pubb', onclick: () => { if (!v.dir) return toast('Choisis d’abord le dossier du jeu.', true); run('adminPublish', { dir: v.dir, version: v.version.value.trim(), notes: v.notes.value, availableAt: v.at.value ? new Date(v.at.value).toISOString() : null }) } }, 'Publier la version'), h('p', { id: 'pubp' })),
    h('div', { className: 'box' }, h('h3', {}, 'Images et trailer'), [['hero', 'Grande image'], ['trailer', 'Trailer'], ['shots', 'Captures']].map(([k, n]) => h('div', {}, h('label', {}, n), h('div', { className: 'pics' }, (k === 'shots' ? d.shots : d[k] ? [d[k]] : []).map((u, x) => h('figure', {}, k === 'trailer' ? h('div', { className: 'v' }, 'Vidéo en place') : img(u), h('button', { className: 'link', onclick: () => { if (k === 'shots') d.shots.splice(x, 1); else d[k] = ''; render(true) } }, 'Retirer')))), h('p', {}, h('button', { className: 'btn', onclick: pick(k) }, k === 'shots' ? 'Ajouter des captures' : 'Choisir un fichier'))))),
    h('div', { className: 'box' }, h('h3', {}, 'Textes'), txt('title', 'Titre'), txt('tagline', 'Accroche'), txt('description', 'Description', true), txt('news', 'Dernières nouvelles', true), txt('price', 'Prix affiché')),
    h('div', { className: 'box' }, h('h3', {}, 'Compte à rebours'), h('div', { className: 'row' }, h('label', {}, 'Titre', h('input', { value: d.countdown?.label || '', oninput: e => { d.countdown = { ...d.countdown, label: e.target.value } } })), h('label', {}, 'Date et heure ', h('small', {}, '(vide : masqué)'), h('input', { type: 'datetime-local', value: local(d.countdown?.at), onchange: e => { d.countdown = { ...d.countdown, at: e.target.value ? new Date(e.target.value).toISOString() : null } } })))),
    h('button', { className: 'btn y', onclick: async () => { if (await run('adminSave', d)) { draft = null; render(true) } } }, 'Publier la page'))]
}
function account () {
  const n = h('input', { value: S.user.pseudo, maxLength: 20 })
  dlg.replaceChildren(h('h3', {}, 'Mon compte'), h('label', {}, 'Pseudo', n), h('div', { className: 'acts' }, h('button', { className: 'btn y', disabled: S.user.offline, onclick: async () => { try { await xl.call('rename', n.value.trim()); dlg.close(); toast('Pseudo enregistré.') } catch (e) { toast(e.message, true) } } }, 'Enregistrer'), h('button', { className: 'link', onclick: () => { dlg.close(); guest = false; view = 'lib'; run('signOut') } }, 'Se déconnecter'), h('button', { className: 'link', onclick: () => dlg.close() }, 'Fermer'))); dlg.showModal()
}
function go (v) { view = v; if (v !== 'admin') draft = null; render(true); main.scrollTop = 0 }
function render (force) {
  if (!S) return
  if (S.booting && !S.installed) { main.replaceChildren(); return }
  if (view === 'admin' && !S.user?.admin) view = 'lib'
  const needAuth = S.accounts && !S.user && !guest
  $('#nav').replaceChildren(...(needAuth ? [] : [['lib', 'Bibliothèque'], ['shop', 'Boutique'], ...(S.user?.admin ? [['admin', 'Administration']] : [])].map(([k, n]) => h('button', { 'aria-current': view === k ? 'page' : null, onclick: () => go(k) }, n))))
  $('#who').replaceChildren(...[(S.offline || S.user?.offline) && h('span', {}, 'Hors connexion'), S.user ? h('button', { onclick: account }, S.user.pseudo) : S.accounts && !needAuth && h('button', { onclick: () => { guest = false; render(true) } }, 'Se connecter')].filter(Boolean))
  $('#strip').replaceChildren(...(S.launcherUpdate ? ['Une nouvelle version du launcher est prête.', h('button', { className: 'btn y', disabled: !!S.job || !!S.pub, onclick: () => run('restartUpdate') }, 'Redémarrer le launcher')] : []))
  // On ne redessine la page que si elle change ; la progression ne met à jour que sa barre.
  const sig = JSON.stringify([view, needAuth, mode, S.content, S.release?.version, S.user, S.offline])
  if (force || sig !== drawn) { if (force || !(view === 'admin' && drawn && !needAuth) && !(needAuth && main.querySelector('.auth'))) { const y = main.scrollTop; main.replaceChildren(...(needAuth ? auth() : view === 'shop' ? shop() : view === 'admin' ? admin() : library())); main.scrollTop = y } drawn = sig } else bar()
  const p = $('#pubp'); if (p) { p.textContent = S.pub ? `${S.pub.phase === 'verify' ? 'Lecture des fichiers' : 'Envoi'} : ${Math.floor(pct(S.pub) * 100)} % (${size(S.pub.done)} sur ${size(S.pub.total)})` : ''; $('#pubb').disabled = !!S.pub }
}
let last = ''
function bar () {
  const a = $('#act'); if (!a) return
  const j = S.job; const key = j ? [j.phase, !!j.paused, !!j.total].join() : ''
  const n = h('div', {}, actionBar())
  if (j && key === last && a.querySelector('.tape')) { // garde la cassette en rotation
    for (const id of ['#ta', '#tb']) a.querySelector(id).setAttribute('r', n.querySelector(id).getAttribute('r'))
    a.querySelector('.meta').replaceWith(n.querySelector('.meta'))
  } else if (a.innerHTML !== n.innerHTML) a.replaceChildren(...n.childNodes)
  last = key
}
$('#winb').addEventListener('click', e => e.target.dataset.w && xl.call('win', e.target.dataset.w))
xl.onState(s => { S = s; render() }); xl.onToast(t => toast(t.text, t.bad)); xl.call('state').then(s => { S = s; render() })
setInterval(() => { if (S && !S.job && !document.querySelector('#act :focus')) bar() }, 1000)
