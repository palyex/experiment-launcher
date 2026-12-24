'use strict'
const { app, BrowserWindow, ipcMain, dialog, shell, safeStorage, protocol, net, session } = require('electron')
const path = require('node:path'); const fs = require('node:fs'); const fsp = require('node:fs/promises'); const crypto = require('node:crypto')
const { spawn } = require('node:child_process'); const { Readable } = require('node:stream'); const { pathToFileURL } = require('node:url')
const { Installer, UserError, Paused, readState } = require('./installer')
const { Backend } = require('./backend'); const { GitHub, publish, assetName } = require('./publisher')
const { hashFile } = require('./installer')

const TEST = !app.isPackaged && process.env.XL_TEST ? JSON.parse(process.env.XL_TEST) : null
const cfg = { ...require('./config.json'), ...(TEST?.cfg || {}) }
if (TEST?.userData) app.setPath('userData', TEST.userData)
app.setAppUserModelId('com.experimentlauncher.app')
protocol.registerSchemesAsPrivileged([{ scheme: 'media', privileges: { standard: true, secure: true, stream: true } }])
if (!app.requestSingleInstanceLock()) app.quit()

const U = (...p) => path.join(app.getPath('userData'), ...p)
const readJ = (f, d) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')) } catch { return d } }
const writeJ = (f, v) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f + '.tmp', JSON.stringify(v)); fs.renameSync(f + '.tmp', f) }
const secret = name => ({
  load () { try { return JSON.parse(safeStorage.decryptString(fs.readFileSync(U(name)))) } catch { return null } },
  save (v) { if (safeStorage.isEncryptionAvailable()) { fs.mkdirSync(U(), { recursive: true }); fs.writeFileSync(U(name), safeStorage.encryptString(JSON.stringify(v))) } },
  clear () { fs.rmSync(U(name), { force: true }) }
})

let win; let child = null; let settings; let updater = null
const nf = (u, o) => net.fetch(u, { bypassCustomProtocolHandlers: true, ...o })
const installer = new Installer({ fetch: nf, hosts: cfg.downloadHosts, allowHttp: !!TEST })
const backend = new Backend({ cfg, fetch: nf, store: secret('session.bin') })
const ghKey = secret('envoi.bin')
const S = { user: null, booting: true, content: require('./default-content.json'), release: null, installed: null, dir: '', job: null, running: false, offline: false, accounts: backend.online, google: !!cfg.google, appVersion: app.getVersion(), launcherUpdate: null, auto: true, speed: null, freeBytes: null }
const push = () => { if (win && !win.isDestroyed()) win.webContents.send('state', S) }

