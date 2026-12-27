"""Dessine trois fonds d'écran de l'ordinateur du jeu : Circuit, Dunes et Aurore.
    python generer_fonds.py        (demande numpy et Pillow)"""
import numpy as np
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

L, H = 2560, 1440
SORTIE = Path(__file__).parent / "../Assets/AIIndustry/UI/Images/Fonds"
hasard = np.random.default_rng(12)


def melange(a, b, t):
    return np.asarray(a, float) * (1 - t[..., None]) + np.asarray(b, float) * t[..., None]


def enregistrer(image, nom):
    grain = hasard.normal(0, 1.3, (H, L, 1))  # évite les bandes dans les dégradés
    Image.fromarray(np.clip(np.asarray(image, float) + grain, 0, 255).astype("uint8")).save(SORTIE / f"{nom}.jpg", quality=92)


def vague(x, graine, douceur):
    g = np.random.default_rng(graine)
    return sum(np.sin(x * f * 2 * np.pi + g.uniform(0, 6.3)) * a for f, a in ((0.6 * douceur, 1), (1.3 * douceur, 0.45), (2.9 * douceur, 0.12)))


def dunes():
    x, y = np.meshgrid(np.linspace(0, 1, L), np.linspace(0, 1, H))
    im = melange((58, 74, 138), (255, 176, 132), np.clip(y / 0.62, 0, 1) ** 1.25)
    d = np.hypot((x - 0.68) * L / H, y - 0.4)
    im = im * (1 - np.clip((0.085 - d) / 0.002, 0, 1)[..., None]) + np.array((255, 236, 204.)) * np.clip((0.085 - d) / 0.002, 0, 1)[..., None]
    im += (np.exp(-d * 5) * 46)[..., None] * np.array((1, 0.72, 0.5))
    couleurs = [(214, 128, 128), (170, 92, 122), (116, 64, 108), (70, 44, 86), (34, 27, 56)]
    for i, c in enumerate(couleurs):
        crete = 0.52 + i * 0.105 + 0.034 * vague(x, 30 + i, 0.8 + i * 0.14)
        dedans = np.clip((y - crete) * H / 1.6, 0, 1)
        ombre = np.clip(1.16 - (y - crete) * 1.5, 0.72, 1.16)
        im = im * (1 - dedans[..., None]) + np.array(c, float) * ombre[..., None] * dedans[..., None]
    enregistrer(im, "Dunes")


def aurore():
    x, y = np.meshgrid(np.linspace(0, 1, L), np.linspace(0, 1, H))
    im = melange((8, 13, 34), (24, 50, 82), y ** 1.3)
    for n in range(900):
        px, py, t = hasard.integers(2, L - 2), int(hasard.uniform(0, 0.75) * H), hasard.uniform(40, 200)
        im[py, px] += t
        if t > 175: im[py - 1:py + 2, px - 1:px + 2] += t * 0.3
    for graine, base, haut, teinte in ((4, 0.56, 0.36, (52, 222, 160)), (9, 0.5, 0.42, (74, 150, 232)), (15, 0.63, 0.3, (150, 92, 220))):
        bas = base + 0.06 * vague(x, graine, 0.9)
        t = (bas - y) / haut
        rayons = 0.62 + 0.38 * np.sin(x * 190 + 6 * vague(x, graine + 1, 1.7)) * np.sin(x * 61 + graine)
        force = np.where(t > 0, np.exp(-t * 3.4) * np.clip(t * 14, 0, 1), 0) * rayons * (0.55 + 0.45 * np.sin(x * 5 + graine))
        im += np.clip(force, 0, 1)[..., None] * np.array(teinte) * 0.85
    for i, c in enumerate(((16, 32, 52), (9, 18, 32))):
        crete = 0.75 + i * 0.11 + 0.028 * vague(x, 60 + i, 2.1 - i * 0.5)
        dedans = np.clip((y - crete) * H / 1.6, 0, 1)[..., None]
        im = im * (1 - dedans) + np.array(c, float) * dedans
    enregistrer(im, "Aurore")


def circuit():
    k = 2
    im = Image.new("RGB", (L * k, H * k), (19, 30, 66)); d = ImageDraw.Draw(im)
    pas = 40 * k
    prises = set()
    for n in range(420):
        x, y = int(hasard.integers(0, L * k // pas)), int(hasard.integers(0, H * k // pas))
        direction, points = hasard.integers(0, 8), [(x, y)]
        for _ in range(int(hasard.integers(3, 13))):
            dx, dy = ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1))[direction]
            suivant = (points[-1][0] + dx, points[-1][1] + dy)
            if suivant in prises: break
            points.append(suivant)
            if hasard.random() < 0.28: direction = (direction + hasard.choice((-1, 1))) % 8
        if len(points) < 3 or points[0] in prises: continue
        prises.update(points)
        r = hasard.random()
        c = (240, 104, 74) if r < 0.05 else (255, 190, 96) if r < 0.09 else (44, 66, 128) if r < 0.7 else (32, 49, 98)
        px = [(a * pas, b * pas) for a, b in points]
        d.line(px, fill=c, width=5 * k, joint="curve")
        for a, b in (px[0], px[-1]): d.ellipse((a - 9 * k, b - 9 * k, a + 9 * k, b + 9 * k), fill=(19, 30, 66), outline=c, width=5 * k)
    im = np.asarray(im.resize((L, H), Image.LANCZOS), float)
    x, y = np.meshgrid(np.linspace(0, 1, L), np.linspace(0, 1, H))
    enregistrer(im * (1.18 - 0.55 * np.hypot(x - 0.62, y - 0.42))[..., None], "Circuit")


if __name__ == "__main__":
    dunes(); aurore(); circuit()
