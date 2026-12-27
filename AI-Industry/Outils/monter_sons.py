"""Fabrique les sons du montage : python monter_sons.py DOSSIER_DES_ORIGINAUX -> Assets/AIIndustry/Audio/*.ogg

Chaque geste superpose un vrai enregistrement CC0 (voir Audio/SOURCES.md), un coup grave qui donne du poids à la pièce,
et l'écho très court d'une petite pièce. Les originaux se nomment d'après leur numéro sur freesound.org (« 504658.wav »).
"""
import subprocess, sys, tempfile, wave
from pathlib import Path
import numpy as np

R, SORTIE = 44100, Path(__file__).resolve().parents[1] / "Assets/AIIndustry/Audio"
ORIGINAUX = Path(sys.argv[1])
hasard = np.random.default_rng(7)


def lire(n):
    w = wave.open(str(ORIGINAUX / f"{n}.wav")); return np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float) / 32768


def coups(n, ecart=.22, seuil=.3):
    """Instants des chocs, du plus tôt au plus tard."""
    a = lire(n); p = 220; e = np.array([np.abs(a[i:i + p]).max() for i in range(0, len(a) - p, p)]); r = []
    for i in np.where(e > seuil * e.max())[0]:
        if not r or i * p - r[-1] > ecart * R: r.append(i * p)
    return a, r


def coup(n, rang, duree, vitesse=1.0, avant=.012, **k):
    a, r = coups(n, **k); d = max(0, r[rang] - int(avant * R)); s = a[d:d + int(duree * R)].copy()
    q = min(len(s) // 3, int(.06 * R)); s[-q:] *= np.linspace(1, 0, q) ** 2; s[:40] *= np.linspace(0, 1, 40)
    if vitesse != 1: s = np.interp(np.arange(0, len(s) - 1, vitesse), np.arange(len(s)), s)
    return s / np.abs(s).max()


def grave(f, duree, chute=1.5):
    t = np.arange(int(duree * R)) / R; return np.sin(2 * np.pi * (f * t + f * .06 * (1 - np.exp(-t * 40)))) * np.exp(-t * chute * 6 / duree) * np.minimum(1, t / .002)


def filtre(a, bas=0, haut=1e9):
    F = np.fft.rfft(a); q = np.maximum(np.fft.rfftfreq(len(a), 1 / R), 1); F *= 1 / np.sqrt(1 + (bas / q) ** 4) / np.sqrt(1 + (q / haut) ** 4); return np.fft.irfft(F, len(a))


def mele(*couches):
    """Couches (instant, force, son)."""
    m = np.zeros(max(int(t * R) + len(s) for t, _, s in couches))
    for t, g, s in couches: i = int(t * R); m[i:i + len(s)] += s * g
    return m


def cloche(f, duree, force=1.0):
    t = np.arange(int(duree * R)) / R
    return force * np.minimum(1, t / .004) * sum(g * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (1.2 + k) * 2.4 / duree) for k, g in ((1, 1), (2, .28), (3.01, .1)))


def ecrire(nom, a, niveau=.8, salle=.16):
    bruit = hasard.standard_normal(int(.22 * R)) * np.exp(-np.arange(int(.22 * R)) / R * 26); bruit = filtre(bruit, 300, 5200); bruit /= np.sqrt((bruit ** 2).sum())
    n = len(a) + len(bruit); echo = np.fft.irfft(np.fft.rfft(a, n) * np.fft.rfft(bruit, n), n); s = np.zeros(n); s[:len(a)] += a; s += echo * salle
    s = filtre(s, 35); s = np.tanh(s / np.abs(s).max() * 1.35); s *= niveau / np.abs(s).max(); s[-1500:] *= np.linspace(1, 0, 1500)
    with tempfile.NamedTemporaryFile(suffix=".wav") as f:
        w = wave.open(f.name, "wb"); w.setparams((1, 2, R, 0, "NONE", "")); w.writeframes((s * 32767).astype(np.int16).tobytes()); w.close()
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f.name, "-c:a", "libvorbis", "-q:a", "6", str(SORTIE / f"{nom}.ogg")], check=True)
    print(f"{nom:16} {len(s) / R:.2f} s")


