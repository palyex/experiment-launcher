const test = require('node:test'); const assert = require('node:assert'); const http = require('node:http'); const fs = require('node:fs'); const os = require('node:os'); const path = require('node:path')
const { GitHub, publish } = require('../app/src/publisher'); const { UserError } = require('../app/src/installer')
test('publier : envoie tout la première fois, puis seulement ce qui change', async t => {
  const rels = {}; const assets = []; let id = 0; const posts = []; let refuse = false
  const srv = http.createServer(async (q, r) => {
    const cs = []; for await (const c of q) cs.push(c); const b = Buffer.concat(cs); const j = (v, s = 200) => { r.writeHead(s, { 'content-type': 'application/json' }); r.end(JSON.stringify(v)) }; const u = new URL(q.url, 'http://x')
    if (refuse || q.headers.authorization !== 'Bearer cle') return j({}, 401)
    let m
    if ((m = u.pathname.match(/releases\/tags\/(.+)$/))) return rels[m[1]] ? j(rels[m[1]]) : j({}, 404)
    if (q.method === 'POST' && u.pathname.endsWith('/releases')) { const d = JSON.parse(b); assert(d.prerelease, 'ne doit jamais remplacer la dernière version du launcher'); return j(rels[d.tag_name] = { id: ++id }, 201) }
    if ((m = u.pathname.match(/releases\/(\d+)\/assets$/))) {
      if (q.method === 'GET') return j(assets.filter(a => a.rel === m[1]))
      const name = u.searchParams.get('name'); posts.push(name); assert.equal(+q.headers['content-length'], b.length); const a = { rel: m[1], name, size: b.length, state: 'uploaded', browser_download_url: `https://github.com/a/b/releases/download/x/${name}` }; assets.push(a); return j(a, 201)
    }
    j({}, 500)
  }); await new Promise(x => srv.listen(0, x)); t.after(() => { srv.closeAllConnections(); srv.close() }); const base = 'http://localhost:' + srv.address().port
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'xp-')); const w = (n, c) => { fs.mkdirSync(path.dirname(path.join(d, n)), { recursive: true }); fs.writeFileSync(path.join(d, n), c) }
  w('EXPERIMENT09.exe', 'exe1'); w('EXPERIMENT09.pck', 'pck1'); w('EXPERIMENT09_contenu.pck', 'gros'); w('sub/été.dll', 'dll'); w('EXPERIMENT09_v1.zip', 'non')
  const rows = []; const backend = { lastRelease: async () => rows.at(-1) || null, addRelease: async r => rows.push(r) }
  const go = (version, o = {}) => publish({ gh: new GitHub({ repo: 'a/b', token: 'cle', fetch, api: base, uploads: base }), backend, dir: d, version, onProgress () {}, ...o })
  await go('1.0.9'); assert.equal(posts.length, 4); assert.equal(rows[0].exe, 'EXPERIMENT09.exe'); assert(!rows[0].files.some(f => /zip/.test(f.path))); assert(rows[0].published)
  w('EXPERIMENT09.pck', 'pck2'); await go('1.1.0', { availableAt: '2026-12-24T13:30:00.000Z' }); assert.equal(posts.length, 5); assert.equal(rows[1].available_at, '2026-12-24T13:30:00.000Z')
  assert.equal(rows[1].files.find(f => /contenu/.test(f.path)).url, rows[0].files.find(f => /contenu/.test(f.path)).url)
  await assert.rejects(go('1.1.0'), UserError); refuse = true; w('EXPERIMENT09.pck', 'pck3'); await assert.rejects(go('1.2.0'), /clé/); assert.equal(rows.length, 2)
  fs.rmSync(path.join(d, 'EXPERIMENT09.exe')); await assert.rejects(go('1.3.0'), UserError)
})
test('clé : le droit d’envoyer est vraiment vérifié', async () => {
  const { GitHub } = require('../app/src/publisher'); const avec = s => new GitHub({ repo: 'a/b', token: 't', fetch: async () => ({ status: s }) }).checkWrite()
  await avec(201); await require('node:assert').rejects(avec(403), /n’a pas le droit/); await require('node:assert').rejects(avec(401), /ne reconnaît pas/)
})
