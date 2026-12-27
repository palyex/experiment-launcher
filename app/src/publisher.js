'use strict'
// Espace admin : envoi des fichiers vers GitHub Releases (hébergement gratuit).
const fs = require('node:fs'); const fsp = require('node:fs/promises'); const path = require('node:path'); const https = require('node:https'); const http = require('node:http')
const { hashFile, UserError, checkRelease } = require('./installer')

async function listFiles (dir) {
  const out = []
  const walk = async rel => {
    for (const e of await fsp.readdir(path.join(dir, rel), { withFileTypes: true })) {
      const r = rel ? rel + '/' + e.name : e.name
      if (e.name.startsWith('.') || /\.(zip|rar|7z|pdb|log|tmp|part)$/i.test(e.name) || e.name === 'experiment-launcher.json') continue
      if (e.isDirectory() && /_(DoNotShip|ButDontShipItWithYourGame)$/.test(e.name)) continue // aide au débogage d'Unity
      if (e.isDirectory()) await walk(r); else if (e.isFile()) out.push({ path: r, size: (await fsp.stat(path.join(dir, r))).size })
    }
  }
  await walk(''); return out.sort((a, b) => a.path.localeCompare(b.path))
}
class GitHub {
  constructor ({ repo, token, fetch, api = 'https://api.github.com', uploads = 'https://uploads.github.com' }) { Object.assign(this, { repo, token, fetch, base: api, uploads }) }
  async api (p, o = {}) {
    const r = await this.fetch(`${this.base}/repos/${this.repo}${p}`, { ...o, headers: { Authorization: 'Bearer ' + this.token, Accept: 'application/vnd.github+json', 'User-Agent': 'experiment-launcher', ...(o.body ? { 'Content-Type': 'application/json' } : {}) } })
    if (r.status === 404 && o.maybe) return null
    if (r.status === 401 || r.status === 403) throw new UserError('GitHub refuse la clé d’envoi. Vérifie qu’elle est valide et qu’elle autorise « Contents : Read and write ».')
    if (!r.ok) throw new UserError(`GitHub a refusé l’envoi (code ${r.status}).`)
    return r.status === 204 ? null : r.json()
  }

  // Vrai essai d'écriture : un petit objet Git isolé, relié à aucune branche ni fichier du dépôt.
  async checkWrite () {
    const r = await this.fetch(`${this.base}/repos/${this.repo}/git/blobs`, { method: 'POST', body: JSON.stringify({ content: 'essai de la clé', encoding: 'utf-8' }), headers: { Authorization: 'Bearer ' + this.token, Accept: 'application/vnd.github+json', 'User-Agent': 'experiment-launcher', 'Content-Type': 'application/json' } })
    if (r.status === 201) return
    if (r.status === 401) throw new UserError('GitHub ne reconnaît pas cette clé. Copie-la en entier, ou crées-en une nouvelle.')
    if (r.status === 403 || r.status === 404) throw new UserError('Cette clé n’a pas le droit d’envoyer. Sur GitHub, mets « Contents » sur « Read and write » et choisis le dépôt experiment-launcher.')
    throw new UserError(`GitHub ne répond pas correctement (code ${r.status}). Réessaie dans un instant.`)
  }

  async release (tag, name) { return await this.api('/releases/tags/' + encodeURIComponent(tag), { maybe: true }) || this.api('/releases', { method: 'POST', body: JSON.stringify({ tag_name: tag, name, prerelease: true }) }) }
  async upload (rel, file, name, onBytes) {
    const size = (await fsp.stat(file)).size
    if (size >= 2 ** 31) throw new UserError('Un fichier dépasse 2 Go, la limite de l’hébergement.')
    const assets = await this.api(`/releases/${rel.id}/assets?per_page=100`)
    const old = assets.find(a => a.name === name)
    if (old?.state === 'uploaded' && old.size === size) { onBytes?.(size); return old.browser_download_url }
    if (old) await this.api('/releases/assets/' + old.id, { method: 'DELETE' })
    return new Promise((resolve, reject) => {
      const q = (this.uploads.startsWith('https:') ? https : http).request(`${this.uploads}/repos/${this.repo}/releases/${rel.id}/assets?name=${encodeURIComponent(name)}`, { method: 'POST', headers: { Authorization: 'Bearer ' + this.token, 'User-Agent': 'experiment-launcher', 'Content-Type': 'application/octet-stream', 'Content-Length': size } }, r => {
        let b = ''; r.on('data', d => { b += d }); r.on('end', () => r.statusCode === 201 ? resolve(JSON.parse(b).browser_download_url) : reject(new UserError(`GitHub a refusé un fichier (code ${r.statusCode}).`)))
      })
      const fail = () => reject(new UserError('L’envoi a été coupé. Relance-le : les fichiers déjà envoyés sont gardés.'))
      q.setTimeout(120000, () => q.destroy(new Error('timeout'))); q.on('error', fail)
      const s = fs.createReadStream(file, { highWaterMark: 1 << 18 }); s.on('error', e => q.destroy(e)); s.on('data', d => onBytes?.(d.length)); s.pipe(q)
    })
  }
}
const assetName = (sha, p) => sha.slice(0, 16) + '-' + path.posix.basename(p).normalize('NFD').replace(/[^\w.\-]/g, '_')

async function publish ({ gh, backend, dir, version, notes, availableAt, exe, onProgress }) {
  if (!/^\d+\.\d+(\.\d+)*$/.test(version || '')) throw new UserError('Écris un numéro de version comme 1.1.0.')
  const files = await listFiles(dir)
  exe = exe || files.find(f => /^experiment.*\.exe$/i.test(f.path))?.path
  if (!exe) throw new UserError('Ce dossier ne contient pas EXPERIMENT09.exe. Choisis le dossier qui contient les fichiers du jeu, déjà décompressés.')
  if (!files.some(f => /\.pck$/i.test(f.path))) throw new UserError('Il manque les fichiers .pck du jeu dans ce dossier.')
  const last = await backend.lastRelease()
  if (last?.version === version) throw new UserError(`La version ${version} est déjà en ligne. Choisis un numéro plus grand.`)
  const total = files.reduce((a, f) => a + f.size, 0); let done = 0
  for (const f of files) f.sha256 = await hashFile(path.join(dir, f.path), n => { done += n; onProgress({ phase: 'verify', done, total }) })
  const have = new Map((last?.files || []).map(f => [f.sha256, f.url]))
  const send = files.filter(f => !have.has(f.sha256)); const bytes = send.reduce((a, f) => a + f.size, 0); let up = 0
  for (const f of files) f.url = have.get(f.sha256)
  if (send.length) {
    const rel = await gh.release('jeu-' + version, 'EXPERIMENT 09 ' + version)
    for (const f of send) f.url = await gh.upload(rel, path.join(dir, f.path), assetName(f.sha256, f.path), n => { up += n; onProgress({ phase: 'upload', done: up, total: bytes }) })
  }
  const row = { version, exe, notes: notes || '', files, available_at: availableAt || new Date().toISOString(), published: true }
  checkRelease(row); await backend.addRelease(row)
  return { sent: send.length, bytes, total }
}
module.exports = { GitHub, publish, listFiles, assetName }
