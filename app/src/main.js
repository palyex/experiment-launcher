'use strict'
const { app, BrowserWindow, ipcMain, dialog, shell, safeStorage, protocol, net, session } = require('electron')
const path = require('node:path'); const fs = require('node:fs'); const fsp = require('node:fs/promises'); const crypto = require('node:crypto')
const { spawn } = require('node:child_process'); const { Readable } = require('node:stream'); const { pathToFileURL } = require('node:url')
const { Installer, UserError, Paused, readState } = require('./installer')
const { Backend } = require('./backend'); const { GitHub, publish, assetName } = require('./publisher')
const { hashFile } = require('./installer')

const TEST = !app.isPackaged && process.env.XL_TEST ? JSON.parse(process.env.XL_TEST) : null
const cfg = { ...require('./config.json'), ...(TEST?.cfg || {}) }
// Le launcher s'appelait Experiment Launcher : on garde son dossier, donc la session, les réglages et les jeux de chacun.
// Sur un PC neuf ce dossier n'existe pas encore : sans lui, le verrou d'ouverture échoue et le launcher se fermait aussitôt.
const donnees = TEST?.userData || path.join(app.getPath('appData'), 'Experiment Launcher')
fs.mkdirSync(donnees, { recursive: true }); app.setPath('userData', donnees)
app.setAppUserModelId('com.experimentlauncher.app')
protocol.registerSchemesAsPrivileged([{ scheme: 'media', privileges: { standard: true, secure: true, stream: true } }])
const seul = process.argv.includes('--sans-verrou') || app.requestSingleInstanceLock({ t: Date.now() }); const premier = seul

const U = (...p) => path.join(app.getPath('userData'), ...p)
const readJ = (f, d) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')) } catch { return d } }
const writeJ = (f, v) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f + '.tmp', JSON.stringify(v)); fs.renameSync(f + '.tmp', f) }
// Démarrage : si la dernière ouverture n'a jamais montré la fenêtre, on recommence sans la carte graphique.
const journal = m => { try { fs.mkdirSync(U(), { recursive: true }); const f = U('demarrage.log'); if (fs.existsSync(f) && fs.statSync(f).size > 200000) fs.rmSync(f); fs.appendFileSync(f, `${new Date().toISOString()} ${app.getVersion()} ${m?.stack || m}\n`) } catch {} }
const avant = readJ(U('demarrage.json'), null); const memeVersion = avant?.version === app.getVersion()
const sansGpu = !!memeVersion && (avant.sansGpu || avant.etat === 'essai')
const demarrage = etat => { try { writeJ(U('demarrage.json'), { version: app.getVersion(), etat, sansGpu }) } catch (e) { journal(e) } }
if (premier) { if (sansGpu) app.disableHardwareAcceleration(); demarrage('essai'); journal(`ouverture ${process.platform} ${require('node:os').release()}${sansGpu ? ', sans carte graphique' : ''}`) }
// Un VYRA (ou un ancien Experiment Launcher) tourne déjà. S'il répond, il montre sa fenêtre ; sinon on propose de le débloquer. Jamais de fermeture muette.
async function dejaOuvert () {
  const t = Date.now(); journal('déjà ouvert ailleurs')
  while (Date.now() - t < 5000) { await new Promise(resolve => setTimeout(resolve, 250)); if ((fs.statSync(U('reponse'), { throwIfNoEntry: false })?.mtimeMs || 0) > t - 3000) return app.exit(0) }
  journal('aucune réponse de l’autre launcher')
  const r = TEST ? { response: 0 } : await dialog.showMessageBox({ type: 'warning', title: 'VYRA', buttons: ['Débloquer et ouvrir', 'Annuler'], defaultId: 0, cancelId: 1, message: 'VYRA est resté bloqué en arrière-plan', detail: 'Une ancienne fenêtre du launcher ne répond plus. VYRA peut la fermer et se rouvrir.' })
  if (r.response === 0) {
    if (process.platform === 'win32') for (const n of ['Experiment Launcher.exe', 'VYRA.exe']) await new Promise(resolve => spawn('taskkill', ['/F', '/IM', n, '/FI', `PID ne ${process.pid}`, '/FI', `USERNAME eq ${process.env.USERNAME}`], { windowsHide: true, stdio: 'ignore' }).once('exit', resolve).once('error', resolve))
    app.relaunch({ args: process.argv.slice(1).filter(a => a !== '--sans-verrou').concat('--sans-verrou') })
  }
  app.exit(0)
}
app.on('child-process-gone', (_e, d) => journal(`processus ${d.type} arrêté : ${d.reason} ${d.exitCode}`))
const secret = name => ({
  load () { try { return JSON.parse(safeStorage.decryptString(fs.readFileSync(U(name)))) } catch { return null } },
  save (v) { if (safeStorage.isEncryptionAvailable()) { fs.mkdirSync(U(), { recursive: true }); fs.writeFileSync(U(name), safeStorage.encryptString(JSON.stringify(v))) } },
  clear () { fs.rmSync(U(name), { force: true }) }
})

