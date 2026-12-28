"""Matières photographiées de l'extérieur : téléchargées sur Poly Haven (licence CC0, libre de tout usage), puis accordées au jeu.

    pip install pillow numpy
    python matieres.py [nom...]     -> Assets/AIIndustry/Art/Textures/Ext_*.jpg
    python matieres.py neige        -> Ext_Neige et Ext_NeigeTassee, calculées ici : les photos de neige étaient couvertes de traces de pas
    python matieres.py feuillages   -> Plante_*.png, dessinés ici : rameaux, herbe et fleurs découpés
"""
import io, math, random, sys, urllib.request
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SORTIE = Path(__file__).resolve().parents[1] / "Assets/AIIndustry/Art/Textures"
ADRESSE = "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{0}/{0}_{1}_1k.jpg"

# nom dans le jeu : (matière Poly Haven, couleur moyenne voulue ou None, saturation, contraste)
MATIERES = {
    "Bitume": ("asphalt_04", (84, 86, 90), 0.5, 1.25), "Trottoir": ("concrete_pavement_02", (168, 163, 155), 0.8, 1.1), "Beton": ("brushed_concrete", (158, 155, 148), 0.7, 1.0),
    "Gazon": ("grass_ground", (92, 112, 52), 1.0, 1.25), "Terre": ("forest_ground_04", None, 0.9, 1.0), "Brique": ("red_brick_03", None, 1.0, 1.0), "BriqueClaire": ("large_red_bricks", (176, 118, 90), 0.75, 0.9),
    "Tuile": ("clay_roof_tiles_03", (158, 88, 62), 0.85, 1.0), "Ardoise": ("grey_roof_tiles_02", (92, 98, 106), 0.8, 1.0), "Enduit": ("white_plaster_02", (232, 230, 226), 0.35, 0.75),
    "Bardage": ("corrugated_iron_02", (214, 218, 222), 0.4, 0.8), "Ecorce": ("bark_brown_02", (112, 98, 80), 0.55, 1.0), "Planches": ("weathered_planks", (150, 122, 92), 0.8, 1.1), "Graviers": ("tarred_gravel", (96, 96, 98), 0.6, 1.1),
    "Rocher": ("cliff_side", (132, 126, 118), 0.55, 1.15),
    "RouteNeige": ("asphalt_snow", (150, 155, 166), 0.4, 1.1),
}


def lire(matiere, genre):
    requete = urllib.request.Request(ADRESSE.format(matiere, genre), headers={"User-Agent": "Mozilla/5.0"})
    return Image.open(io.BytesIO(urllib.request.urlopen(requete, timeout=60).read())).convert("RGB")


def accorder(image, moyenne, saturation, contraste):
    a = np.asarray(image, np.float32); gris = a.mean(axis=2, keepdims=True); a = gris + (a - gris) * saturation
    m = a.mean(axis=(0, 1)); a = (a - m) * contraste + (m if moyenne is None else np.array(moyenne, np.float32))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


# ---------- Neige fraîche, sans une trace de pas ----------

def neige(nom, graine, bosses, grain, teinte, n=1024):
    """Relief de neige qui se répète sans couture : congères douces, ondulations du vent, cristaux. Sa lumière et ses normales en découlent."""
    g = np.random.default_rng(graine); fy, fx = np.fft.fftfreq(n)[:, None] * n, np.fft.fftfreq(n)[None] * n
    def bruit(centre, largeur, etire=1.0):
        f = np.hypot(fx * etire, fy); f[0, 0] = 1e-6; b = np.fft.ifft2(np.fft.fft2(g.standard_normal((n, n))) * np.exp(-(np.log(f / centre) / largeur) ** 2)).real; return b / b.std()
    doux = bruit(3, .5) + .45 * bruit(8, .5); vent = bruit(26, .42, .38); croute = bruit(90, .5); fin = bruit(300, .45)
    h = bosses * (3.2 * doux + .2 * vent * (.6 + .4 * np.tanh(doux))) + grain * (.13 * croute + .055 * fin)
    dx, dy = np.roll(h, -1, 1) - np.roll(h, 1, 1), np.roll(h, -1, 0) - np.roll(h, 1, 0); v = np.dstack([-dx, dy, np.full_like(h, 1.0)]); v /= np.linalg.norm(v, axis=2, keepdims=True)
    Image.fromarray(np.uint8(np.clip(v * 127.5 + 127.5, 0, 255))).save(SORTIE / f"Ext_{nom}_Normales.jpg", quality=94)
    creux = np.clip(-doux * .32 - vent * .16, -1, 1)[..., None]; c = np.array(teinte, float) + creux * np.array([-9, -6, -2.5]) + (croute * 1.1 + fin * 1.7 * grain)[..., None]
    c[g.random((n, n)) > .9985] += 22   # cristaux qui accrochent la lumière
    Image.fromarray(np.uint8(np.clip(c, 0, 255))).save(SORTIE / f"Ext_{nom}.jpg", quality=92); print(nom)


