// Essai complet : vrai launcher, faux service de comptes et vrais téléchargements locaux.
const { _electron } = require('playwright'); const http = require('node:http'); const crypto = require('node:crypto'); const fs = require('node:fs'); const os = require('node:os'); const path = require('node:path')
const sha = b => crypto.createHash('sha256').update(b).digest('hex'); const out = process.argv[2]; const T = fs.mkdtempSync(path.join(os.tmpdir(), 'xe-'))
const ok = (c, m) => { console.log(c ? 'OK  ' : 'RATÉ', m); if (!c) process.exitCode = 1 }
const WIN = process.platform === 'win32'; const made = {}
// Faux jeu : écrit sa version puis attend 2 s. Sous Windows, c'est un vrai .exe compilé sur place.
function exe (v) {
  if (!WIN) return Buffer.from(`#!/bin/sh\necho ${v} > "$PWD/lance.txt"\nsleep 2\n`)
  if (!made[v]) { fs.writeFileSync(`${T}/${v}.cs`, `class P{static void Main(){System.IO.File.WriteAllText("lance.txt","${v}");System.Threading.Thread.Sleep(2000);}}`); require('node:child_process').execFileSync('C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe', ['/nologo', '/target:winexe', `/out:${T}\\${v}.exe`, `${T}\\${v}.cs`]); made[v] = fs.readFileSync(`${T}/${v}.exe`) }
  return made[v]
}
;(async () => {
  const pck = crypto.randomBytes(9e6); const F = {}; let base; let ver = '1.0.0'; let isAdmin = true; let up = true; let content = {}; let slow = 12
  const rel = () => { const m = { 'EXPERIMENT09.exe': exe(ver), 'EXPERIMENT09.pck': ver === '1.0.0' ? pck : crypto.createHash('sha512').update(ver).digest(), 'EXPERIMENT09_contenu.pck': pck }; return { version: ver, exe: 'EXPERIMENT09.exe', notes: 'Corrections.', available_at: new Date().toISOString(), files: Object.entries(m).map(([p, b]) => { F[`/f/${ver}/${p}`] = b; return { path: p, size: b.length, sha256: sha(b), url: `${base}/f/${ver}/${p}` } }) } }
  const srv = http.createServer(async (q, r) => {
    if (!up) return q.socket.destroy()
    let b = ''; for await (const c of q) b += c; b = b && JSON.parse(b); const j = (v, s = 200) => { r.writeHead(s, { 'content-type': 'application/json' }); r.end(JSON.stringify(v)) }; const u = q.url
    if (F[u]) { const f = F[u]; const a = q.headers.range ? +q.headers.range.match(/\d+/)[0] : 0; r.writeHead(a ? 206 : 200, { 'content-length': f.length - a }); for (let i = a; i < f.length; i += 65536) { r.write(f.subarray(i, i + 65536)); await new Promise(x => setTimeout(x, slow)) } return r.end() }
    const sess = { access_token: 'a', refresh_token: 'r', expires_in: 3600, user: { id: 'u1' } }
    if (u.startsWith('/auth/v1/token') || u.startsWith('/auth/v1/signup')) return b.password === 'mauvais00' ? j({ msg: 'Invalid login credentials' }, 400) : j(sess)
    if (u.startsWith('/auth/v1/logout')) return j({})
    if (u.includes('is_admin')) return j(isAdmin); if (u.includes('profiles')) return j([{ id: 'u1', pseudo: 'Testeur' }])
    if (u.includes('content')) { if (q.method === 'PATCH') content = b.data; return j([{ data: content }]) }
    if (u.includes('releases')) return j([rel()]); j({}, 404)
  }); await new Promise(x => srv.listen(0, x)); base = 'http://localhost:' + srv.address().port
  const start = async () => { const app = await _electron.launch({ executablePath: path.join(__dirname, '../app/node_modules/electron/dist/electron' + (WIN ? '.exe' : '')), args: ['--no-sandbox', '--password-store=basic', path.join(__dirname, '../app')], env: { ...process.env, XL_TEST: JSON.stringify({ userData: T + '/u', settings: { dir: T + '/jeu/EXPERIMENT 09' }, cfg: { supabaseUrl: base, supabaseKey: 'k', google: true, githubRepo: 'a/b' } }) } }); const w = await app.firstWindow(); w.setDefaultTimeout(10000); w.on('pageerror', e => ok(false, 'erreur page ' + e)); w.on('console', m => m.type() === 'error' && console.log('console', m.text())); return [app, w] }
  let [app, w] = await start(); const s = n => w.screenshot({ path: `${out}/${n}.png` }); const btn = n => w.getByRole('button', { name: n, exact: true })
  await w.getByRole('heading', { name: 'Se connecter' }).waitFor(); await s('1-connexion')
  const fill = async p => { await w.getByLabel('Adresse e-mail').fill('a@b.fr'); await w.getByLabel(/Mot de passe/).fill(p) }
  await fill('mauvais00'); await w.locator('form .buy').click(); await w.getByText('Adresse ou mot de passe incorrect.').waitFor(); ok(true, 'mauvais mot de passe expliqué')
  await fill('correct00'); await w.locator('form .buy').click(); await btn('Installer').waitFor(); await w.waitForTimeout(500); await s('2-bibliotheque'); { const haut = () => w.evaluate(() => { const t = document.querySelector('.neon').getBoundingClientRect(); const n = document.querySelector('#top').getBoundingClientRect(); const m = document.querySelector('main'); return t.top >= n.bottom - 6 && m.scrollHeight <= m.clientHeight + 1 }); const taille = (x, y) => app.evaluate(({ BrowserWindow }, [a, b]) => BrowserWindow.getAllWindows()[0].setSize(a, b), [x, y]); if (!await haut()) throw new Error('titre coupé'); await taille(940, 620); await w.waitForTimeout(300); await s('2c-petite-fenetre'); if (!await haut()) throw new Error('titre coupé en petite fenêtre'); await taille(1280, 760); await w.waitForTimeout(300) } await btn('Fichiers du jeu').click(); await s('2b-fichiers'); await btn('À la une').click()
  await btn('Installer').click(); await w.waitForTimeout(1500); await s('3-installation'); await btn('Mettre en pause').click(); await btn('Reprendre').waitFor(); ok(true, 'pause'); await btn('Reprendre').click()
  await btn('Jouer').waitFor({ timeout: 15000 }); const D = T + '/jeu/EXPERIMENT 09'; ok(fs.readFileSync(D + '/EXPERIMENT09.pck').equals(pck), 'fichiers installés identiques'); fs.chmodSync(D + '/EXPERIMENT09.exe', 0o755); await s('4-pret')
  await btn('Jouer').click(); await btn('Jeu en cours').waitFor(); await w.waitForTimeout(1000); await btn('Jouer').waitFor(); ok(fs.readFileSync(D + '/lance.txt', 'utf8').trim() === '1.0.0', 'le jeu se lance, sa fermeture est vue')
  ver = '1.1.0'; await w.evaluate(() => xl.call('refresh')); await btn('Mettre à jour').waitFor(); await s('5-mise-a-jour'); await btn('Mettre à jour').click(); await btn('Jouer').waitFor(); ok(fs.existsSync(D + '/lance.txt') && fs.readFileSync(D + '/EXPERIMENT09.pck').length === 64, 'mise à jour sans toucher aux autres fichiers')
  await btn('Administration').click(); await w.getByLabel('Accroche').fill('<b>Nouvelle</b> accroche'); await s('6-admin'); await w.waitForTimeout(300); await btn('Publier la page').click(); await w.getByText('Page publiée').waitFor(); await btn('Bibliothèque').click(); ok(await w.getByText('<b>Nouvelle</b> accroche').count() === 1, 'texte admin publié, jamais interprété comme du code')
  await btn('Boutique').click(); await w.waitForTimeout(400); await s('7-boutique'); await btn('Monstres').click(); await w.waitForTimeout(300); await s('7b-monstres'); await app.close()
  up = false; [app, w] = await start(); await btn('Jouer').waitFor(); await w.getByText('Hors connexion').waitFor(); ok(await btn('Administration').count() === 0, 'hors connexion : jouer oui, admin non'); await s('8-hors-connexion')
  fs.chmodSync(D + '/EXPERIMENT09.exe', 0o755); fs.rmSync(D + '/lance.txt'); await btn('Jouer').click(); await btn('Jeu en cours').waitFor(); await w.waitForTimeout(1000); ok(fs.existsSync(D + '/lance.txt'), 'le jeu se lance hors connexion'); await app.close()
  up = true; isAdmin = false; [app, w] = await start(); await btn('Jouer').waitFor(); await w.waitForTimeout(500); const r = await w.evaluate(() => xl.call('adminSave', {}).then(() => 'permis', e => e.message)); ok(/réservée/.test(r) && await btn('Administration').count() === 0, 'un joueur normal n’a pas accès à l’admin'); await app.close(); srv.closeAllConnections(); srv.close()
})().catch(e => { console.log('RATÉ', e.message.slice(0, 1500)); process.exit(1) })
