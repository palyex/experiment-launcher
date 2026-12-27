'use strict'
// Comptes, contenu et versions (Supabase, API REST). La session est chiffrée par Windows.
const crypto = require('node:crypto')
const http = require('node:http')
const { UserError } = require('./installer')

const MSG = [
  [/invalid login/i, 'Adresse ou mot de passe incorrect.'],
  [/already registered|already exists/i, 'Un compte existe déjà avec cette adresse. Connecte-toi.'],
  [/not confirmed/i, 'Confirme ton adresse avec le lien reçu par e-mail, puis connecte-toi.'],
  [/password/i, 'Choisis un mot de passe plus solide, d’au moins 8 caractères.'],
  [/rate limit|too many/i, 'Trop d’essais. Attends quelques minutes, puis recommence.'],
  [/valid.*email|email.*invalid/i, 'Cette adresse e-mail n’est pas valide.'],
  [/pseudo|duplicate|database error saving/i, 'Ce pseudo est déjà pris ou n’est pas autorisé.']
]
const { checkRelease } = require('./installer')
class Backend {
  constructor ({ cfg, fetch, store }) { Object.assign(this, { cfg, fetch, store, session: null, profile: null, refreshing: null }) }
  get online () { return !!(this.cfg.supabaseUrl && this.cfg.supabaseKey) }

  async _req (p, { method = 'GET', body, auth = false, headers = {} } = {}) {
    if (!this.online) throw new UserError('Les comptes ne sont pas encore ouverts.')
    if (auth && this.session && this.session.expires_at * 1000 < Date.now() + 60000) await this.refresh()
    let r
    try {
      r = await this.fetch(this.cfg.supabaseUrl + p, {
        method, signal: AbortSignal.timeout(15000),
        headers: { apikey: this.cfg.supabaseKey, ...(auth && this.session ? { Authorization: 'Bearer ' + this.session.access_token } : {}), ...(body ? { 'Content-Type': 'application/json' } : {}), ...headers },
        body: body ? JSON.stringify(body) : undefined
      })
    } catch { throw Object.assign(new UserError('Connexion impossible. Vérifie Internet, puis réessaie.'), { offline: true }) }
    const t = await r.text(); let j = null; try { j = t ? JSON.parse(t) : null } catch {}
    if (!r.ok) {
      const raw = String(j?.msg || j?.error_description || j?.message || j?.error || '')
      throw Object.assign(new UserError(MSG.find(m => m[0].test(raw))?.[1] || `Le service a refusé la demande (code ${r.status}).`), { status: r.status })
    }
    return j
  }

  async _accept (s) {
    if (!s?.access_token) return null
    this.session = { access_token: s.access_token, refresh_token: s.refresh_token, expires_at: s.expires_at || Math.floor(Date.now() / 1000) + s.expires_in, user_id: s.user?.id || this.session?.user_id }
    await this.loadProfile()
    this.store.save({ refresh_token: this.session.refresh_token, profile: this.profile })
    return this.profile
  }

  async loadProfile () {
    const id = encodeURIComponent(this.session.user_id)
    const [p] = await this._req(`/rest/v1/profiles?id=eq.${id}&select=id,pseudo`, { auth: true })
    const admin = await this._req('/rest/v1/rpc/is_admin', { method: 'POST', body: {}, auth: true })
    this.profile = { id: this.session.user_id, pseudo: p?.pseudo || 'Joueur', admin: admin === true }
  }

  // Au démarrage : session gardée ; sans réseau, le profil enregistré suffit pour jouer hors connexion.
  async restore () {
    const s = this.store.load(); if (!s) return null
    this.profile = s.profile; this.session = { refresh_token: s.refresh_token, expires_at: 0, user_id: s.profile?.id }
    try { await this.refresh(); return { ...this.profile, offline: false } } catch (e) {
      if (e.offline || e.status >= 500) return { ...this.profile, admin: false, offline: true }
      this.clear(); return null
    }
  }

  refresh () {
    this.refreshing ??= this._req('/auth/v1/token?grant_type=refresh_token', { method: 'POST', body: { refresh_token: this.session.refresh_token } })
      .then(s => this._accept(s)).finally(() => { this.refreshing = null })
    return this.refreshing
  }

  async signUp ({ email, password, pseudo }) {
    if (!/^[\p{L}\p{N}_\-]{3,20}$/u.test(pseudo || '')) throw new UserError('Le pseudo doit faire 3 à 20 caractères : lettres, chiffres, - ou _.')
    if ((password || '').length < 8) throw new UserError('Choisis un mot de passe d’au moins 8 caractères.')
    const s = await this._req('/auth/v1/signup', { method: 'POST', body: { email, password, data: { pseudo } } })
    return s.access_token ? this._accept(s) : { confirm: true }
  }

  async signIn ({ email, password }) { return this._accept(await this._req('/auth/v1/token?grant_type=password', { method: 'POST', body: { email, password } })) }