# ---------- Feuillages dessinés ----------

def _feuille(d, x, y, angle, long, large, teinte, g):
    """Une feuille : deux moitiés de lumière différente, nervure claire."""
    ca, sa = math.cos(angle), math.sin(angle); t = lambda u, v: (x + ca * u - sa * v, y + sa * u + ca * v)
    k = g.uniform(0.72, 1.18); claire, sombre = [tuple(int(min(255, c * k * e)) for c in teinte) for e in (1.12, 0.86)]
    bord = [(long * i / 9, large / 2 * math.sin(math.pi * (i / 9) ** 0.8) ** 0.85) for i in range(10)]
    d.polygon([t(u, v) for u, v in bord] + [t(0, 0)], fill=(*claire, 255)); d.polygon([t(u, -v) for u, v in bord] + [t(0, 0)], fill=(*sombre, 255))
    d.line([t(0, 0), t(long * 0.94, 0)], fill=(*[min(255, int(c * k * 1.3 + 12)) for c in teinte], 255), width=max(1, int(large * 0.05)))


def _finir(img, nom, taille):
    """Réduit l'image et étend la couleur sous les bords transparents, pour ne pas avoir de liseré."""
    img = img.resize(taille if isinstance(taille, tuple) else (taille, taille), Image.LANCZOS); a = img.getchannel("A"); fond = img.convert("RGB"); masque = a.point(lambda v: 255 if v > 200 else 0)
    base = Image.composite(fond, Image.new("RGB", img.size), masque); poids = masque
    for r in (2, 6, 18, 60):
        f = np.asarray(base.filter(ImageFilter.GaussianBlur(r)), np.float32); w = np.asarray(poids.filter(ImageFilter.GaussianBlur(r)), np.float32)[..., None] / 255
        etendu = np.where(w > 0.004, f / np.maximum(w, 0.004), 0); vide = np.asarray(poids)[..., None] < 128
        base = Image.fromarray(np.clip(np.where(vide & (w > 0.004), etendu, np.asarray(base)), 0, 255).astype(np.uint8)); poids = Image.fromarray(np.where(np.asarray(poids) > 127, 255, np.where(w[..., 0] > 0.004, 255, 0)).astype(np.uint8))
    base.putalpha(a); base.save(SORTIE / f"Plante_{nom}.png", optimize=True); print(nom)