let win; let settings; let updater = null
const nf = (u, o) => net.fetch(u, { bypassCustomProtocolHandlers: true, ...o })
const backend = new Backend({ cfg, fetch: nf, store: secret('session.bin') })
const ghKey = secret('envoi.bin')
// État commun aux deux jeux : le compte et le launcher lui-même.
const S = { user: null, booting: true, accounts: backend.online, google: !!cfg.google, appVersion: app.getVersion(), launcherUpdate: null, pub: null }
// Chaque jeu a son contenu, son dossier, son installateur et ses réglages. Rien n'est partagé entre eux.
class Jeu {
  constructor (id, { nom, cache, defauts, catalogue }) {
    Object.assign(this, { id, nom, cache, defauts, catalogue, child: null, held: '', soonT: null })
    this.installer = new Installer({ fetch: nf, hosts: cfg.downloadHosts, allowHttp: !!TEST })
    this.S = { nom, content: defauts, release: null, installed: null, dir: '', job: null, running: false, offline: false, auto: true, speed: null, freeBytes: null }
    this.installer.on('progress', p => { this.S.job = { ...this.S.job, ...p, paused: false }; if (p.speed) this.S.speed = p.speed; push() })
  }

  // EXPERIMENT 09 garde ses réglages à leur place d'origine : rien ne change pour les joueurs déjà installés.
  get reglages () { return this.id === 'experiment09' ? settings : (settings[this.id] ??= {}) }
  regler (v) { Object.assign(this.reglages, v); writeJ(U('settings.json'), settings) }
}
const JEUX = {
  experiment09: new Jeu('experiment09', { nom: 'EXPERIMENT 09', cache: 'catalog.json', defauts: require('./default-content.json'), catalogue: () => backend.catalog() }),
  'ai-industry': new Jeu('ai-industry', { nom: 'AI INDUSTRY', cache: 'catalog-ai-industry.json', defauts: require('./ai-industry.json'), catalogue: () => backend.catalogFile(cfg.aiIndustryUrl) })
}
const tous = Object.values(JEUX); const etat = () => ({ ...S, jeux: Object.fromEntries(tous.map(g => [g.id, g.S])) })
const push = () => { if (win && !win.isDestroyed()) win.webContents.send('state', etat()) }