  // Google : on ouvre le vrai navigateur, qui revient vers le launcher en local (PKCE).
  async signInGoogle (open) {
    if (!this.online) throw new UserError('Les comptes ne sont pas encore ouverts.')
    this.cancelGoogle?.()
    const verifier = crypto.randomBytes(48).toString('base64url')
    const challenge = crypto.createHash('sha256').update(verifier).digest('base64url')
    const nonce = crypto.randomBytes(16).toString('hex')
    const code = await new Promise((resolve, reject) => {
      const srv = http.createServer((q, r) => {
        const u = new URL(q.url, 'http://127.0.0.1')
        if (u.pathname !== '/retour/' + nonce) { r.writeHead(404); return r.end() }
        const c = u.searchParams.get('code')
        r.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', Connection: 'close' })
        r.end(`<!doctype html><meta charset=utf-8><title>Experiment Launcher</title><body style="font:20px sans-serif;background:#050102;color:#edf5fa;display:grid;place-items:center;height:90vh"><p>${c ? 'Connexion réussie. Tu peux fermer cette page et revenir au launcher.' : 'La connexion a été annulée. Reviens au launcher pour réessayer.'}</p>`)
        end(c ? null : new UserError('La connexion Google a été annulée.'), c)
      })
      const timer = setTimeout(() => end(new UserError('La connexion Google a expiré. Réessaie.')), 300000)
      const end = (e, c) => { clearTimeout(timer); srv.close(); this.cancelGoogle = null; e ? reject(e) : resolve(c) }
      this.cancelGoogle = () => end(new UserError('Nouvelle tentative de connexion.'))
      srv.on('error', () => end(new UserError('La connexion Google n’a pas pu démarrer.')))
      srv.listen(this.cfg.googlePort || 47809, '127.0.0.1', () => {
        const back = `http://127.0.0.1:${srv.address().port}/retour/${nonce}`
        open(`${this.cfg.supabaseUrl}/auth/v1/authorize?provider=google&redirect_to=${encodeURIComponent(back)}&code_challenge=${challenge}&code_challenge_method=s256`)
      })
    })
    return this._accept(await this._req('/auth/v1/token?grant_type=pkce', { method: 'POST', body: { auth_code: code, code_verifier: verifier } }))
  }

  async rename (pseudo) {
    if (!/^[\p{L}\p{N}_\-]{3,20}$/u.test(pseudo || '')) throw new UserError('Le pseudo doit faire 3 à 20 caractères : lettres, chiffres, - ou _.')
    await this._req(`/rest/v1/profiles?id=eq.${encodeURIComponent(this.session.user_id)}`, { method: 'PATCH', body: { pseudo }, auth: true })
    await this.loadProfile(); this.store.save({ refresh_token: this.session.refresh_token, profile: this.profile }); return this.profile
  }

  async signOut () { try { await this._req('/auth/v1/logout?scope=local', { method: 'POST', auth: true }) } catch {} this.clear() }
  clear () { this.session = this.profile = null; this.store.clear() }

  async catalog () {
    if (!this.online) {
      if (!this.cfg.catalogUrl) return null
      const r = await this.fetch(this.cfg.catalogUrl, { signal: AbortSignal.timeout(15000), cache: 'no-store' }); if (!r.ok) throw new Error('catalogue')
      return r.json()
    }
    const [c] = await this._req('/rest/v1/content?id=eq.1&select=data', { auth: !!this.session })
    const [release] = await this._req('/rest/v1/releases?published=is.true&select=version,exe,notes,files,available_at&order=available_at.desc,id.desc&limit=1&available_at=lte.' + encodeURIComponent(new Date().toISOString()), { auth: !!this.session })
    const g = await this.game(); const ok = g.row && !(Date.parse(g.row.available_at) > Date.now()) ? g.row : null
    const best = !release || (ok && Date.parse(ok.available_at) > Date.parse(release.available_at)) ? ok : release
    return { content: c?.data || {}, release: best || null, partial: g.failed, soon: g.row && !ok ? g.row.available_at : null }
  }

  // Version déposée automatiquement par la session du jeu (docs/jeu.json).
  async game (url = this.cfg.gameUrl) {
    if (!url) return { row: null, failed: false }
    try { const r = await this.fetch(url, { signal: AbortSignal.timeout(15000), cache: 'no-store' }); if (r.status === 404) return { row: null, failed: false }; if (!r.ok) throw new Error(); return { row: checkRelease(await r.json(), this.cfg.releaseRules), failed: false } } catch { return { row: null, failed: true } }
  }

  // Jeu publié uniquement par son fichier (docs/ai-industry.json) : version et textes de sa page.
  async catalogFile (url) {
    const g = await this.game(url); if (g.failed) throw new Error('catalogue')
    return { content: g.row?.page || {}, release: g.row, partial: false, soon: null }
  }

  async saveContent (data) {
    const r = await this._req('/rest/v1/content?id=eq.1', { method: 'PATCH', body: { data }, auth: true, headers: { Prefer: 'return=representation' } })
    if (!r?.length) throw new UserError('Ton compte n’a pas le droit de modifier le launcher.')
  }

  async lastRelease () { return (await this._req('/rest/v1/releases?published=is.true&select=version,files&order=id.desc&limit=1', { auth: true }))[0] || null }
  async addRelease (row) { await this._req('/rest/v1/releases', { method: 'POST', body: row, auth: true }) }
}
module.exports = { Backend }
