// Robot GitHub : assemble la version déposée dans envoi/, la vérifie, l'envoie dans les Releases et écrit jeu.json.
const fs = require('node:fs'); const path = require('node:path')
const { GitHub, assetName } = require('../app/src/publisher'); const JEUX = require('./jeux'); const { hashFile, checkRelease, SMALL } = require('../app/src/installer')
const num = v => v.split('.').map(Number); const newer = (a, b) => { const x = num(a); const y = num(b); for (let i = 0; i < Math.max(x.length, y.length); i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) > (y[i] || 0); return false }
async function main ({ envoi, ancien, sortie, gh, tmp }) {
  const v = JSON.parse(fs.readFileSync(path.join(envoi, 'version.json'), 'utf8')); const last = fs.existsSync(ancien) ? JSON.parse(fs.readFileSync(ancien, 'utf8')) : null
  if (!/^\d+\.\d+(\.\d+)*$/.test(v.version)) throw new Error('Numéro de version invalide')
  if (last && !newer(v.version, last.version)) throw new Error(`La version ${v.version} n’est pas plus récente que ${last.version}`)
  if (v.disponible && !(Date.parse(v.disponible) > 0)) throw new Error('Date « disponible » invalide')
  const jeu = JEUX[v.jeu || 'experiment09']; if (!jeu) throw new Error('Jeu inconnu : ' + v.jeu)
  if (!v.fichiers.some(f => jeu.exige.test(f.path))) throw new Error(jeu.manque)
  const have = new Map((last?.files || []).map(f => [f.sha256, { url: f.url, ...(f.offset === undefined ? {} : { offset: f.offset }) }])); const files = []; let rel = null; fs.mkdirSync(tmp, { recursive: true })
  const open = async () => { rel ??= await gh.release((v.essai ? 'essai-' : '') + jeu.prefixe + v.version, jeu.nom + ' ' + v.version); return rel }
  const lot = path.join(tmp, 'lot'); fs.writeFileSync(lot, ''); let end = 0; const packed = []
  for (const { path: p, size, sha256, parts } of v.fichiers) {
    let at = have.get(sha256)
    if (!at) {
      const t = path.join(tmp, 'f'); fs.rmSync(t, { force: true })
      for (let i = 0; i < parts; i++) fs.appendFileSync(t, fs.readFileSync(path.join(envoi, 'parts', `${sha256}.${String(i).padStart(3, '0')}`)))
      if (!parts) fs.writeFileSync(t, '')
      if (fs.statSync(t).size !== size || await hashFile(t) !== sha256) throw new Error('Fichier abîmé pendant le dépôt : ' + p)
      if (jeu.lot && size && size < SMALL) { fs.appendFileSync(lot, fs.readFileSync(t)); at = { url: '', offset: end }; end += size; packed.push(at) } else { at = { url: await gh.upload(await open(), t, assetName(sha256, p)) }; console.log('envoyé', p, size) }
      have.set(sha256, at) // un même contenu présent deux fois n'est envoyé qu'une fois
    } else console.log('inchangé', p)
    files.push({ path: p, size, sha256, at })
  }
  if (end) { const url = await gh.upload(await open(), lot, assetName(await hashFile(lot), 'lot.bin')); for (const a of packed) a.url = url; console.log('envoyé, lot de', packed.length, 'petits fichiers', end) }
  for (const f of files) { Object.assign(f, f.at); delete f.at }
  const row = { version: v.version, exe: v.exe, notes: v.notes || '', files, available_at: v.disponible || new Date().toISOString(), ...(v.page ? { page: v.page } : {}) }
  checkRelease(row); fs.writeFileSync(sortie, JSON.stringify(row, null, 1) + '\n'); console.log('Version', v.version, 'prête, disponible', row.available_at); return row
}
module.exports = { main, newer }
if (require.main === module) main({ envoi: 'envoi', ancien: process.argv[2], sortie: process.argv[3], tmp: path.join(process.env.RUNNER_TEMP, 'jeu'), gh: new GitHub({ repo: process.env.GITHUB_REPOSITORY, token: process.env.GH_TOKEN, fetch }) }).catch(e => { console.error('::error::' + e.message); process.exit(1) })
