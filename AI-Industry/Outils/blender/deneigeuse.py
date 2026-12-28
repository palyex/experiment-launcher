"""Déneigeuse de Valcime : la cabine et le châssis du petit camion, une lame, une saleuse et des gyrophares. Avant vers +Z.

    python deneigeuse.py modeles
    python deneigeuse.py apercu DOSSIER
"""
import math, sys
import composants as C  # charge Blender
import vehicules
from mathutils import Matrix
from camion import camion
from carrosserie import V, tube
from mobilier import surface

ANGLE = 17  # la lame repousse la neige vers le bord droit


def lame(m):
    """Lame courbe en travers, avec ses nervures, son racleur et ses vérins."""
    k = len(m.formes); large = 1.56
    profil = lambda v: (.07 + .98 * v, .02 + .34 * (1 - math.cos(v * 1.9)) * .62 - .16 * math.sin(v * math.pi))   # hauteur, avancée
    for ecart, mat in ((0, "AutoOrange"), (-.035, "Fonte")):
        surface(m, mat, lambda u, v, e=ecart: ((u * 2 - 1) * (large + .05 * v), profil(v)[0] * (1 + .16 * abs(u * 2 - 1) ** 3 * v), profil(v)[1] + e), 40, 18, .012)
    m.boite("Acier", (0, .085, .045), (large * 2, .15, .022), .004); [m.cyl("AcierBrosse" if "AcierBrosse" in C.MATERIAUX else "Acier", (-large + .12 + i * .24, .12, .06), .016, .014, "z", 6) for i in range(14)]
    for i in range(9):   # nervures au dos
        x = -large + .1 + i * (large * 2 - .2) / 8
        m.boite("Fonte", (x, .52, -.215), (.022, .66, .1), .004)
    for y in (.3, .74): m.boite("Fonte", (0, y, -.27), (large * 1.7, .09, .06), .01)
    for i in range(12):   # bande de signalisation
        x = -large + .13 + i * .26; m.boite("AutoBlanche" if i % 2 else "Rouge" if "Rouge" in C.MATERIAUX else "Corail", (x, 1.02 * (1 + .16 * abs(x / large) ** 3), profil(.97)[1] + .012), (.25, .09, .012), .003)
    for s in (-1, 1):   # jalons de gabarit
        m.cyl("Clignotant", (s * (large + .02), 1.52, .2), .016, .62, "y", 12); m.cyl("AutoBlanche", (s * (large + .02), 1.62, .2), .0175, .1, "y", 12)
        m.tuyau("Fonte", [(s * .5, .5, -.2), (s * .45, .52, -.55)], .05)
    for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((0, 0, 3.32))) @ Matrix.Rotation(math.radians(-ANGLE), 4, "Z"))
    # Attelage : cadre, bras et vérins
    m.boite("Fonte", (0, .56, 2.66), (1.2, .5, .08), .012); m.boite("Fonte", (0, .42, 2.86), (.5, .12, .5), .012)
    for s in (-1, 1):
        m.tuyau("Acier", [(s * .42, .72, 2.68), (s * .4 , .66, 3.02)], .034); m.tuyau("Fonte", [(s * .42, .73, 2.66), (s * .41, .69, 2.86)], .052)
        m.tuyau("Caoutchouc", [(s * .2, .8, 2.62), (s * .22, .95, 2.8), (s * .32, .74, 2.95)], .013)


