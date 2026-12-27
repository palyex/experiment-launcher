// Avant de montrer une version d'AI INDUSTRY aux joueurs : l'installer avec le moteur du launcher, puis la lancer sous Windows.
// node tests/verif-ai-industry.js <manifeste.json> <dossier>
const fs = require('node:fs'); const path = require('node:path'); const { spawn, execFileSync } = require('node:child_process')
const { Installer } = require('../app/src/installer')
;(async () => {
  const rel = JSON.parse(fs.readFileSync(process.argv[2], 'utf8')); const dir = path.resolve(process.argv[3])
  let t = Date.now(); await new Installer({ fetch }).install(rel, dir); console.log('INSTALLÉ', rel.version, rel.files.length, 'fichiers en', Math.round((Date.now() - t) / 1000), 's')
  if (process.platform !== 'win32') return
  // Pas de carte graphique sur ce Windows : dessin par le processeur.
  const log = path.resolve('joueur.log'); const p = spawn(path.join(dir, rel.exe), ['-force-d3d11', '-force-driver-type-warp', '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720', '-logFile', log], { cwd: dir }); let fin; p.on('exit', c => { fin = c })
  t = Date.now(); while (fin === undefined && Date.now() - t < 60000) await new Promise(resolve => setTimeout(resolve, 1000))
  const txt = fs.existsSync(log) ? fs.readFileSync(log, 'utf8') : ''; console.log(txt.slice(0, 6000))
  if (fin === undefined) execFileSync('powershell', ['-Command', "Add-Type -A System.Windows.Forms,System.Drawing; $b=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object Drawing.Bitmap $b.Width,$b.Height; [Drawing.Graphics]::FromImage($i).CopyFromScreen(0,0,0,0,$i.Size); $i.Save('ecran.jpg',[Drawing.Imaging.ImageFormat]::Jpeg)"])
  if (fin !== undefined) throw new Error('le jeu s’est fermé tout seul, code ' + fin)
  execFileSync('taskkill', ['/F', '/T', '/PID', String(p.pid)])
  if (!/Direct3D/.test(txt)) throw new Error('aucun affichage démarré')
  const bad = txt.match(/^.*(Exception|Shader error|NullReference|Crash!!!).*$/m); if (bad) throw new Error('erreur dans le jeu : ' + bad[0])
  console.log('LANCÉ sans erreur pendant 60 s')
})().then(() => process.exit(0), e => { console.log('::error::' + e.message); process.exit(1) })
