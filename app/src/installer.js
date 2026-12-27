'use strict'
// Installation, mise à jour, réparation et retrait du jeu.
// Règle : on ne touche qu'aux fichiers listés dans la version. Les sauvegardes
// vivent dans le dossier utilisateur de Windows et ne sont jamais concernées.
const fs = require('node:fs')
const fsp = require('node:fs/promises')
const path = require('node:path')
const crypto = require('node:crypto')
const { EventEmitter } = require('node:events')

const STATE = 'experiment-launcher.json'
const WORK = '.experiment-maj'
const SMALL = 4e6
const exists = p => fsp.access(p).then(() => true, () => false)

class UserError extends Error {}
class Paused extends Error {}

function safeJoin (dir, rel) {
  if (typeof rel !== 'string' || !rel || rel.length > 200 || /[<>:"|?*\\\0-\x1f]/.test(rel)) throw new UserError('La version publiée contient un nom de fichier interdit.')
  const parts = rel.split('/')
  if (parts.some(p => !p || p === '.' || p === '..' || /[. ]$/.test(p) || /^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i.test(p))) throw new UserError('La version publiée contient un nom de fichier interdit.')
  if (parts[0].toLowerCase() === WORK || rel.toLowerCase() === STATE) throw new UserError('La version publiée contient un nom de fichier réservé.')
  return path.join(dir, ...parts)
}

function checkRelease (rel, { hosts = ['github.com'], allowHttp = false } = {}) {
  if (!rel || typeof rel.version !== 'string' || !/^[\w.\-]{1,40}$/.test(rel.version) || !Array.isArray(rel.files) || !rel.files.length) throw new UserError('La version publiée est incomplète.')
  const seen = new Set()
  for (const f of rel.files) {
    safeJoin('/x', f.path)
    const k = f.path.toLowerCase()
    if (seen.has(k)) throw new UserError('La version publiée contient deux fois le même fichier.')
    seen.add(k)
    if (!Number.isSafeInteger(f.size) || f.size < 0 || !/^[a-f0-9]{64}$/.test(f.sha256 || '')) throw new UserError('La version publiée est incomplète.')
    if (f.offset !== undefined && (!Number.isSafeInteger(f.offset) || f.offset < 0 || !f.size)) throw new UserError('La version publiée est incomplète.')
    let u; try { u = new URL(f.url) } catch { throw new UserError('La version publiée contient un lien invalide.') }
    if (!allowHttp && (u.protocol !== 'https:' || !hosts.includes(u.hostname))) throw new UserError('La version publiée renvoie vers un site non autorisé.')
  }
  if (!rel.files.some(f => f.path === rel.exe) || !/\.exe$/i.test(rel.exe)) throw new UserError('La version publiée ne précise pas quel fichier lancer.')
  return rel
}

function hashFile (file, onBytes, signal) {
  return new Promise((resolve, reject) => {
    const h = crypto.createHash('sha256')
    const s = fs.createReadStream(file, { highWaterMark: 1 << 20 })
    s.on('data', d => { if (signal?.aborted) return s.destroy(new Paused()); h.update(d); onBytes?.(d.length) })
    s.on('error', reject)
    s.on('end', () => resolve(h.digest('hex')))
  })
}

async function readState (dir) {
  try { return JSON.parse(await fsp.readFile(path.join(dir, STATE), 'utf8')) } catch { return null }
}
async function writeState (dir, st) {
  const tmp = path.join(dir, STATE + '.tmp')
  await fsp.writeFile(tmp, JSON.stringify(st, null, 1))
  await fsp.rename(tmp, path.join(dir, STATE))
}

class Installer extends EventEmitter {
  constructor ({ fetch, hosts, allowHttp, retryDelay = 1500 } = {}) {
    super()
    Object.assign(this, { fetch: fetch || globalThis.fetch, hosts, allowHttp, retryDelay })
    this.ctrl = null
  }

  get busy () { return !!this.ctrl }
  pause () { this.ctrl?.abort() }

  // Une coupure pendant le remplacement des fichiers : on remet l'ancienne version.
  async recover (dir) {
    const jf = path.join(dir, WORK, 'journal.json')
    let j
    try { j = JSON.parse(await fsp.readFile(jf, 'utf8')) } catch { return false }
    await this._rollback(dir, j)
    return true
  }

  async _rollback (dir, j) {
    for (const op of [...j.ops].reverse()) {
      const dst = safeJoin(dir, op.path); const old = path.join(dir, WORK, 'old', ...op.path.split('/')); const neu = path.join(dir, WORK, 'new', ...op.path.split('/'))
      // Le nouveau fichier déjà en place retourne dans la zone d'attente.
      if (op.put && !(await exists(neu)) && await exists(dst) && (!op.had || await exists(old))) await fsp.rename(dst, neu)
      if (await exists(old)) { await fsp.mkdir(path.dirname(dst), { recursive: true }); await fsp.rename(old, dst) }
    }
    await fsp.rm(path.join(dir, WORK, 'journal.json'), { force: true })
  }

  // Fichiers à télécharger. Sans `verify`, on se fie à la taille et à l'empreinte enregistrée.
  async plan (rel, dir, { verify = false, signal } = {}) {
    checkRelease(rel, this)
    const st = await readState(dir)
    const known = new Map((st?.files || []).map(f => [f.path, f.sha256]))
    const need = []
    const total = rel.files.reduce((a, f) => a + f.size, 0); let done = 0
    for (const f of rel.files) {
      const p = safeJoin(dir, f.path)
      const s = await fsp.stat(p).catch(() => null)
      let ok = !!s && s.isFile() && s.size === f.size
      if (ok) {
        if (verify || !known.has(f.path)) ok = (await hashFile(p, n => { done += n; this.emit('progress', { phase: 'verify', done, total }) }, signal)) === f.sha256
        else ok = known.get(f.path) === f.sha256
      }
      if (!ok) need.push(f)
    }
    return { need, bytes: need.reduce((a, f) => a + f.size, 0), total, state: st }
  }

  async install (rel, dir, { verify = false } = {}) {
    if (this.busy) throw new UserError('Une installation est déjà en cours.')
    const ctrl = this.ctrl = new AbortController(); const signal = ctrl.signal
    try {
      checkRelease(rel, this)
      await fsp.mkdir(dir, { recursive: true }).catch(() => { throw new UserError('Impossible d’écrire dans ce dossier. Choisis-en un autre, par exemple dans ton dossier utilisateur.') })
      await this.recover(dir)
      const { need, state } = await this.plan(rel, dir, { verify, signal })
      const newDir = path.join(dir, WORK, 'new')
      await fsp.mkdir(newDir, { recursive: true }).catch(() => { throw new UserError('Impossible d’écrire dans ce dossier. Choisis-en un autre, par exemple dans ton dossier utilisateur.') })
      const total = need.reduce((a, f) => a + f.size, 0)
      let have = 0
      for (const f of need) have += Math.min(f.size, (await fsp.stat(path.join(newDir, ...f.path.split('/'))).catch(() => ({ size: 0 }))).size)
      const disk = await fsp.statfs(dir).catch(() => null)
      const missing = disk ? total - have + 50e6 - disk.bavail * disk.bsize : 0
      if (missing > 0) throw new UserError(`Il manque ${Math.ceil(missing / 1e6)} Mo sur ce disque. Libère de la place ou choisis un autre dossier.`)

      const meter = { done: 0, total, t0: Date.now(), win: [] }
      await this._getAll(need, newDir, meter, signal)

      this.emit('progress', { phase: 'apply', done: total, total })
      const gone = (state?.files || []).map(f => f.path).filter(p => !rel.files.some(f => f.path === p))
      await this._apply(dir, need.map(f => f.path), gone)
      await writeState(dir, { version: rel.version, exe: rel.exe, files: rel.files.map(({ path, size, sha256 }) => ({ path, size, sha256 })), installedAt: new Date().toISOString() })
      await fsp.rm(path.join(dir, WORK), { recursive: true, force: true }).catch(() => {})
      return { version: rel.version, downloaded: total }
    } catch (e) {
      if (signal.aborted) throw new Paused()
      if (e.code === 'ENOSPC') throw new UserError('Le disque est plein. Libère de la place puis reprends.')
      if (e.code === 'EBUSY' || e.code === 'EPERM' || e.code === 'EACCES') throw new UserError('Windows bloque un fichier du jeu. Ferme le jeu, puis réessaie.')
      throw e
    } finally { this.ctrl = null }
  }

  // Les gros fichiers un par un, les petits à plusieurs en même temps : un jeu peut en contenir des centaines.
  async _getAll (need, newDir, meter, signal) {
    const big = need.filter(f => f.size >= SMALL); const small = need.filter(f => f.size < SMALL)
    const stop = new AbortController(); const relay = () => stop.abort(); let failed = null
    if (signal.aborted) throw new Paused()
    signal.addEventListener('abort', relay, { once: true })
    const lane = async list => {
      try { while (list.length && !stop.signal.aborted) { const f = list.shift(); await this._get(f, path.join(newDir, ...f.path.split('/')), meter, stop.signal) } } catch (e) { if (!stop.signal.aborted) failed = e; stop.abort() }
    }
    await Promise.all([lane(big), ...Array.from({ length: 6 }, () => lane(small))])
    signal.removeEventListener('abort', relay)
    if (signal.aborted) throw new Paused()
    if (failed) throw failed
  }

  async _get (f, dest, meter, signal) {
    await fsp.mkdir(path.dirname(dest), { recursive: true })
    let counted = 0; const count = n => { meter.done += n - counted; counted = n }
    // `offset` : le fichier est rangé dans un lot, on ne demande que son morceau.
    const packed = f.offset !== undefined
    for (let attempt = 0; ; attempt++) {
      try {
        let have = (await fsp.stat(dest).catch(() => null))?.size || 0
        if (have > f.size) { await fsp.rm(dest); have = 0 }
        const h = crypto.createHash('sha256')
        if (have) for await (const c of fs.createReadStream(dest, { highWaterMark: 1 << 20 })) { if (signal.aborted) throw new Paused(); h.update(c) }
        count(have)
        if (have < f.size) {
          const r = await this.fetch(f.url, { headers: packed ? { Range: `bytes=${f.offset + have}-${f.offset + f.size - 1}` } : have ? { Range: `bytes=${have}-` } : {}, signal, redirect: 'follow' })
          if (packed && r.status === 200) { await r.body?.cancel(); throw new Error('lot non découpé') }
          if (have && r.status === 200) { await fsp.rm(dest); await r.body?.cancel(); throw new Error('reprise impossible') }
          if (!r.ok) throw Object.assign(new Error('HTTP ' + r.status), { status: r.status })
          const out = await fsp.open(dest, 'a')
          try {
            let idle; const stalled = new Promise((_resolve, reject) => { idle = { reject, t: null } }); stalled.catch(() => {})
            const reader = r.body.getReader()
            const arm = () => { clearTimeout(idle.t); idle.t = setTimeout(() => idle.reject(new Error('connexion bloquée')), 30000) }
            try {
              for (;;) {
                arm()
                const { value, done } = await Promise.race([reader.read(), stalled])
                if (done) break
                if (signal.aborted) throw new Paused()
                have += value.length
                if (have > f.size) throw new Error('fichier trop grand')
                h.update(value); await out.write(value)
                count(have); this._tick(meter)
              }
            } finally { clearTimeout(idle.t); reader.cancel().catch(() => {}) }
          } finally { await out.close() }
        }
        if (have !== f.size) throw new Error('fichier incomplet')
        if (h.digest('hex') !== f.sha256) { await fsp.rm(dest, { force: true }); throw new Error('empreinte différente') }
        count(f.size)
        return
      } catch (e) {
        if (signal.aborted || e instanceof Paused) throw new Paused()
        if (e.code === 'ENOSPC') throw e
        if (attempt >= 4) throw new UserError('Le téléchargement a échoué plusieurs fois. Vérifie ta connexion, puis reprends : ce qui est déjà reçu est gardé.')
        this.emit('progress', { phase: 'retry', done: meter.done, total: meter.total })
        await new Promise(resolve => setTimeout(resolve, this.retryDelay * (attempt + 1)))
      }
    }
  }

  _tick (m) {
    const now = Date.now(); const last = m.win[m.win.length - 1]
    if (last && now - last[0] < 250 && m.done < m.total) return
    m.win.push([now, m.done]); while (m.win.length > 40) m.win.shift()
    const [t, d] = m.win[0]; const speed = now > t ? Math.max(0, (m.done - d) / ((now - t) / 1000)) : 0
    this.emit('progress', { phase: 'download', done: m.done, total: m.total, speed, eta: speed ? (m.total - m.done) / speed : null })
  }

  async _apply (dir, put, gone) {
    const ops = []
    for (const p of put) ops.push({ path: p, put: true, had: await exists(safeJoin(dir, p)) })
    for (const p of gone) if (await exists(safeJoin(dir, p))) ops.push({ path: p, put: false, had: true })
    if (!ops.length) return
    const w = path.join(dir, WORK); const j = { ops }
    await fsp.rm(path.join(w, 'old'), { recursive: true, force: true })
    await fsp.writeFile(path.join(w, 'journal.json'), JSON.stringify(j))
    try {
      for (const op of ops) {
        const dst = safeJoin(dir, op.path); const old = path.join(w, 'old', ...op.path.split('/'))
        if (op.had) { await fsp.mkdir(path.dirname(old), { recursive: true }); await fsp.rename(dst, old) }
        if (op.put) { await fsp.mkdir(path.dirname(dst), { recursive: true }); await fsp.rename(path.join(w, 'new', ...op.path.split('/')), dst) }
      }
      await fsp.rm(path.join(w, 'journal.json'), { force: true })
    } catch (e) { await this._rollback(dir, j); throw e }
  }

  async uninstall (dir) {
    const st = await readState(dir)
    if (!st) throw new UserError('Le jeu n’est pas installé dans ce dossier.')
    for (const f of st.files) await fsp.rm(safeJoin(dir, f.path), { force: true })
    const dirs = new Set(); for (const f of st.files) for (let d = path.posix.dirname(f.path); d !== '.'; d = path.posix.dirname(d)) dirs.add(d)
    for (const d of [...dirs].sort((a, b) => b.length - a.length)) await fsp.rmdir(path.join(dir, d)).catch(() => {})
    await fsp.rm(path.join(dir, WORK), { recursive: true, force: true })
    await fsp.rm(path.join(dir, STATE), { force: true })
    await fsp.rmdir(dir).catch(() => {}) // reste en place s'il contient autre chose
  }
}
module.exports = { Installer, UserError, Paused, readState, checkRelease, hashFile, safeJoin, STATE, WORK, SMALL }
