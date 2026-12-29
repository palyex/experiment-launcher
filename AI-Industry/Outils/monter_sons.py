"""Découpe les sons du jeu : python monter_sons.py DOSSIER_DES_ORIGINAUX [DOSSIER_DE_SORTIE]

Rien n'est fabriqué ici : ni note, ni coup grave, ni écho calculés. Chaque son est un vrai enregistrement CC0 (voir Audio/SOURCES.md),
raccourci, nettoyé et mis au bon niveau ; quelques gestes en enchaînent deux. Les originaux portent leur numéro de freesound.org (« 504658.wav »).
"""
import subprocess, sys, tempfile, wave
from pathlib import Path
import numpy as np

R = 44100
ORIGINAUX = Path(sys.argv[1])
SORTIE = Path(sys.argv[2]) if len(sys.argv) > 2 else Path(__file__).resolve().parents[1] / "Assets/AIIndustry/Audio"


def lire(n):
    w = wave.open(str(ORIGINAUX / f"{n}.wav")); return np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float) / 32768


def chocs(n, ecart=.22, seuil=.3):
    """Instants des chocs, en secondes, du plus tôt au plus tard."""
    a = lire(n); p = 220; e = np.array([np.abs(a[i:i + p]).max() for i in range(0, len(a) - p, p)]); r = []
    for i in np.where(e > seuil * e.max())[0]:
        if not r or i * p / R - r[-1] > ecart: r.append(i * p / R)
    return r


def extrait(n, debut, duree, fondu=.06):
    """Un morceau de l'enregistrement, à sa vitesse d'origine."""
    a = lire(n); d = max(0, int(debut * R)); s = a[d:d + int(duree * R)].copy(); q = min(len(s) // 2, int(fondu * R))
    s[-q:] *= np.linspace(1, 0, q) ** 2; s[:60] *= np.linspace(0, 1, 60); return s / np.abs(s).max()


def coup(n, rang, duree, avant=.012, **k): return extrait(n, chocs(n, **k)[rang] - avant, duree)


def filtre(a, bas=0, haut=1e9):
    F = np.fft.rfft(a); q = np.maximum(np.fft.rfftfreq(len(a), 1 / R), 1); return np.fft.irfft(F / np.sqrt(1 + (bas / q) ** 4) / np.sqrt(1 + (q / haut) ** 4), len(a))


def suite(*couches):
    """Enregistrements posés l'un après l'autre : (instant, force, son)."""
    m = np.zeros(max(int(t * R) + len(s) for t, _, s in couches))
    for t, g, s in couches: i = int(t * R); m[i:i + len(s)] += s * g
    return m


def boucle(n, debut, duree, raccord=1.5):
    """Morceau qui se répète sans couture : sa fin se fond dans ce qui précède son début."""
    a = lire(n); d, l, q = int(debut * R), int(duree * R), int(raccord * R); s = a[d:d + l].copy(); t = np.linspace(0, 1, q)
    s[-q:] = s[-q:] * np.sqrt(1 - t) + a[d - q:d] * np.sqrt(t); return s


def ecrire(nom, a, niveau=.8, bas=35, fin=.02):
    q = int(fin * R); s = np.concatenate([a, np.zeros(q)]) if fin else a; s = filtre(s, bas); s *= niveau / np.abs(s).max()
    if fin: s[-q:] *= np.linspace(1, 0, q)
    with tempfile.NamedTemporaryFile(suffix=".wav") as f:
        w = wave.open(f.name, "wb"); w.setparams((1, 2, R, 0, "NONE", "")); w.writeframes((s * 32767).astype(np.int16).tobytes()); w.close()
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f.name, "-c:a", "libvorbis", "-q:a", "6", str(SORTIE / f"{nom}.ogg")], check=True)
    print(f"{nom:18} {len(s) / R:.2f} s")


