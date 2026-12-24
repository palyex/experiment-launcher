const test = require('node:test'); const assert = require('node:assert'); const fs = require('node:fs'); const os = require('node:os'); const path = require('node:path'); const crypto = require('node:crypto')
const { main, newer } = require('../outils/publier-jeu'); const { Backend } = require('../app/src/backend'); const sha = b => crypto.createHash('sha256').update(b).digest('hex')
test('robot : assemble, réutilise l’inchangé, refuse l’abîmé et le plus ancien', async () => {
  const T = fs.mkdtempSync(path.join(os.tmpdir(), 'pj-')); const envoi = T + '/envoi'; fs.mkdirSync(envoi + '/parts', { recursive: true }); const sent = []
  const gh = { release: async t => ({ id: 1, t }), upload: async (_r, f, n) => { sent.push(n); return 'https://github.com/a/b/releases/download/x/' + n } }
  const exe = Buffer.from('MZ'); const pck = crypto.randomBytes(1000)
  const put = (b, cut) => { fs.writeFileSync(`${envoi}/parts/${sha(b)}.000`, b.subarray(0, cut)); if (cut < b.length) fs.writeFileSync(`${envoi}/parts/${sha(b)}.001`, b.subarray(cut)) }
  const v = (version, p) => fs.writeFileSync(envoi + '/version.json', JSON.stringify({ version, exe: 'EXPERIMENT09.exe', fichiers: [{ path: 'EXPERIMENT09.exe', size: 2, sha256: sha(exe), parts: 1 }, { path: 'EXPERIMENT09.pck', size: p.length, sha256: sha(p), parts: 2 }] }))
  const go = () => main({ envoi, ancien: T + '/jeu.json', sortie: T + '/jeu.json', gh, tmp: T + '/t' })
  put(exe, 2); put(pck, 600); v('1.1.0', pck); await go(); assert.equal(sent.length, 2)
  const p2 = crypto.randomBytes(900); put(p2, 500); v('1.1.1', p2); await go(); assert.equal(sent.length, 3)
  await assert.rejects(go(), /pas plus récente/); v('1.2.0', crypto.randomBytes(5)); await assert.rejects(go())
  const p3 = crypto.randomBytes(700); put(p3, 300); fs.appendFileSync(`${envoi}/parts/${sha(p3)}.001`, 'x'); v('1.2.0', p3); await assert.rejects(go(), /abîmé/)
  assert.ok(newer('1.10.0', '1.9.9') && !newer('1.1.0', '1.1'))
})
test('catalogue : version déposée, attente de l’heure de sortie, panne', async () => {
  const row = at => ({ version: '1.1.1', exe: 'E.exe', files: [{ path: 'E.exe', size: 1, sha256: 'a'.repeat(64), url: 'https://github.com/x' }], available_at: at }); let rep
  const b = new Backend({ cfg: { supabaseUrl: 'http://s', supabaseKey: 'k', gameUrl: 'http://g' }, store: { load: () => null }, fetch: async u => String(u).startsWith('http://g') ? rep() : new Response('[]', { headers: { 'content-type': 'application/json' } }) })
  const j = o => () => new Response(JSON.stringify(o)); rep = j(row('2020-01-01T00:00:00Z')); assert.equal((await b.catalog()).release.version, '1.1.1')
  rep = j(row('2999-01-01T00:00:00Z')); let c = await b.catalog(); assert.equal(c.release, null); assert.equal(c.soon, '2999-01-01T00:00:00Z')
  rep = () => new Response('', { status: 404 }); c = await b.catalog(); assert.ok(!c.partial && !c.release); rep = () => { throw new Error('coupé') }; assert.equal((await b.catalog()).partial, true)
})
