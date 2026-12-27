"""Génère toutes les textures du jeu (aucune image externe).
Usage : python3 Outils/generer_textures.py   (nécessite numpy et Pillow)
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

RACINE = Path(__file__).resolve().parent.parent / "Assets/AIIndustry"
SORTIE = RACINE / "Art/Textures"
rng = np.random.default_rng(9)


def bruit(h, w, ex, ey):
    """Bruit répétable, étiré de ex pixels en x et ey en y, ramené à moyenne 0 et écart-type 1."""
    spectre = np.fft.rfft2(rng.standard_normal((h, w)))
    fy, fx = np.fft.fftfreq(h)[:, None], np.fft.rfftfreq(w)[None, :]
    champ = np.fft.irfft2(spectre * np.exp(-2 * np.pi**2 * ((fx * ex) ** 2 + (fy * ey) ** 2)), (h, w))
    return (champ - champ.mean()) / champ.std()


def normales(hauteur, force):
    dx = (np.roll(hauteur, -1, 1) - np.roll(hauteur, 1, 1)) * force
    dy = (np.roll(hauteur, 1, 0) - np.roll(hauteur, -1, 0)) * force
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5


def enregistrer(nom, image):
    Image.fromarray((np.clip(image, 0, 1) * 255).astype(np.uint8)).save(SORTIE / f"{nom}.png", optimize=True)


def couleur(r, g, b):
    return np.array([r, g, b]) / 255


def plancher(n=1024, lames=12):
    veine = bruit(n, n, 70, 1.3) * 0.6 + bruit(n, n, 160, 5) * 0.6
    teinte, joint = np.zeros((n, n)), np.zeros((n, n))
    y = np.linspace(0, n, lames + 1).astype(int)
    for i in range(lames):
        a, b = y[i], y[i + 1]
        veine[a:b] = np.roll(veine[a:b], rng.integers(n), axis=1)
        debut = int((i * 0.382 % 1) * n)
        coupe = (debut + int(n * rng.uniform(0.42, 0.58))) % n
        masque = ((np.arange(n) - debut) % n) < ((coupe - debut) % n)
        teinte[a:b] = np.where(masque, rng.normal(), rng.normal())
        joint[a:a + 2] = 1
        joint[a:b, debut:debut + 2] = 1
        joint[a:b, coupe:coupe + 2] = 1
    ton = veine * 0.05 + teinte * 0.055
    rgb = couleur(168, 124, 84) * (1 + ton)[..., None]
    rgb *= (1 - 0.62 * joint)[..., None]
    enregistrer("Plancher", rgb)
    enregistrer("Plancher_Normales", normales(veine * 0.05 - joint, 1.1))


def bois(n=512):
    veine = bruit(n, n, 60, 1.6) * 0.5 + bruit(n, n, 120, 8) * 0.7
    enregistrer("Bois", couleur(214, 186, 148) * (1 + veine * 0.045)[..., None])


def tissu(n=512, fils=64):
    y, x = np.mgrid[0:n, 0:n] / n * fils * 2 * np.pi / 2
    trame = np.where(np.sin(x) * np.sin(y) > 0, np.abs(np.sin(x)), np.abs(np.sin(y)))
    enregistrer("Tissu", np.repeat((0.86 + trame * 0.1 + bruit(n, n, 3, 3) * 0.02)[..., None], 3, 2))
    enregistrer("Tissu_Normales", normales(trame + bruit(n, n, 2, 2) * 0.12, 0.8))


def enduit(n=512):
    enregistrer("Enduit_Normales", normales(bruit(n, n, 2.2, 2.2) * 0.5 + bruit(n, n, 9, 9), 0.55))


def sol_exterieur(nom, base, couches, n=512):
    """Bitume, herbe et béton : une couleur, variée par des taches de plusieurs tailles (en pixels)."""
    variation = 1 + sum(poids * bruit(n, n, taille, taille) for taille, poids in couches)
    enregistrer(nom, np.array(base)[None, None] / 255 * variation[..., None])


def tapis(l=1024, h=704):
    img = Image.new("RGB", (l, h), (221, 211, 192))
    d = ImageDraw.Draw(img)
    encre, ocre, bleu = (52, 66, 82), (201, 137, 66), (112, 138, 150)
    d.rectangle([26, 26, l - 27, h - 27], outline=encre, width=9)
    d.rectangle([48, 48, l - 49, h - 49], outline=ocre, width=4)
    pas = 116
    for j in range(5):
        for i in range(8):
            cx, cy = 106 + i * pas, 120 + j * pas
            r = 42
            teinte = [encre, bleu, ocre, bleu][(i + 2 * j) % 4]
            d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=teinte)
            d.polygon([(cx, cy - 16), (cx + 16, cy), (cx, cy + 16), (cx - 16, cy)], fill=(221, 211, 192))
    a = np.asarray(img.filter(ImageFilter.GaussianBlur(1.2))) / 255
    y = np.arange(h)[:, None]
    laine = 0.93 + 0.05 * np.sin(y * np.pi / 2.5) + bruit(h, l, 1.2, 1.2) * 0.035
    enregistrer("Tapis", a * laine[..., None])


def affiche(l=640, h=900):
    """Collines au crépuscule, en aplats."""
    y, x = np.mgrid[0:h, 0:l]
    haut, bas = couleur(38, 60, 92), couleur(240, 170, 112)
    t = np.clip(y / (h * 0.62), 0, 1)[..., None]
    img = haut * (1 - t) + bas * t
    img[(x - l * 0.63) ** 2 + (y - h * 0.40) ** 2 < 74**2] = couleur(255, 226, 168)
    plans = [(0.56, 46, 1.1, (196, 122, 104)), (0.66, 58, 1.7, (132, 86, 100)),
             (0.77, 50, 2.3, (74, 62, 90)), (0.89, 38, 1.4, (34, 38, 62))]
    for k, (base, amp, freq, c) in enumerate(plans):
        crete = h * base - amp * np.sin(x / l * np.pi * freq + k * 1.9) - amp * 0.35 * np.sin(x / l * np.pi * freq * 2.7 + k)
        img[y > crete] = couleur(*c)
    marge = 34
    cadre = np.ones_like(img) * couleur(240, 235, 224)
    cadre[marge:-marge, marge:-marge] = img[marge:-marge, marge:-marge]
    enregistrer("Affiche", cadre)


def ecran(l=1280, h=720):
    y, x = np.mgrid[0:h, 0:l]
    t = np.clip((x / l + y / h) / 2, 0, 1)[..., None]
    fond = couleur(20, 34, 52) * (1 - t) + couleur(38, 84, 104) * t
    img = Image.fromarray((fond * 255).astype(np.uint8)).convert("RGBA")
    calque = Image.new("RGBA", img.size)
    d = ImageDraw.Draw(calque)
    for r in range(180, 900, 90):
        d.ellipse([l * 0.82 - r, h * 0.9 - r, l * 0.82 + r, h * 0.9 + r], outline=(160, 220, 226, 34), width=3)
    img = Image.alpha_composite(img, calque)
    d = ImageDraw.Draw(img)
    fort = lambda t: ImageFont.truetype(str(RACINE / "UI/Polices/Manrope_700Bold.ttf"), t)
    moyen = lambda t: ImageFont.truetype(str(RACINE / "UI/Polices/Manrope_500Medium.ttf"), t)
    d.text((86, 210), "AI INDUSTRY", font=fort(96), fill=(243, 241, 236))
    d.text((92, 340), "Session ouverte", font=moyen(42), fill=(200, 222, 226))
    d.text((92, 398), "Aucun logiciel installé", font=moyen(42), fill=(150, 184, 192))
    d.rectangle([0, h - 56, l, h], fill=(14, 22, 34))
    d.rounded_rectangle([22, h - 44, 54, h - 12], 7, fill=(255, 196, 84))
    img.convert("RGB").save(SORTIE / "Ecran.png", optimize=True)


def ecran_demarrage(l=1280, h=720):
    img = Image.new("RGB", (l, h), (14, 22, 24))
    d = ImageDraw.Draw(img)
    fort = lambda t: ImageFont.truetype(str(RACINE / "UI/Polices/Manrope_700Bold.ttf"), t)
    moyen = lambda t: ImageFont.truetype(str(RACINE / "UI/Polices/Manrope_500Medium.ttf"), t)
    d.text((90, 96), "Vérification du matériel", font=fort(58), fill=(226, 240, 230))
    for i, piece in enumerate(("Processeur", "Refroidisseur", "Mémoire", "Stockage", "Affichage")):
        d.text((90, 226 + i * 62), piece, font=moyen(38), fill=(150, 172, 164))
        d.text((560, 226 + i * 62), "OK", font=fort(38), fill=(142, 214, 148))
    d.rectangle((90, 574, 1190, 580), fill=(142, 214, 148))
    d.text((90, 604), "Machine prête. Aucun programme installé.", font=moyen(36), fill=(226, 240, 230))
    img.save(SORTIE / "Ecran_Demarrage.png", optimize=True)


if __name__ == "__main__":
    SORTIE.mkdir(parents=True, exist_ok=True)
    for f in (plancher, bois, tissu, enduit, tapis, affiche, ecran, ecran_demarrage):
        f()
    sol_exterieur("Bitume", (150, 150, 152), [(1.1, .10), (4, .04), (40, .04)])
    sol_exterieur("Herbe", (170, 176, 150), [(1.3, .13), (5, .07), (35, .07)])
    sol_exterieur("Beton", (196, 194, 188), [(1, .035), (10, .02), (50, .03)])
