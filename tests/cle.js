// Contrôle de la clé d'envoi face au vrai GitHub. Usage : T=<jeton> node tests/cle.js accepte|refuse
const { GitHub } = require('../app/src/publisher')
new GitHub({ repo: process.env.GITHUB_REPOSITORY, token: process.env.T, fetch }).checkWrite().then(() => 'accepte', e => { console.log('message :', e.message); return /pas le droit/.test(e.message) ? 'refuse' : 'autre' })
  .then(r => { console.log('clé attendue', process.argv[2], 'obtenue', r); process.exit(r === process.argv[2] ? 0 : 1) })