async function refreshInstall (g) {
  const s = g.S; s.dir = g.reglages.dir; const st = await readState(s.dir)
  s.installed = st ? { version: st.version, size: st.files.reduce((a, f) => a + f.size, 0), exe: st.exe } : null
  let d = s.dir; while (!fs.existsSync(d) && path.dirname(d) !== d) d = path.dirname(d)
  const x = await fsp.statfs(d).catch(() => null); s.freeBytes = x ? x.bavail * x.bsize : null
  if (s.release) { const p = await g.installer.plan(s.release, s.dir).catch(() => null); s.toDownload = p ? p.bytes : null }
}
// Le trailer et les images fournis avec le launcher restent en place tant qu'on n'en publie pas d'autres.
const fill = (g, c) => { const d = g.defauts; const o = { ...d, ...c }; for (const k of ['hero', 'trailer', 'shots', 'chapters']) if (!o[k]?.length) o[k] = d[k]; return o }
async function refreshGame (g) {
  try {
    const c = await g.catalogue()
    if (c) {
      if (c.partial && g.S.release && !(c.release && Date.parse(c.release.available_at) > Date.parse(g.S.release.available_at))) c.release = g.S.release
      g.S.content = fill(g, c.content); g.S.release = c.release; writeJ(U(g.cache), { content: c.content, release: c.release })
      clearTimeout(g.soonT); const w = c.soon ? Date.parse(c.soon) - Date.now() : 0; if (w > 0 && w < 2 ** 31) g.soonT = setTimeout(() => refreshGame(g), w + 1500 + Math.random() * 15000)
    }
    g.S.offline = false
  } catch { g.S.offline = true }
  await refreshInstall(g); push(); autoUpdateGame(g)
}
const refreshCatalog = () => Promise.all(tous.map(refreshGame)).then(() => {})
// Mise à jour d'un jeu sans rien demander : dès qu'une version sort, s'il est installé et fermé.
const say = (text, bad) => { if (win && !win.isDestroyed()) win.webContents.send('toast', { text, bad }) }
async function autoUpdateGame (g) {
  const s = g.S; const v = s.release?.version
  if (!s.auto || !v || !s.installed || s.installed.version === v || g.held === v || s.job || S.pub || s.running || s.offline || g.installer.busy || (backend.online && !S.user)) return
  say(`Mise à jour ${v} de ${g.nom} trouvée. Elle se télécharge toute seule.`)
  try { const r = await install(g); if (r.ok) say(`${g.nom} est à jour, version ${v}.`) } catch (e) { g.held = v; say(e instanceof UserError ? e.message : `La mise à jour de ${g.nom} a échoué. Touche « Mettre à jour » pour réessayer.`, true) }
}

// Images et trailer : copiés une fois sur le PC, donc visibles aussi hors connexion.
const EXT = { '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.webp': 'image/webp', '.mp4': 'video/mp4', '.webm': 'video/webm' }
const pending = new Map()
function media (url) {
  const u = new URL(url); const ext = path.extname(u.pathname).toLowerCase()
  if (!EXT[ext] || (!TEST && (u.protocol !== 'https:' || !cfg.downloadHosts.includes(u.hostname)))) throw new UserError('Ce média n’est pas autorisé.')
  const name = crypto.createHash('sha256').update(url).digest('hex').slice(0, 40) + ext; const file = U('media', name)
  if (fs.existsSync(file)) return Promise.resolve('media://m/' + name)
  if (!pending.has(name)) pending.set(name, (async () => {
    const r = await nf(url); if (!r.ok) throw new UserError('Ce média est indisponible pour le moment.')
    await fsp.mkdir(U('media'), { recursive: true })
    await fsp.writeFile(file + '.part', Readable.fromWeb(r.body)); await fsp.rename(file + '.part', file)
    return 'media://m/' + name
  })().finally(() => pending.delete(name)))
  return pending.get(name)
}
function serveMedia (req) {
  const name = path.basename(new URL(req.url).pathname); const file = U('media', name)
  if (!/^[a-f0-9]{40}\.\w+$/.test(name) || !fs.existsSync(file)) return new Response(null, { status: 404 })
  const size = fs.statSync(file).size; const m = /bytes=(\d+)-(\d*)/.exec(req.headers.get('range') || '')
  const a = m ? +m[1] : 0; const b = m && m[2] ? Math.min(+m[2], size - 1) : size - 1
  if (a >= size) return new Response(null, { status: 416 })
  return new Response(Readable.toWeb(fs.createReadStream(file, { start: a, end: b })), { status: m ? 206 : 200, headers: { 'Content-Type': EXT[path.extname(name)], 'Content-Length': String(b - a + 1), 'Accept-Ranges': 'bytes', ...(m ? { 'Content-Range': `bytes ${a}-${b}/${size}` } : {}) } })
}

