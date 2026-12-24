// Dépose une version du jeu pour publication automatique dans le launcher.
// Dans un clone de ce dépôt :  node outils/envoyer-jeu.js <dossier du jeu> <version> "<nouveautés>" [date ISO de mise à disposition]
// Le dossier contient directement EXPERIMENT09.exe, les .pck et les .dll. ESSAI=1 : tout est vérifié, rien n'est montré aux joueurs.
const fs = require('node:fs'); const path = require('node:path'); const { execFileSync } = require('node:child_process')
const { listFiles } = require('../app/src/publisher'); const { hashFile } = require('../app/src/installer')
const R = path.join(__dirname, '..'); const git = (...a) => execFileSync('git', a, { cwd: R, stdio: ['ignore', 'pipe', 'inherit'] }).toString().trim(); const PART = 45 * 2 ** 20
;(async () => {
  const [dir, version, notes = '', disponible] = process.argv.slice(2); if (!dir || !/^\d+\.\d+(\.\d+)*$/.test(version || '')) throw new Error('Usage : node outils/envoyer-jeu.js <dossier> <version> "<nouveautés>" [date ISO]')
  const essai = !!process.env.ESSAI; const branch = 'jeu-' + version
  git('fetch', '-q', 'origin', 'main'); git('checkout', '-q', '-B', branch, 'FETCH_HEAD')
  const last = !essai && fs.existsSync(path.join(R, 'docs/jeu.json')) ? JSON.parse(fs.readFileSync(path.join(R, 'docs/jeu.json'), 'utf8')) : null; const have = new Set((last?.files || []).map(f => f.sha256))
  const files = await listFiles(dir); const exe = files.find(f => /^experiment.*\.exe$/i.test(f.path))?.path; if (!exe) throw new Error('EXPERIMENT09.exe introuvable dans ce dossier')
  const push = m => { git('add', '-f', 'envoi'); git('commit', '-qm', m); for (let i = 0; ; i++) { try { git('push', '-q', '--force', 'origin', branch); break } catch (e) { if (i === 3) throw e; execFileSync('sleep', [String(4 * 2 ** i)]) } } }
  fs.mkdirSync(path.join(R, 'envoi/parts'), { recursive: true }); const fichiers = []
  for (const f of files) {
    const sha256 = await hashFile(path.join(dir, f.path)); let parts = 0
    if (!have.has(sha256)) {
      const fd = fs.openSync(path.join(dir, f.path)); const b = Buffer.alloc(PART); let n
      while ((n = fs.readSync(fd, b, 0, PART, null)) > 0) { const p = path.join(R, 'envoi/parts', `${sha256}.${String(parts++).padStart(3, '0')}`); fs.writeFileSync(p, b.subarray(0, n)); if (n === PART) { push(`${f.path}, partie ${parts}`); console.log(f.path, 'partie', parts) } }
      fs.closeSync(fd)
    } else console.log('inchangé', f.path)
    fichiers.push({ path: f.path, size: f.size, sha256, parts })
  }
  fs.writeFileSync(path.join(R, 'envoi/version.json'), JSON.stringify({ version, exe, notes, ...(disponible ? { disponible } : {}), ...(essai ? { essai } : {}), fichiers }, null, 1)); push(`EXPERIMENT 09 ${version}`)
  git('checkout', '-q', '--detach', 'origin/main'); console.log(`Déposé. Suivi : https://github.com/palyex/experiment-launcher/actions/workflows/jeu.yml`)
})().catch(e => { console.error('ÉCHEC', e.message); process.exit(1) })
