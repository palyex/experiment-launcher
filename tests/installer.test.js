const test = require('node:test'); const assert = require('node:assert'); const http = require('node:http')
const fs = require('node:fs'); const os = require('node:os'); const path = require('node:path'); const crypto = require('node:crypto')
const { Installer, Paused, UserError, checkRelease, readState, WORK } = require('../app/src/installer')
const sha = b => crypto.createHash('sha256').update(b).digest('hex')
const tmp = () => fs.mkdtempSync(path.join(os.tmpdir(), 'xl-'))
async function server (t) {
  const files = {}; const log = []; const s = { files, log, cut: 0, slow: 0, corrupt: 0 }
  const srv = http.createServer(async (q, r) => {
    let b = files[q.url]; log.push([q.url, q.headers.range])
    if (!b) { r.writeHead(404); return r.end() }
    if (s.corrupt-- > 0) b = Buffer.alloc(b.length, 1)
    const from = q.headers.range ? +q.headers.range.match(/\d+/)[0] : 0
    r.writeHead(from ? 206 : 200, { 'content-length': b.length - from })
    if (s.cut-- > 0) { r.write(b.subarray(from, from + ((b.length - from) >> 1))); return setTimeout(() => r.destroy(), 50) }
    for (let i = from; i < b.length; i += 65536) { r.write(b.subarray(i, i + 65536)); if (s.slow) await new Promise(x => setTimeout(x, s.slow)) }
    r.end()
  })
  await new Promise(x => srv.listen(0, x)); t.after(() => { srv.closeAllConnections(); srv.close() })
  s.rel = (version, map) => ({ version, exe: 'JEU.exe', files: Object.entries(map).map(([p, b]) => { const u = `/${version}/${p}`; files[u] = b; return { path: p, size: b.length, sha256: sha(b), url: `http://localhost:${srv.address().port}${u}` } }) })
  return s
}
const mk = () => new Installer({ allowHttp: true, retryDelay: 5 })
const R = n => crypto.randomBytes(n)

test('installe puis met à jour : seuls les fichiers changés, le reste intact', async t => {
  const s = await server(t); const d = tmp(); const i = mk(); const pck = R(900000); const exe2 = R(5000)
  await i.install(s.rel('1.0', { 'JEU.exe': R(4000), 'gros.pck': pck, 'vieux.dll': R(10), 'sub/a.txt': R(9) }), d)
  fs.writeFileSync(path.join(d, 'perso.txt'), 'à moi'); s.log.length = 0
  await i.install(s.rel('1.1', { 'JEU.exe': exe2, 'gros.pck': pck, 'sub/a.txt': R(9) }), d)
  assert(!s.log.some(l => l[0].includes('gros')))
  assert.deepEqual(fs.readFileSync(path.join(d, 'JEU.exe')), exe2)
  assert(!fs.existsSync(path.join(d, 'vieux.dll'))); assert(!fs.existsSync(path.join(d, WORK)))
  assert.equal(fs.readFileSync(path.join(d, 'perso.txt'), 'utf8'), 'à moi')
  assert.equal((await readState(d)).version, '1.1')
  await i.uninstall(d); assert.deepEqual(fs.readdirSync(d), ['perso.txt'])
})
test('coupure réseau : reprend où il en était', async t => {
  const s = await server(t); const d = tmp(); const b = R(800000); s.cut = 1
  await mk().install(s.rel('1.0', { 'JEU.exe': b }), d)
  assert(s.log[1][1], 'la 2e demande reprend au milieu'); assert.deepEqual(fs.readFileSync(path.join(d, 'JEU.exe')), b)
})
test('fichier corrompu : rejeté puis retéléchargé ; toujours corrompu : erreur, rien d’installé', async t => {
  const s = await server(t); const d = tmp(); const rel = s.rel('1.0', { 'JEU.exe': R(3000) })
  s.corrupt = 99; await assert.rejects(mk().install(rel, d), UserError); assert(!fs.existsSync(path.join(d, 'JEU.exe')))
  s.corrupt = 1; await mk().install(rel, d); assert.equal((await readState(d)).version, '1.0')
})
test('pause puis reprise', async t => {
  const s = await server(t); const d = tmp(); const b = R(3000000); s.slow = 10; const i = mk(); const rel = s.rel('1.0', { 'JEU.exe': b })
  setTimeout(() => i.pause(), 200); await assert.rejects(i.install(rel, d), Paused); assert(!i.busy)
  s.slow = 0; await i.install(rel, d); assert(s.log.at(-1)[1]); assert.deepEqual(fs.readFileSync(path.join(d, 'JEU.exe')), b)
})
test('échec ou coupure pendant le remplacement : ancienne version remise', async t => {
  const s = await server(t); const d = tmp(); const i = mk(); const a = R(100); const b = R(100); const a2 = R(100)
  await i.install(s.rel('1.0', { 'JEU.exe': a, 'b.pck': b }), d)
  // coupure simulée : JEU.exe déjà remplacé, b.pck déplacé mais pas remplacé
  const w = path.join(d, WORK); fs.mkdirSync(path.join(w, 'old'), { recursive: true }); fs.mkdirSync(path.join(w, 'new'))
  fs.renameSync(path.join(d, 'JEU.exe'), path.join(w, 'old/JEU.exe')); fs.writeFileSync(path.join(d, 'JEU.exe'), a2)
  fs.renameSync(path.join(d, 'b.pck'), path.join(w, 'old/b.pck')); fs.writeFileSync(path.join(w, 'new/b.pck'), R(100))
  fs.writeFileSync(path.join(w, 'journal.json'), JSON.stringify({ ops: [{ path: 'JEU.exe', put: true, had: true }, { path: 'b.pck', put: true, had: true }] }))
  assert(await i.recover(d)); assert.deepEqual(fs.readFileSync(path.join(d, 'JEU.exe')), a); assert.deepEqual(fs.readFileSync(path.join(d, 'b.pck')), b)
})
test('réparer : un fichier abîmé de même taille est détecté', async t => {
  const s = await server(t); const d = tmp(); const i = mk(); const b = R(500); const rel = s.rel('1.0', { 'JEU.exe': b })
  await i.install(rel, d); fs.writeFileSync(path.join(d, 'JEU.exe'), R(500))
  await i.install(rel, d, { verify: true }); assert.deepEqual(fs.readFileSync(path.join(d, 'JEU.exe')), b)
})
test('versions piégées refusées', () => {
  const f = (p, url = 'https://github.com/a') => ({ version: '1', exe: 'JEU.exe', files: [{ path: 'JEU.exe', size: 1, sha256: 'a'.repeat(64), url: 'https://github.com/x' }, { path: p, size: 1, sha256: 'a'.repeat(64), url }] })
  for (const p of ['../x', '/etc/x', 'C:/x', 'a\\..\\x', 'a/../../x', 'NUL.txt', 'jeu.EXE', '', 'x.', WORK + '/x']) assert.throws(() => checkRelease(f(p)), UserError, p)
  assert.throws(() => checkRelease(f('ok', 'http://github.com/a')), UserError); assert.throws(() => checkRelease(f('ok', 'https://evil.example/a')), UserError)
  checkRelease(f('ok/a.dll'))
})