# ---- Montage : la vraie pièce, ou l'objet le plus proche ----
for i, r in enumerate((0, -1)): ecrire(f"Barrette_{i + 1}", coup(504658, r, .2))
ecrire("Processeur", suite((0, .55, coup(151778, 0, .16)), (.2, 1, coup(815493, 0, .26))))
ecrire("CarteMere", coup(110548, 0, .45))
ecrire("CarteGraphique", suite((0, .6, coup(677386, 0, .2)), (.16, 1, coup(677386, 2, .32))))
ecrire("Ventirad", suite((0, .8, coup(94120, 0, .35)), (.22, 1, coup(815493, 0, .26))))
ecrire("Alimentation", coup(822566, 0, .55))
ecrire("Boitier", extrait(557389, .45, 1.0, .35))               # un vrai boîtier de PC que l'on ouvre...
ecrire("Panneau", extrait(557389, 3.85, .8, .25))               # ... et que l'on referme
for i, r in enumerate((1, 3, 5)): ecrire(f"Fiche_{i + 1}", coup(523612, r, .3, seuil=.5, ecart=.5))
for i, r in enumerate((1, 4, 8)): ecrire(f"Visser_{i + 1}", coup(496286, r, .55, avant=.03, ecart=.6), .7)
ecrire("Demarrage", np.tanh(extrait(52050, .4, 4.6, 1.8) * 3))             # un vrai PC que l'on allume
# ---- Progression : de vrais instruments ----
ecrire("Carillon", extrait(33188, 0, 1.3, .9), .55)             # vibraphone
ecrire("Termine", extrait(528980, 0, 5.2, 2.6), .7)             # vibraphone, phrase entière
ecrire("Reussite", coup(221515, 0, 1.9), .6)                    # sonnette de comptoir
d = max(chocs(505063, ecart=2.5, seuil=.6)[1:3], key=lambda t: t); ecrire("Niveau", extrait(505063, d - .9, 3.2, 1.6), .65)   # harpe
# ---- Interface et maison ----
ecrire("Bouton", coup(683099, 0, .09), .5)                      # clic de souris
ecrire("Refus", extrait(629987, .1, .42, .12), .6, 60)          # deux coups sur du bois
ecrire("Achat", extrait(209578, .06, 1.6, .7), .7)              # caisse enregistreuse
ecrire("Livraison", extrait(69384, .5, 2.8, 1.4), .7)         # sonnette de porte
ecrire("Disjoncteur", coup(131599, 0, .6))                      # gros interrupteur de tableau électrique
ecrire("Plier", extrait(459447, .1, .75, .2), .7)
ecrire("Jeter", extrait(498434, .12, 1.15, .4), .75)
ecrire("BoucleClimatiseur", boucle(148906, 3, 12), .5, 30, 0)
# ---- Chocs, chantier et visites ----
ecrire("Accident_1", extrait(420356, 0, 2.4, .8), .85)          # tôle, puis débris
ecrire("Accident_2", extrait(592388, 0, 2.2, .7), .85)          # tôle et verre
ecrire("Verre_1", extrait(221528, .31, .7, .3), .7, 120)
ecrire("Verre_2", extrait(244238, .29, 1.15, .4), .7, 120)
ecrire("BouclePneus", boucle(71739, 5, 8, 1.2), .6, bas=200, fin=0)   # pneus qui crissent en virage
ecrire("Sonnette", extrait(442280, .02, 2.6, 1.4), .6)          # ding, dong
ecrire("Perceuse_1", extrait(734353, 5.85, 2.2, .3), .6, 90)    # visseuse
ecrire("Perceuse_2", extrait(551505, .07, 1.2, .2), .6, 90)
ecrire("Arc_1", extrait(393822, 11.7, .4, .08), .5, 200); ecrire("Arc_2", extrait(393822, 14.92, .33, .08), .5, 200)
# ---- Villas ----
ecrire("BaieOuvre", extrait(376407, 2.82, 1.6, .3), .6, 60)     # baie vitrée qui coulisse
ecrire("BaieFerme", extrait(376407, 5.85, 1.75, .4), .6, 60)    # ... et qui se verrouille
# ---- Accidents, pompiers et trombe d'eau ----
ecrire("Derapage_1", extrait(71737, 4.08, .85, .3), .7, 150); ecrire("Derapage_2", extrait(71737, 5.84, .6, .25), .7, 150)    # pneus bloqués
ecrire("BoucleSirene", boucle(139324, .467, 1.533, .02), .7, 90, 0)     # deux-tons
ecrire("BoucleIncendie", boucle(249418, 3, 11, 1.5), .8, 40, 0)
ecrire("BoucleLance", boucle(675571, 6, 14, 1.5), .6, 90, 0)            # lance à eau
ecrire("BoucleTrombe", boucle(117610, 8, 24, 3), .85, 40, 0)            # vent qui hurle
ecrire("BoucleRaz", boucle(384360, 6, 22, 3), .85, 30, 0)               # grosses vagues
