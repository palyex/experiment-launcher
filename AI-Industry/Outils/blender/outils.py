"""Outils du montage : tournevis et seringue de pâte thermique. La pointe est à l'origine, l'outil part vers -Z (vers le joueur).

    python outils.py modeles            -> Assets/AIIndustry/Art/Composants/outil-*.fbx
    python outils.py apercu <dossier>   -> images de contrôle
"""
import math, sys
import composants as C


def tournevis(m):
    # Pointe cruciforme aimantée, tige chromée, manche bi-matière à cannelures
    m.cyl("NoirMetal", (0, 0, -0.004), 0.0012, 0.008, "z", 24, r2=0.0028)
    for a in (0, 1): m.boite("NoirMetal", (0, 0, -0.0028), (0.0042 if a else 0.0009, 0.0009 if a else 0.0042, 0.0056), 0.0002)
    m.cyl("Chrome", (0, 0, -0.05), 0.0028, 0.086, "z", 32, biseau=0.0003)
    m.cyl("Laque", (0, 0, -0.018), 0.0031, 0.012, "z", 32, biseau=0.0003)
    m.cyl("Chrome", (0, 0, -0.095), 0.0052, 0.008, "z", 6, biseau=0.0005)
    m.cyl("Noir", (0, 0, -0.104), 0.0105, 0.012, "z", 40, r2=0.0085, biseau=0.0012)
    m.cyl("AutoOrange", (0, 0, -0.148), 0.0125, 0.078, "z", 48, biseau=0.003)
    for i in range(8):
        a = i * math.pi / 4; m.boite("Caoutchouc", (math.cos(a) * 0.0122, math.sin(a) * 0.0122, -0.147), (0.0042 + 0.001 * abs(math.sin(a)), 0.0042 + 0.001 * abs(math.cos(a)), 0.062), 0.0016, 3)
    m.anneau("Caoutchouc", (0, 0, -0.111), 0.0095, 0.0136, 0.005, "z", 48)
    m.cyl("Noir", (0, 0, -0.192), 0.0128, 0.012, "z", 48, biseau=0.0025); m.cyl("Chrome", (0, 0, -0.1986), 0.006, 0.0016, "z", 32, biseau=0.0004)


def seringue(m):
    m.cyl("Noir", (0, 0, -0.0065), 0.0009, 0.013, "z", 24, r2=0.0022); m.cyl("Noir", (0, 0, -0.0155), 0.0036, 0.005, "z", 32, r2=0.0068, biseau=0.0004)
    # La pâte se voit à travers le corps translucide
    m.cyl("Pate", (0, 0, -0.030), 0.0062, 0.024, "z", 40); m.cyl("Verre", (0, 0, -0.044), 0.0074, 0.052, "z", 48, biseau=0.0006)
    for i in range(9): m.boite("Noir", (0.0004, -0.0074, -0.024 - i * 0.0045), (0.0036 if i % 2 else 0.0058, 0.0004, 0.0004), 0)
    m.boite("Noir", (0, 0, -0.0712), (0.032, 0.0125, 0.0026), 0.0011, 3)
    m.cyl("Etiquette", (0, 0, -0.057), 0.0076, 0.017, "z", 48); m.boite("AutoOrange", (0, -0.0075, -0.057), (0.0085, 0.0007, 0.012), 0.0002)


def piston(m):
    m.cyl("Caoutchouc", (0, 0, -0.044), 0.0063, 0.004, "z", 32, biseau=0.0008)
    for a in (0, 1): m.boite("Blanc", (0, 0, -0.072), (0.0085 if a else 0.0012, 0.0012 if a else 0.0085, 0.054), 0.0003)
    m.cyl("Blanc", (0, 0, -0.0998), 0.0095, 0.0026, "z", 40, biseau=0.0009)


def pate(m):
    """Une noix de pâte d'environ 1 cm : le jeu l'étire puis l'écrase."""
    m.cyl("Pate", (0, 0, -0.0007), 0.0050, 0.0014, "z", 36, r2=0.0043, biseau=0.0004); m.cyl("Pate", (0, 0, -0.0020), 0.0043, 0.0013, "z", 36, r2=0.0022, biseau=0.0003); m.cyl("Pate", (0.0002, 0, -0.0032), 0.0021, 0.0014, "z", 24, r2=0.0004)


OBJETS = {"outil-tournevis": (tournevis, dict()), "outil-seringue": (seringue, dict()), "outil-piston": (piston, dict()), "outil-pate": (pate, dict())}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (0.9, -0.8, 0.45) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in OBJETS: C.exporter(n)
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in OBJETS: C.photo(n)