async function install (g, verify) {
  const s = g.S
  if (s.running) throw new UserError('Ferme le jeu avant de le mettre à jour.')
  if (!s.release) throw new UserError('Aucune version n’est encore disponible.')
  if (backend.online && !S.user) throw new UserError('Connecte-toi pour installer le jeu.')
  if (g.installer.busy) throw new UserError('Une installation est déjà en cours.')
  s.job = { phase: 'prepare', done: 0, total: 0 }; push()
  try {
    const r = await g.installer.install(s.release, s.dir, { verify: !!verify }); s.job = null
    if (s.speed) { settings.speed = s.speed; writeJ(U('settings.json'), settings) }
    return { ok: verify ? (r.downloaded ? `${g.nom} est réparé.` : 'Tous les fichiers sont en bon état.') : `${g.nom} est prêt.` }
  } catch (e) {
    if (e instanceof Paused) { s.job = { ...s.job, paused: true }; return {} }
    s.job = null; throw e
  } finally { await refreshInstall(g); push() }
}
async function play (g) {
  const s = g.S; if (s.running) return
  if (g.installer.busy) throw new UserError('Attends la fin de l’installation.')
  const st = await readState(s.dir); if (!st) throw new UserError('Installe d’abord le jeu.')
  const exe = path.join(s.dir, ...st.exe.split('/'))
  if (!fs.existsSync(exe)) throw new UserError('Le fichier du jeu a disparu, peut-être bloqué par l’antivirus. Lance « Vérifier les fichiers ».')
  const child = g.child = spawn(exe, [], { cwd: path.dirname(exe), detached: true, stdio: 'ignore' })
  await new Promise((resolve, reject) => { child.once('spawn', resolve); child.once('error', () => reject(new UserError('Windows n’a pas pu lancer le jeu.'))) })
  child.unref(); s.running = true; push(); const t = Date.now()
  child.once('exit', code => { g.child = null; s.running = false; push(); refreshGame(g); if (code && Date.now() - t < 20000) say(`${g.nom} s’est fermé tout de suite. Essaie « Vérifier les fichiers » dans les fichiers du jeu.`, true) })
}
const needAdmin = () => { if (!S.user?.admin || JEUX.experiment09.S.offline) throw new UserError('Cette page est réservée à l’administrateur connecté.') }
const gh = () => { const k = ghKey.load(); if (!k) throw new UserError('Ajoute d’abord ta clé d’envoi GitHub.'); return new GitHub({ repo: cfg.githubRepo, token: k.token, fetch: nf }) }
const setUser = async p => { if (p && !p.confirm) { S.user = p; await refreshCatalog() } return p?.confirm ? { confirm: true } : {} }

