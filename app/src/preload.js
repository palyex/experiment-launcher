const { contextBridge, ipcRenderer } = require('electron')
contextBridge.exposeInMainWorld('xl', {
  call: async (name, arg, jeu) => { const r = await ipcRenderer.invoke('api', name, arg, jeu); if (r.error) throw new Error(r.error); return r.value },
  onState: f => ipcRenderer.on('state', (_e, s) => f(s)),
  onToast: f => ipcRenderer.on('toast', (_e, t) => f(t))
})