# Barrettes et processeur : clics nets et courts
ecrire("Barrette_1", mele((0, 1, coup(504658, 0, .16)), (0, .35, grave(150, .09))))
ecrire("Barrette_2", mele((0, 1, coup(504658, -1, .16, 1.06)), (0, .35, grave(165, .09))))
ecrire("Processeur", mele((0, .35, coup(151778, 0, .1, 1.5)), (.17, .5, coup(815493, 0, .2, 1.1)), (.24, 1, coup(381854, -1, .16, 1.15)), (.24, .4, grave(130, .1))))
# Cartes : on sent la masse
ecrire("CarteMere", mele((0, .7, coup(110548, 0, .3, .92)), (.02, .6, coup(94120, 0, .25, .9)), (0, .6, grave(92, .18))))
ecrire("CarteGraphique", mele((0, .5, coup(677386, 0, .2, .85)), (.09, 1, coup(677386, 2, .24, .82)), (.09, .9, grave(74, .24)), (.2, .5, coup(381854, -1, .14, .9))))
ecrire("Ventirad", mele((0, .7, coup(822566, 0, .3, 1.1)), (.13, .8, coup(815493, 0, .22, .85)), (0, .5, grave(98, .16))))
ecrire("Alimentation", mele((0, .8, coup(822566, 0, .38, .8)), (.05, .5, coup(94120, 0, .25, .75)), (0, 1, grave(62, .28))))
ecrire("Boitier", mele((0, .8, coup(110548, 0, .32, .7)), (.01, .6, coup(822566, 0, .38, .68)), (0, 1, grave(55, .32))))
# Fiches et panneau
for i, r in enumerate((0, 1)): ecrire(f"Fiche_{i + 1}", mele((0, 1, coup(876257, r, .2, .95 + .08 * i)), (0, .4, grave(120, .1))))
ecrire("Panneau", mele((0, .8, coup(594451, 0, .22, .8)), (.05, .9, coup(110548, 0, .3, .85)), (.05, .9, grave(70, .22)), (.17, .4, coup(156649, 0, .16, 1.1))), salle=.2)
# Tournevis : quelques crans rapides, puis le serrage
crans = [(i * .031, .3 + .045 * i, coup(698699, -3 - i % 3, .05, 1.35 + .02 * i, .004)) for i in range(6)]
ecrire("Visser", mele(*crans, (.2, .9, coup(815493, 0, .13, 1.3)), (.2, .3, grave(170, .07))), .75, .08)
# Notes de progression et final : le timbre des carillons du jeu
ecrire("Carillon", cloche(523.25, .9), .6, .35)
ecrire("Termine", mele((0, .5, cloche(261.63, 2.2)), (.0, .7, cloche(523.25, 1.8)), (.09, .7, cloche(659.26, 1.8)), (.18, .75, cloche(783.99, 1.9)), (.3, .95, cloche(1046.5, 2.0)), (.42, .4, cloche(1567.98, 1.6))), .75, .4)
# Démarrage : bouton, ventilateurs qui montent, accord doux
souffle = filtre(lire(170658)[:int(3.4 * R)], 60, 6000); souffle = souffle / np.abs(souffle).max() * np.linspace(.15, 1, len(souffle)) ** .8; souffle[-int(1.5 * R):] *= np.linspace(1, 0, int(1.5 * R)) ** 1.5
accord = [(.42 + i * .1, .34, cloche(f, 2.3)) for i, f in enumerate((220, 329.63, 440, 659.26, 880))]
ecrire("Demarrage", mele((0, .9, coup(693859, 0, .14)), (0, .4, grave(110, .1)), (.12, .5, souffle), *accord), .8, .25)