def rameau(nom, teintes, tiges, long, large, graine, n=2048):
    g = random.Random(graine); img = Image.new("RGBA", (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(img); feuilles = []
    def tige(x, y, a, l, ep, niveau):
        for i in range(26):
            u = i / 26; a += g.uniform(-0.09, 0.09); x2, y2 = x + math.cos(a) * l / 26, y + math.sin(a) * l / 26; d.line((x, y, x2, y2), fill=(86, 70, 50, 255), width=max(3, int(ep * (1 - u * 0.7)))); x, y = x2, y2
            if niveau and i > 5 and i % 4 == 0: tige(x, y, a + g.choice((-1, 1)) * g.uniform(0.5, 0.95), l * 0.5 * (1.1 - u * 0.6), ep * 0.6, niveau - 1)
            if i > (6 if niveau else 1): feuilles.extend((x, y, a + s * g.uniform(0.5, 1.25), u) for s in (-1, 1))
        feuilles.append((x, y, a, 1))
    for k in range(tiges): tige(n / 2 + (k - (tiges - 1) / 2) * n * 0.05, n * 0.99, -math.pi / 2 + (k - (tiges - 1) / 2) * 0.62, n * 0.8, 24, 1)
    g.shuffle(feuilles)
    for x, y, a, u in feuilles:
        l = long * g.uniform(0.7, 1.15)
        if 20 < x + math.cos(a) * l < n - 20 and 20 < y + math.sin(a) * l < n - 20: _feuille(d, x, y, a, l, large * l / long, g.choice(teintes), g)
    _finir(img, nom, 1024)


def aiguilles(nom, graine, n=2048):
    """Branche de sapin : tige centrale, rameaux en éventail, aiguilles serrées, plus claires au bout."""
    g = random.Random(graine); img = Image.new("RGBA", (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    def brin(x0, y0, a, l, ep):
        x1, y1 = x0 + math.cos(a) * l, y0 + math.sin(a) * l; d.line((x0, y0, x1, y1), fill=(74, 58, 42, 255), width=ep)
        for i in range(int(l / 7)):
            u = i / (l / 7); x, y = x0 + (x1 - x0) * u, y0 + (y1 - y0) * u
            for s in (-1, 1):
                b = a + s * g.uniform(0.45, 1.0); q = g.uniform(50, 78) * (1 - u * 0.35); k = g.uniform(0.75, 1.15) * (0.8 + 0.4 * u); t = g.choice([(44, 78, 48), (54, 90, 52), (38, 68, 46), (66, 100, 58)])
                d.line((x, y, x + math.cos(b) * q, y + math.sin(b) * q), fill=(*[int(c * k) for c in t], 255), width=8)
        if u > 0: return x1, y1
    haut = -math.pi / 2; brin(n / 2, n * 0.995, haut, n * 0.93, 26)
    for i in range(11):
        u = i / 11; y = n * (0.93 - 0.76 * u); l = n * 0.44 * (1 - u) ** 0.75 + 90
        for s in (-1, 1): brin(n / 2, y, haut + s * g.uniform(0.85, 1.05), l * g.uniform(0.88, 1.02), 14)
    _finir(img, nom, 1024)


def herbe(nom, teintes, brins, graine, fleurs=(), n=2048):
    g = random.Random(graine); img = Image.new("RGBA", (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for b in range(brins):
        x = g.uniform(0.06, 0.94) * n; h = n * g.uniform(0.35, 0.93) * (1 - 0.5 * abs(x / n - 0.5)); pli = g.uniform(-0.3, 0.3) * h; l = g.uniform(12, 22); t = g.choice(teintes); k = g.uniform(0.7, 1.15)
        pts = [(x + pli * (i / 12) ** 2, n - h * i / 12, l * (1 - (i / 12) ** 1.6)) for i in range(13)]
        for i in range(12):
            (x1, y1, l1), (x2, y2, l2) = pts[i], pts[i + 1]; e = k * (0.55 + 0.6 * i / 12); d.polygon([(x1 - l1, y1), (x1 + l1, y1), (x2 + l2, y2), (x2 - l2, y2)], fill=(*[min(255, int(c * e)) for c in t], 255))
        if fleurs and b % 5 == 0:
            c = g.choice(fleurs); fx, fy, r = pts[-1][0], pts[-1][1], g.uniform(46, 74)
            if not (90 < fx < n - 90 and fy > 90): continue
            for p in range(9): a = p * 2 * math.pi / 9; q = g.uniform(0.82, 1.08); u, v = fx + math.cos(a) * r * 0.62, fy + math.sin(a) * r * 0.5; d.ellipse((u - r * 0.42, v - r * 0.36, u + r * 0.42, v + r * 0.36), fill=(*[min(255, int(w * q)) for w in c], 255))
            d.ellipse((fx - r * 0.3, fy - r * 0.26, fx + r * 0.3, fy + r * 0.26), fill=(232, 176, 60, 255))
    _finir(img, nom, 512)


def feuillages():
    aiguilles("Sapin", 4)
    rameau("Rameau", [(86, 124, 48), (104, 140, 58), (70, 106, 44), (122, 146, 64)], 3, 150, 82, 3)
    rameau("Haie", [(58, 92, 42), (72, 108, 48), (48, 80, 38), (92, 122, 54)], 7, 128, 78, 8)
    herbe("Herbe", [(96, 128, 52), (112, 140, 60), (82, 112, 46), (138, 146, 76)], 90, 5)
    herbe("Fleurs", [(84, 116, 50), (98, 130, 56)], 80, 6, [(236, 236, 240), (226, 120, 150), (150, 110, 214), (240, 196, 84)])


if __name__ == "__main__":
    if sys.argv[1:] == ["neige"]: neige("Neige", 3, .34, .85, (232, 237, 246)); neige("NeigeTassee", 8, .26, 1.0, (226, 231, 241)); sys.exit()
    if sys.argv[1:] == ["feuillages"]: feuillages(); sys.exit()
    for nom in sys.argv[1:] or MATIERES:
        matiere, *reglages = MATIERES[nom]
        accorder(lire(matiere, "diff"), *reglages).save(SORTIE / f"Ext_{nom}.jpg", quality=90)
        lire(matiere, "nor_gl").save(SORTIE / f"Ext_{nom}_Normales.jpg", quality=92)
        print(nom, matiere)
