"""Fabrique les trois petits carillons du jeu (créations originales) : python generer_sons.py -> Assets/AIIndustry/Audio/*.ogg"""
import subprocess, tempfile, wave
from pathlib import Path
import numpy as np

R, SORTIE = 44100, Path(__file__).resolve().parents[1] / "Assets/AIIndustry/Audio"


def note(f, debut, duree, total, force=1.0, douceur=0.006):
    """Timbre de cloche douce : quelques partiels qui s'éteignent d'autant plus vite qu'ils sont aigus."""
    t = np.arange(int(total * R)) / R - debut; a = np.zeros_like(t); on = t >= 0; u = t[on]
    for k, g in ((1, 1), (2, .32), (3.01, .13), (4.17, .06)): a[on] += g * np.sin(2 * np.pi * f * k * u) * np.exp(-u * (1.2 + k) * 2.2 / duree)
    a[on] *= np.minimum(1, u / douceur); return a * force


def ecrire(nom, a):
    echo = np.zeros(len(a) + R // 2); echo[:len(a)] += a
    for d, g in ((.031, .22), (.047, .17), (.083, .12), (.127, .08)): n = int(d * R); echo[n:n + len(a)] += a * g
    echo *= .8 / np.abs(echo).max(); echo[-4000:] *= np.linspace(1, 0, 4000)
    with tempfile.NamedTemporaryFile(suffix=".wav") as f:
        w = wave.open(f.name, "wb"); w.setparams((1, 2, R, 0, "NONE", "")); w.writeframes((echo * 32767).astype(np.int16).tobytes()); w.close()
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f.name, "-c:a", "libvorbis", "-q:a", "5", str(SORTIE / f"{nom}.ogg")], check=True)


ecrire("Demarrage", sum(note(f, d, 1.6, 2.2, g, .03) for f, d, g in ((220, 0, .7), (329.63, .09, .6), (440, .18, .6), (659.26, .3, .5))))
ecrire("Reussite", sum(note(f, d, .8, 1.3, g) for f, d, g in ((587.33, 0, .8), (880, .12, 1))))
ecrire("Niveau", sum(note(f, d, 1.0, 1.9, g) for f, d, g in ((523.25, 0, .8), (659.26, .1, .8), (783.99, .2, .8), (1046.5, .32, 1), (1318.5, .34, .4))))
