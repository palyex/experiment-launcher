// Robot GitHub : assemble la version déposée dans envoi/, la vérifie, l'envoie dans les Releases et écrit jeu.json.
const fs = require('node:fs'); const path = require('node:path')
const { GitHub, assetName } = require('../app/src/publisher'); const { hashFile, checkRelease } = require('../app/src/installer')
const num = v => v.split('.').map(Number); const newer = (a, b) => { const x = num(a); const y = num(b); for (let i = 0; i < Math.max(x.length, y.length); i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) > (y[i] || 0); return false }
async function main ({ envoi, ancien, sortie, gh, tmp }) {
  const v = JSON.parse(fs.readFileSync(path.join(envoi, 'version.json'), 'utf8')); const last = fs.existsSync(ancien) ? JSON.parse(fs.readFileSync(ancien, 'utf8')) : null
  if (!/^\d+\.\d+(\.\d+)*$/.test(v.version)) throw new Error('Numéro de version invalide')
  if (last && !newer(v.version, last.version)) throw new Error(`La version ${v.version} n’est pas plus récente que ${last.version}`)
  if (v.disponible && !(Date.parse(v.disponible) > 0)) throw new Error('Date « disponible » invalide')
  if (!v.fichiers.some(f => /\.pck$/i.test(f.path))) throw new Error('Il manque les fichiers .pck')
  const have = new Map((last?.files || []).map(f => [f.sha256, f.url])); const files = []; let rel = null; fs.mkdirSync(tmp, { recursive: true })
  for (const { path: p, size, sha256, parts } of v.fichiers) {
    let url = have.get(sha256)
    if (!url) {
      const t = path.join(tmp, 'f'); fs.rmSync(t, { force: true })
      for (let i = 0; i < parts; i++) fs.appendFileSync(t, fs.readFileSync(path.join(envoi, 'parts', `${sha256}.${String(i).padStart(3, '0')}`)))
      if (!parts) fs.writeFileSync(t, '')
      if (fs.statSync(t).size !== size || await hashFile(t) !== sha256) throw new Error('Fichier abîmé pendant le dépôt : ' + p)
      rel ??= await gh.release((v.essai ? 'essai-' : 'jeu-') + v.version, 'EXPERIMENT 09 ' + v.version)
      url = await gh.upload(rel, t, assetName(sha256, p)); console.log('envoyé', p, size)
    } else console.log('inchangé', p)
    files.push({ path: p, size, sha256, url })
  }
  const row = { version: v.version, exe: v.exe, notes: v.notes || '', files, available_at: v.disponible || new Date().toISOString() }
  checkRelease(row); fs.writeFileSync(sortie, JSON.stringify(row, null, 1) + '\n'); console.log('Version', v.version, 'prête, disponible', row.available_at); return row
}
module.exports = { main, newer }
if (require.main === module) main({ envoi: 'envoi', ancien: process.argv[2], sortie: process.argv[3], tmp: path.join(process.env.RUNNER_TEMP, 'jeu'), gh: new GitHub({ repo: process.env.GITHUB_REPOSITORY, token: process.env.GH_TOKEN, fetch }) }).catch(e => { console.error('::error::' + e.message); process.exit(1) })