async function refreshInstall () {
  S.dir = settings.dir; const st = await readState(S.dir)
  S.installed = st ? { version: st.version, size: st.files.reduce((a, f) => a + f.size, 0), exe: st.exe } : null
  let d = S.dir; while (!fs.existsSync(d) && path.dirname(d) !== d) d = path.dirname(d)
  const s = await fsp.statfs(d).catch(() => null); S.freeBytes = s ? s.bavail * s.bsize : null
  if (S.release) { const p = await installer.plan(S.release, S.dir).catch(() => null); S.toDownload = p ? p.bytes : null }
}
// Le trailer et les images fournis avec le launcher restent en place tant que l'admin n'en choisit pas d'autres.
const fill = c => { const d = require('./default-content.json'); const o = { ...d, ...c }; for (const k of ['hero', 'trailer', 'shots', 'chapters']) if (!o[k]?.length) o[k] = d[k]; return o }
let soonT
async function refreshCatalog () {
  try {
    const c = await backend.catalog()
    if (c) {
      if (c.partial && S.release && !(c.release && Date.parse(c.release.available_at) > Date.parse(S.release.available_at))) c.release = S.release
      S.content = fill(c.content); S.release = c.release; writeJ(U('catalog.json'), { content: c.content, release: c.release })
      clearTimeout(soonT); const w = c.soon ? Date.parse(c.soon) - Date.now() : 0; if (w > 0 && w < 2 ** 31) soonT = setTimeout(refreshCatalog, w + 1500 + Math.random() * 15000)
    }
    S.offline = false
  } catch { S.offline = true }
  await refreshInstall(); push(); autoUpdateGame()
}
// Mise à jour du jeu sans rien demander : dès qu'une version sort, si le jeu est installé et fermé.
let held = ''; const say = (text, bad) => { if (win && !win.isDestroyed()) win.webContents.send('toast', { text, bad }) }
async function autoUpdateGame () {
  const v = S.release?.version
  if (!S.auto || !v || !S.installed || S.installed.version === v || held === v || S.job || S.pub || S.running || S.offline || installer.busy || (backend.online && !S.user)) return
  say(`Mise à jour ${v} du jeu trouvée. Elle se télécharge toute seule.`)
  try { const r = await install(); if (r.ok) say(`Le jeu est à jour, version ${v}.`) } catch (e) { held = v; say(e instanceof UserError ? e.message : 'La mise à jour du jeu a échoué. Touche « Mettre à jour » pour réessayer.', true) }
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

installer.on('progress', p => { S.job = { ...S.job, ...p, paused: false }; if (p.speed) S.speed = p.speed; push() })
async function install (verify) {
  if (S.running) throw new UserError('Ferme le jeu avant de le mettre à jour.')
  if (!S.release) throw new UserError('Aucune version n’est encore disponible.')
  if (backend.online && !S.user) throw new UserError('Connecte-toi pour installer le jeu.')
  S.job = { phase: 'prepare', done: 0, total: 0 }; push()
  try {
    const r = await installer.install(S.release, S.dir, { verify: !!verify }); S.job = null
    if (S.speed) { settings.speed = S.speed; writeJ(U('settings.json'), settings) }
    return { ok: verify ? (r.downloaded ? 'Le jeu est réparé.' : 'Tous les fichiers sont en bon état.') : 'Le jeu est prêt.' }
  } catch (e) {
    if (e instanceof Paused) { S.job = { ...S.job, paused: true }; return {} }
    S.job = null; throw e
  } finally { await refreshInstall(); push() }
}
async function play () {
  if (S.running) return
  if (installer.busy) throw new UserError('Attends la fin de l’installation.')
  const st = await readState(S.dir); if (!st) throw new UserError('Installe d’abord le jeu.')
  const exe = path.join(S.dir, ...st.exe.split('/'))
  if (!fs.existsSync(exe)) throw new UserError('Le fichier du jeu a disparu, peut-être bloqué par l’antivirus. Lance « Vérifier les fichiers ».')
  child = spawn(exe, [], { cwd: path.dirname(exe), detached: true, stdio: 'ignore' })
  await new Promise((resolve, reject) => { child.once('spawn', resolve); child.once('error', () => reject(new UserError('Windows n’a pas pu lancer le jeu.'))) })
  child.unref(); S.running = true; push(); const t = Date.now()
  child.once('exit', code => { child = null; S.running = false; push(); refreshCatalog(); if (code && Date.now() - t < 20000 && !win.isDestroyed()) win.webContents.send('toast', { bad: true, text: 'Le jeu s’est fermé tout de suite. Essaie « Vérifier les fichiers » dans les options.' }) })
}
const needAdmin = () => { if (!S.user?.admin || S.offline) throw new UserError('Cette page est réservée à l’administrateur connecté.') }
const gh = () => { const k = ghKey.load(); if (!k) throw new UserError('Ajoute d’abord ta clé d’envoi GitHub.'); return new GitHub({ repo: cfg.githubRepo, token: k.token, fetch: nf }) }
const setUser = async p => { if (p && !p.confirm) { S.user = p; await refreshCatalog() } return p?.confirm ? { confirm: true } : {} }

const api = {
  state: () => S,
  refresh: refreshCatalog,
  signIn: a => backend.signIn(a).then(setUser),
  signUp: a => backend.signUp(a).then(setUser),
  google: () => backend.signInGoogle(u => shell.openExternal(u)).then(async p => { win.focus(); return setUser(p) }),
  signOut: async () => { await backend.signOut(); S.user = null; push() },
  rename: async a => { S.user = await backend.rename(a); push() },
  install, play,
  pause: () => installer.pause(),
  setAuto: v => { S.auto = settings.auto = !!v; writeJ(U('settings.json'), settings); held = ''; push(); autoUpdateGame() },
  cancel: async () => { held = S.release?.version || ''; if (installer.busy) { installer.pause(); while (installer.busy) await new Promise(resolve => setTimeout(resolve, 50)) } await installer.recover(S.dir); await fsp.rm(path.join(S.dir, '.experiment-maj'), { recursive: true, force: true }); if (!S.installed) await fsp.rmdir(S.dir).catch(() => {}); S.job = null; await refreshInstall(); push() },
  chooseDir: async () => {
    if (S.installed || S.job) throw new UserError('Le dossier se choisit avant l’installation.')
    const r = await dialog.showOpenDialog(win, { title: 'Où installer EXPERIMENT 09 ?', properties: ['openDirectory', 'createDirectory'] })
    if (r.canceled) return
    const d = r.filePaths[0]; settings.dir = path.basename(d) === 'EXPERIMENT 09' ? d : path.join(d, 'EXPERIMENT 09')
    writeJ(U('settings.json'), settings); await refreshInstall(); push()
  },
  openDir: () => shell.openPath(S.dir),
  uninstall: async () => {
    if (S.running || installer.busy) throw new UserError('Ferme le jeu d’abord.')
    const r = await dialog.showMessageBox(win, { type: 'warning', buttons: ['Annuler', 'Désinstaller'], cancelId: 0, defaultId: 0, message: 'Désinstaller EXPERIMENT 09 ?', detail: 'Les fichiers du jeu seront retirés. Tes sauvegardes sont gardées.' })
    if (r.response !== 1) return
    await installer.uninstall(S.dir); await refreshInstall(); push(); return { ok: 'Le jeu est désinstallé.' }
  },
  media,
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
ipcMain.handle('api', async (e, name, arg) => {
  if (e.senderFrame !== win?.webContents.mainFrame || !Object.hasOwn(api, name)) return { error: 'Action inconnue.' }
  try { return { value: await api[name](arg) } } catch (err) {
    if (!(err instanceof UserError)) console.error(name, err)
    return { error: err instanceof UserError ? err.message : 'Une erreur inattendue est survenue. Réessaie.' }
  }
})

app.whenReady().then(async () => {
  if (TEST) safeStorage.setUsePlainTextEncryption?.(true)
  settings = { dir: path.join(process.env.LOCALAPPDATA || app.getPath('home'), 'Experiment Games', 'EXPERIMENT 09'), ...readJ(U('settings.json'), {}), ...(TEST?.settings || {}) }
  S.speed = settings.speed || null; S.auto = settings.auto !== false
  const before = settings.version; if (before !== app.getVersion()) { settings.version = app.getVersion(); writeJ(U('settings.json'), settings) }
  if (TEST) global.xlTest = { S, push }
  const c = readJ(U('catalog.json'), null); if (c) { S.content = fill(c.content); S.release = c.release }
  protocol.handle('media', serveMedia)
  session.defaultSession.setPermissionRequestHandler((_wc, p, cb) => cb(p === 'fullscreen'))
  win = new BrowserWindow({ width: 1280, height: 760, minWidth: 940, minHeight: 620, frame: false, show: false, backgroundColor: '#050102', title: 'Experiment Launcher', webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, spellcheck: false } })
  win.once('ready-to-show', () => { win.show(); if (before && before !== app.getVersion()) setTimeout(() => say(`Launcher mis à jour, version ${app.getVersion()}.`), 1500) })
  win.webContents.setWindowOpenHandler(() => ({ action: 'deny' })); win.webContents.on('will-navigate', e => e.preventDefault())
  win.on('close', e => { if (installer.busy) installer.pause() })
  win.loadURL(pathToFileURL(path.join(__dirname, '../ui/index.html')).href)
  await installer.recover(settings.dir).catch(() => {})
  await refreshInstall(); if (S.installed) push()
  if (backend.online) S.user = await backend.restore().catch(() => null)
  S.booting = false; await refreshCatalog()
  setInterval(() => { if (!S.job && !S.pub) refreshCatalog() }, 5 * 60000)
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
})
app.on('second-instance', () => { if (win?.isMinimized()) win.restore(); win?.focus() })
app.on('window-all-closed', () => app.quit())