// `g` : le jeu dont la page est ouverte. L'espace admin ne concerne qu'EXPERIMENT 09.
const api = {
  state: () => etat(),
  refresh: () => refreshCatalog(),
  signIn: a => backend.signIn(a).then(setUser),
  signUp: a => backend.signUp(a).then(setUser),
  google: () => backend.signInGoogle(u => shell.openExternal(u)).then(async p => { win.focus(); return setUser(p) }),
  signOut: async () => { await backend.signOut(); S.user = null; push() },
  rename: async a => { S.user = await backend.rename(a); push() },
  install: (v, g) => install(g, v),
  play: (_v, g) => play(g),
  pause: (_v, g) => g.installer.pause(),
  setAuto: (v, g) => { g.S.auto = !!v; g.regler({ auto: !!v }); g.held = ''; push(); autoUpdateGame(g) },
  cancel: async (_v, g) => {
    const s = g.S; const i = g.installer; g.held = s.release?.version || ''
    if (i.busy) { i.pause(); while (i.busy) await new Promise(resolve => setTimeout(resolve, 50)) }
    await i.recover(s.dir); await fsp.rm(path.join(s.dir, '.experiment-maj'), { recursive: true, force: true }); if (!s.installed) await fsp.rmdir(s.dir).catch(() => {})
    s.job = null; await refreshInstall(g); push()
  },
  chooseDir: async (_v, g) => {
    if (g.S.installed || g.S.job) throw new UserError('Le dossier se choisit avant l’installation.')
    const r = await dialog.showOpenDialog(win, { title: `Où installer ${g.nom} ?`, properties: ['openDirectory', 'createDirectory'] })
    if (r.canceled) return
    const d = r.filePaths[0]; g.regler({ dir: path.basename(d) === g.nom ? d : path.join(d, g.nom) }); await refreshInstall(g); push()
  },
  openDir: (_v, g) => shell.openPath(g.S.dir),
  uninstall: async (_v, g) => {
    if (g.S.running || g.installer.busy) throw new UserError('Ferme le jeu d’abord.')
    const r = await dialog.showMessageBox(win, { type: 'warning', buttons: ['Annuler', 'Désinstaller'], cancelId: 0, defaultId: 0, message: `Désinstaller ${g.nom} ?`, detail: 'Les fichiers du jeu seront retirés.' + (g.id === 'experiment09' ? ' Tes sauvegardes sont gardées.' : '') })
    if (r.response !== 1) return
    await g.installer.uninstall(g.S.dir); await refreshInstall(g); push(); return { ok: `${g.nom} est désinstallé.` }
  },
  media: url => media(url),
  restartUpdate: () => updater?.quitAndInstall(true, true), // sans assistant, puis relance
  win: a => { if (a === 'min') win.minimize(); else if (a === 'max') win.isMaximized() ? win.unmaximize() : win.maximize(); else win.close() },
  adminInfo: () => { needAdmin(); return { key: !!ghKey.load(), repo: cfg.githubRepo } },
  adminKey: async t => { needAdmin(); const token = String(t || '').trim(); await new GitHub({ repo: cfg.githubRepo, token, fetch: nf }).checkWrite(); if (!safeStorage.isEncryptionAvailable()) throw new UserError('Ce PC ne permet pas de garder la clé en sécurité.'); ghKey.save({ token }); return { ok: 'Clé vérifiée et enregistrée. Tu peux envoyer le jeu.' } },
  adminMedia: async kind => {
    needAdmin(); const g = gh(); const video = kind === 'trailer'
    const r = await dialog.showOpenDialog(win, { properties: kind === 'shots' ? ['openFile', 'multiSelections'] : ['openFile'], filters: [video ? { name: 'Vidéo', extensions: ['mp4', 'webm'] } : { name: 'Image', extensions: ['jpg', 'jpeg', 'png', 'webp'] }] })
    if (r.canceled) return []
    const rel = await g.release('medias', 'Médias du launcher'); const out = []
    for (const f of r.filePaths) out.push(await g.upload(rel, f, assetName(await hashFile(f), path.basename(f))))
    return out
  },
  adminSave: async c => { needAdmin(); await backend.saveContent(c); await refreshCatalog(); return { ok: 'Page publiée. Les joueurs la voient maintenant.' } },
  adminPickGame: async () => { needAdmin(); const r = await dialog.showOpenDialog(win, { title: 'Dossier qui contient les nouveaux fichiers du jeu', properties: ['openDirectory'] }); return r.canceled ? null : r.filePaths[0] },
  adminPublish: async a => {
    needAdmin(); if (S.pub) throw new UserError('Un envoi est déjà en cours.')
    try { await publish({ gh: gh(), backend, ...a, onProgress: p => { if (Date.now() - (S.pubT || 0) > 200) { S.pubT = Date.now(); S.pub = p; push() } } }); await refreshCatalog(); return { ok: `Version ${a.version} publiée.` } } finally { S.pub = null; push() }
  }
}
ipcMain.handle('api', async (e, name, arg, jeu = 'experiment09') => {
  if (e.senderFrame !== win?.webContents.mainFrame || !Object.hasOwn(api, name) || !Object.hasOwn(JEUX, jeu)) return { error: 'Action inconnue.' }
  try { return { value: await api[name](arg, JEUX[jeu]) } } catch (err) {
    if (!(err instanceof UserError)) console.error(name, err)
    return { error: err instanceof UserError ? err.message : 'Une erreur inattendue est survenue. Réessaie.' }
  }
})

