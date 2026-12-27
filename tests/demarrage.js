// Démarrage : ouverture normale, puis secours sans carte graphique après une ouverture ratée, puis réglages illisibles.
const { _electron } = require('playwright'); const fs = require('node:fs'); const os = require('node:os'); const path = require('node:path'); const A = path.join(__dirname, '../app'); const T = path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'dem-')), 'Experiment Launcher') // n'existe pas encore, comme sur un PC neuf
const exe = require(path.join(A, 'node_modules/electron')); const J = path.join(T, 'demarrage.json'); const V = require('../app/package.json').version
const ouvrir = async () => { const a = await _electron.launch({ executablePath: exe, args: [...(process.platform === 'linux' ? ['--no-sandbox', '--password-store=basic'] : []), A], env: { ...process.env, XL_TEST: JSON.stringify({ userData: T, cfg: { supabaseUrl: '', supabaseKey: '', gameUrl: '', aiIndustryUrl: '' } }) } }); await a.firstWindow(); let v = false; for (let i = 0; i < 40 && !v; i++) { v = await a.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows().some(w => w.isVisible())); await new Promise(resolve => setTimeout(resolve, 250)) } await new Promise(resolve => setTimeout(resolve, 500)); const j = JSON.parse(fs.readFileSync(J)); await a.close(); return { v, ...j } }
const ok = (c, m) => { console.log(c ? 'OK  ' : 'RATÉ', m); if (!c) process.exitCode = 1 }
;(async () => {
  let r = await ouvrir(); ok(r.v && r.etat === 'ok' && !r.sansGpu, 'première ouverture sur un PC neuf')
  fs.writeFileSync(J, JSON.stringify({ version: V, etat: 'essai' })); r = await ouvrir(); ok(r.v && r.etat === 'ok' && r.sansGpu, 'secours sans carte graphique')
  r = await ouvrir(); ok(r.v && r.sansGpu, 'le secours est retenu')
  for (const f of ['settings.json', 'catalog.json', 'session.bin', 'demarrage.json']) fs.writeFileSync(path.join(T, f), '\0\0cassé'); r = await ouvrir(); ok(r.v && r.etat === 'ok', 'fichiers abîmés')
  for (const f of ['settings.json', 'catalog.json', 'demarrage.json']) fs.writeFileSync(path.join(T, f), 'null'); fs.writeFileSync(path.join(T, 'settings.json'), '{"dir":"Z:\\\\absent\\\\EXPERIMENT 09","ai-industry":null}'); r = await ouvrir(); ok(r.v, 'disque absent')
})().catch(e => { console.log('RATÉ', e.message.slice(0, 600)); process.exit(1) })
