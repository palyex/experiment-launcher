"""Ciels photographiés (HDRI) de Poly Haven, licence CC0, préparés pour Ciel.shader.

    python ciels.py [DOSSIER_DE_TELECHARGEMENT]

Seule la moitié haute est gardée. Le disque du soleil est effacé : le jeu dessine le sien, là où il se trouve vraiment.
Le soleil de la photo est ramené au milieu de l'image, pour que SkyView la tourne vers celui du jeu.
"""
import sys, tempfile, urllib.request
from pathlib import Path
import numpy as np

SORTIE = Path(__file__).resolve().parents[1] / "Assets/AIIndustry/Art/Ciels"
# nom : photo, taille, part des pixels plus sombres que « clair », valeur donnée à « clair », valeur la plus haute
CIELS = {"Jour": ("kloofendal_48d_partly_cloudy_puresky", "4k", 92, 0.92, 1.25), "Couchant": ("belfast_sunset_puresky", "2k", 60, 0.42, 3.0), "Couvert": ("overcast_soil_puresky", "2k", 60, 0.9, 1.5)}


def lire(fichier):
    d = Path(fichier).read_bytes(); i = d.index(b"\n\n") + 2; j = d.index(b"\n", i); t = d[i:j].split(); h, w = int(t[1]), int(t[3]); p = j + 1; a = np.frombuffer(d, np.uint8); s = np.zeros((h, w, 4), np.uint8)
    for y in range(h // 2):
        p += 4
        for c in range(4):
            x = 0
            while x < w:
                n = int(a[p]); p += 1
                if n > 128: s[y, x:x + n - 128, c] = a[p]; p += 1; x += n - 128
                else: s[y, x:x + n, c] = a[p:p + n]; p += n; x += n
    s = s[:h // 2]; e = s[..., 3].astype(np.float32); return s[..., :3] * np.where(e > 0, 2.0 ** (e - 136), 0)[..., None]


def ecrire(fichier, image):
    h, w, _ = image.shape; m = np.maximum(image.max(2), 1e-8); e = np.ceil(np.log2(m)); f = 256 / 2.0 ** e
    octets = np.concatenate([np.clip(image * f[..., None], 0, 255), (e + 128)[..., None]], 2).astype(np.uint8); s = bytearray(f"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y {h} +X {w}\n".encode())
    for y in range(h):
        s += bytes((2, 2, w >> 8, w & 255))
        for c in range(4):
            r = octets[y, :, c]
            for x in range(0, w, 128): b = r[x:x + 128]; s.append(len(b)); s += b.tobytes()
    Path(fichier).write_bytes(s)


if __name__ == "__main__":
    dossier = Path(sys.argv[1] if len(sys.argv) > 1 else tempfile.mkdtemp()); dossier.mkdir(exist_ok=True, parents=True); SORTIE.mkdir(exist_ok=True, parents=True)
    for nom, (photo, taille, part, clair, haut) in CIELS.items():
        source = dossier / f"{photo}_{taille}.hdr"
        if not source.exists(): urllib.request.urlretrieve(f"https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/{taille}/{photo}_{taille}.hdr", source)
        image = lire(source); lum = image.mean(2); flou = lum.reshape(lum.shape[0] // 32, 32, -1, 32).mean((1, 3)); soleil = (int(flou.max(0).argmax()) + 0.5) * 32
        image = np.roll(image, int(image.shape[1] / 2 - soleil), 1); image *= clair / np.percentile(image.mean(2), part)
        k = np.maximum(image.max(2), 1e-6); genou = haut * 0.7; doux = np.where(k > genou, genou + (haut - genou) * (1 - np.exp(-(k - genou) / (haut - genou))), k)   # les hautes lumières se tassent sans changer de couleur
        ecrire(SORTIE / f"Ciel_{nom}.hdr", image * (doux / k)[..., None]); print(nom, image.shape, "soleil", round(soleil / image.shape[1], 3))