app.whenReady().then(async () => {
  if (!premier) return dejaOuvert()
  if (TEST) safeStorage.setUsePlainTextEncryption?.(true)
  const base = path.join(process.env.LOCALAPPDATA || app.getPath('home'), 'Experiment Games')
  settings = { ...readJ(U('settings.json'), {}), ...(TEST?.settings || {}) }
  for (const g of tous) { const r = g.reglages; r.dir ||= path.join(base, g.nom); g.S.speed = settings.speed || null; g.S.auto = r.auto !== false }
  const before = settings.version; if (before !== app.getVersion()) { settings.version = app.getVersion(); writeJ(U('settings.json'), settings) }
  if (TEST) global.xlTest = { S, JEUX, push }
  for (const g of tous) { const c = readJ(U(g.cache), null); if (c) { g.S.content = fill(g, c.content); g.S.release = c.release } }
  protocol.handle('media', serveMedia)
  session.defaultSession.setPermissionRequestHandler((_wc, p, cb) => cb(p === 'fullscreen'))
  win = new BrowserWindow({ width: 1280, height: 760, minWidth: 940, minHeight: 620, frame: false, show: false, backgroundColor: '#050102', title: 'VYRA', webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, spellcheck: false } })
  let vue = false; const montrer = raison => { if (vue || win.isDestroyed()) return; vue = true; win.show(); journal(`fenêtre affichée (${raison})`) }
  const secours = setTimeout(() => montrer('sans attendre la page'), 6000) // jamais de launcher ouvert mais invisible
  let relances = 0; win.webContents.on('render-process-gone', (_e, d) => { journal(`page arrêtée : ${d.reason} ${d.exitCode}`); if (relances++ < 2 && !win.isDestroyed()) win.reload() })
  win.webContents.on('did-fail-load', (_e, c, t) => journal(`page non chargée : ${c} ${t}`))
  win.once('ready-to-show', () => { clearTimeout(secours); montrer('prête'); demarrage('ok'); if (before && before !== app.getVersion()) setTimeout(() => say(`Launcher mis à jour, version ${app.getVersion()}.`), 1500) })
  win.webContents.setWindowOpenHandler(() => ({ action: 'deny' })); win.webContents.on('will-navigate', e => e.preventDefault())
  win.on('close', () => { for (const g of tous) if (g.installer.busy) g.installer.pause() })
  win.loadURL(pathToFileURL(path.join(__dirname, '../ui/index.html')).href)
  await Promise.all(tous.map(async g => { await g.installer.recover(g.reglages.dir).catch(() => {}); await refreshInstall(g) })); push()
  if (backend.online) S.user = await backend.restore().catch(() => null)
  S.booting = false; await refreshCatalog()
  setInterval(() => { if (!S.pub) for (const g of tous) if (!g.S.job) refreshGame(g) }, 5 * 60000)
  if (app.isPackaged && fs.existsSync(path.join(process.resourcesPath, 'app-update.yml'))) {
    updater = require('electron-updater').autoUpdater
    // Journal de la dernière session, utile si une mise à jour échoue chez un joueur.
    const log = l => m => { try { fs.appendFileSync(U('maj.log'), `${new Date().toISOString()} ${l} ${m?.stack || m}\n`) } catch {} }
    fs.rmSync(U('maj.log.ancien'), { force: true }); if (fs.existsSync(U('maj.log'))) fs.renameSync(U('maj.log'), U('maj.log.ancien'))
    updater.logger = { info: log('info'), warn: log('attention'), error: log('erreur'), debug: () => {} }
    const lu = (v, x) => { S.launcherUpdate = { version: v, ...x }; push() }; let nv = ''
    updater.on('update-available', i => { nv = i.version; if (!S.launcherUpdate?.ready) lu(nv, { pct: 0 }) })
    updater.on('download-progress', p => { const n = Math.floor(p.percent); if (n !== S.launcherUpdate?.pct) lu(nv, { pct: n }) })
    updater.on('update-downloaded', i => lu(i.version, { ready: true })); updater.on('error', () => { if (S.launcherUpdate && !S.launcherUpdate.ready) { S.launcherUpdate = null; push() } })
    updater.checkForUpdates().catch(() => {}); setInterval(() => { if (!S.launcherUpdate) updater.checkForUpdates().catch(() => {}) }, 15 * 60000)
  }
}).catch(e => {
  journal(e); if (win && !win.isDestroyed() && win.isVisible()) return
  dialog.showErrorBox('VYRA n’a pas pu démarrer', `${e?.message || e}\n\nEnvoie une photo de ce message. Détails : ${U('demarrage.log')}`); app.exit(1)
})
app.on('second-instance', () => { try { fs.writeFileSync(U('reponse'), '') } catch {} if (!win) return; if (win.isDestroyed()) { app.relaunch(); app.exit(0); return } if (win.isMinimized()) win.restore(); win.show(); win.focus() })
app.on('window-all-closed', () => app.quit())
