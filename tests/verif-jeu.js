// Installe la vraie version publiée avec le moteur du launcher, puis la lance (sur Windows).
const fs = require('node:fs'); const path = require('node:path'); const { spawn, execFileSync } = require('node:child_process')
const { Installer } = require('../app/src/installer'); const URLJ = require('../app/src/config.json').gameUrl
;(async () => {
  const dir = process.argv[2]; const rel = await (await fetch(process.argv[3] || URLJ, { cache: 'no-store' })).json(); const mo = n => Math.round(n / 1e6) + ' Mo'
  console.log('Version', rel.version, 'sortie', rel.available_at, mo(rel.files.reduce((a, f) => a + f.size, 0))); for (const f of rel.files) console.log(' ', f.path, f.size)
  const t = Date.now(); const I = new Installer({ fetch }); await I.install(rel, dir); console.log('INSTALLÉ en', Math.round((Date.now() - t) / 1000), 's')
  for (const f of rel.files) if (fs.statSync(path.join(dir, f.path)).size !== f.size) throw new Error('taille ' + f.path)
  if (process.platform !== 'win32') return
  for (const args of [['--headless', '--quit-after', '900'], ['--rendering-driver', 'opengl3']]) {
    let out = ''; const p = spawn(path.join(dir, rel.exe), args, { cwd: dir }); p.stdout.on('data', d => { out += d }); p.stderr.on('data', d => { out += d }); let code = 'encore ouvert'; p.on('exit', c => { code = c })
    await new Promise(resolve => setTimeout(resolve, 45000))
    if (args.length === 2) try { execFileSync('powershell', ['-Command', "Add-Type -A System.Windows.Forms,System.Drawing; $b=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object Drawing.Bitmap $b.Width,$b.Height; [Drawing.Graphics]::FromImage($i).CopyFromScreen(0,0,0,0,$i.Size); $j=New-Object Drawing.Bitmap $i,800,600; $j.Save('ecran.jpg',[Drawing.Imaging.ImageFormat]::Jpeg)"]); console.log('IMG' + fs.readFileSync('ecran.jpg').toString('base64').replace(/.{2000}/g, '$&\nIMG')) } catch {}
    console.log('LANCÉ', args.join(' '), '->', code); console.log(out.split('\n').slice(0, 25).join('\n').slice(0, 3000)); if (code === 'encore ouvert') try { execFileSync('taskkill', ['/F', '/T', '/PID', String(p.pid)]) } catch {}
  }
  process.exit(0)
})().catch(e => { console.log('ÉCHEC', e.message); process.exit(1) })