def saleuse(m):
    """Trémie à sel, grille, escalier, disque d'épandage et panneau de signalisation."""
    bas, haut, z0, z1 = (.42, .86), (.98, 2.06), -2.35, .78
    for s in (-1, 1):
        surface(m, "AutoOrange", lambda u, v, s=s: (s * (bas[0] + (haut[0] - bas[0]) * min(1, v * 1.35)), bas[1] + (haut[1] - bas[1]) * v, z0 + (z1 - z0) * u), 30, 12, .02)
        for i in range(8): z = z0 + .1 + i * (z1 - z0 - .2) / 7; m.boite("AutoOrange", (s * (haut[0] + .012), 1.86, z), (.05, .42, .05), .006); m.tuyau("NoirMetal", [(s * .99, 1.64, z), (s * .5, .9, z)], .018)
        m.boite("Fonte", (s * haut[0], 2.07, (z0 + z1) / 2), (.08, .07, z1 - z0 + .06), .012); m.boite("NoirMetal", (s * .45, .8, (z0 + z1) / 2), (.1, .12, z1 - z0), .01)
        for i in range(6): m.boite("AutoBlanche" if i % 2 else "Rouge" if "Rouge" in C.MATERIAUX else "Corail", (s * (haut[0] + .04), 2.07, z0 + .3 + i * .5), (.008, .06, .46), .002)
    for z in (z0, z1): m.decoupe("AutoOrange", [(-bas[0], bas[1]), (bas[0], bas[1]), (haut[0], 1.72), (haut[0], haut[1]), (-haut[0], haut[1]), (-haut[0], 1.72)], "z", z - .012, z + .012)
    # Sel jusqu'en haut, sous une grille
    surface(m, "Neige" if "Neige" in C.MATERIAUX else "Laque", lambda u, v: ((u * 2 - 1) * .95, 1.9 + .13 * math.sin(math.pi * u) * math.sin(math.pi * v) + .012 * math.sin(u * 37) * math.sin(v * 53), z0 + .03 + (z1 - z0 - .06) * v), 30, 40, 0)
    for i in range(17): m.boite("NoirMetal", (0, 2.075, z0 + .1 + i * (z1 - z0 - .2) / 16), (1.92, .014, .012), 0)
    for i in range(9): m.boite("NoirMetal", (-.88 + i * .22, 2.085, (z0 + z1) / 2), (.012, .014, z1 - z0 - .06), 0)
    # Arrière : vis, goulotte, disque, échelle
    m.boite("NoirMetal", (0, .78, -2.5), (.5, .3, .34), .02); m.cyl("Alu", (0, .82, -2.7), .1, .1, "z", 32, biseau=.01); m.cyl("Inox" if "Inox" in C.MATERIAUX else "Alu", (0, .56, -2.78), .09, .3, "y", 28)
    m.cyl("Alu", (0, .38, -2.78), .27, .018, "y", 48, biseau=.004)
    for i in range(6): a = i * math.pi / 3; m.boite("Acier", (math.cos(a) * .16, .405, -2.78 + math.sin(a) * .16), (.03 + .17 * abs(math.cos(a)), .035, .03 + .17 * abs(math.sin(a))), .003)
    for x in (-.86, -.56): m.tuyau("Alu", [(x, .62, -2.46), (x, 2.1, -2.46), (x, 2.24, -2.3)], .016)
    for i in range(6): m.boite("Alu", (-.71, .7 + i * .25, -2.46), (.3, .022, .03), .004)
    m.boite("NoirMetal", (0, .58, -2.42), (1.9, .12, .1), .01)
    for s in (-1, 1): m.boite("FeuRouge", (s * .84, .58, -2.48), (.17, .09, .02), .008, 3); m.boite("Clignotant", (s * .66, .58, -2.48), (.12, .09, .02), .008, 3)
    # Panneau « flèche » lumineux
    m.boite("Noir", (.34, 1.66, -2.42), (.96, .74, .05), .03, 4)
    for x, y in [(-.3 + .1 * i, 0) for i in range(7)] + [(.3 - .1 * i, .1 * i) for i in range(1, 4)] + [(.3 - .1 * i, -.1 * i) for i in range(1, 4)]: m.cyl("Clignotant", (.34 - x, 1.66 + y, -2.452), .034, .02, "z", 20, biseau=.006)
    for i in range(8): x = -.92 + i * .262; m.boite("AutoBlanche" if i % 2 else "Rouge" if "Rouge" in C.MATERIAUX else "Corail", (x + .01, 1.18, -2.37), (.25, .13, .012), .002)


def deneigeuse(m):
    camion(m, "AutoOrange", False)
    lame(m); saleuse(m)
    # Rampe de toit : gyrophares et phares de travail
    m.boite("NoirMetal", (0, 2.4, 1.5), (1.66, .05, .12), .015, 3)
    for s in (-1, 1):
        m.boite("NoirMetal", (s * .7, 2.34, 1.5), (.05, .12, .08), .008); m.cyl("Noir", (s * .62, 2.45, 1.5), .085, .05, "y", 36, biseau=.01); m.cyl("Clignotant", (s * .62, 2.545, 1.5), .07, .14, "y", 36, biseau=.028)
        m.boite("Noir", (s * .28, 2.47, 1.56), (.24, .11, .08), .02, 3); m.boite("PhareFourgon", (s * .28, 2.47, 1.604), (.2, .075, .01), .012, 3)
        # Phares surélevés, au-dessus de la lame
        m.tuyau("NoirMetal", [(s * .62, .98, 2.6), (s * .66, 1.2, 2.72), (s * .66, 1.26, 2.72)], .018); m.boite("Noir", (s * .66, 1.33, 2.7), (.25, .16, .12), .03, 4); m.boite("PhareFourgon", (s * .66, 1.33, 2.764), (.2, .115, .01), .02, 3)
        # Bandes réfléchissantes et nom de la commune
        k = len(m.formes); m.texte("Puce", "VALCIME", (0, 0, 0), .15, "-z", .012)
        for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((s * 1.014, 1.08, 1.68))) @ Matrix.Rotation(math.pi / 2 * (1 if s > 0 else -1), 4, "Z"))
    # Chaînes sur les roues avant
    for s in (-1, 1):
        for i in range(14): a = i * math.pi / 7; m.boite("Acier", (s * .885, .38 + math.sin(a) * .384, 1.72 + math.cos(a) * .384), (.27, .02 + .02 * abs(math.cos(a)), .02 + .02 * abs(math.sin(a))), .004)


OBJETS = {"rue-deneigeuse": (deneigeuse, dict())}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({deneigeuse: (0.85, 1.0, 0.42)})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in OBJETS: C.photo(n)
