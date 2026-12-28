"""Mobilier de l'animalerie Patte Douce. Même repère que composants.py ; chaque meuble montre sa face -Z.

    python animalerie.py modeles [identifiant...]
"""
import math, random, sys
import composants as C  # charge Blender
from mathutils import Matrix
from animaux import oval
from mobilier import surface

F = dict
C.MATERIAUX.update({"Sarcelle": ((24, 104, 100), 0.0, 0.42, 0), "Miel": ((242, 174, 52), 0.0, 0.5, 0), "Paille": ((222, 188, 104), 0.0, 0.9, 0), "Corde": ((196, 168, 122), 0.0, 0.92, 0),
                    "Coussin": ((236, 222, 198), 0.0, 0.95, 0), "Moquette": ((92, 132, 124), 0.0, 0.96, 0), "Eau": ((120, 200, 206), 0.0, 0.05, 0.25)})


def patte(m, mat, c, t, e=.03):
    """Empreinte de patte, posée face à -Z."""
    x, y, z = c; oval(m, mat, (x, y - t * .16, z), (t * .34, t * .28, e), 28, 16)
    for a, d in ((-52, .48), (-18, .56), (18, .56), (52, .48)): oval(m, mat, (x + math.sin(math.radians(a)) * t * d, y + math.cos(math.radians(a)) * t * d - t * .04, z), (t * .125, t * .165, e), 20, 12)


def corde(m, x, z, y0, y1, r):
    """Poteau enroulé de sisal, tour après tour."""
    h = y1 - y0; tours = int(h / .019)
    surface(m, "Corde", lambda u, v: (lambda a, q: (x + math.cos(a) * q, y0 + v * h, z + math.sin(a) * q))(u * 2 * math.pi, r + .0045 * abs(math.sin(math.pi * (v * tours + u)))), 18, tours * 4, 0, True)


def gamelle(m, x, z, y=0, contenu="Eau", r=.085):
    m.cyl("Sarcelle", (x, y + .025, z), r, .05, "y", 36, r2=r * .82, biseau=.006); m.anneau("Alu", (x, y + .052, z), r * .74, r * .86, .008, "y", 36); m.cyl(contenu, (x, y + .051, z), r * .74, .004, "y", 32)
    if contenu != "Eau":
        g = random.Random(int(x * 91 + 7))
        for _ in range(26): a, d = g.uniform(0, 6.28), g.uniform(0, r * .6); m.cyl(contenu, (x + math.cos(a) * d, y + .058 + g.uniform(0, .01), z + math.sin(a) * d), .009, .007, "y", 10, biseau=.002)


def enclos(m, lx=1.7, lz=1.2, teinte="Sarcelle", graine=1):
    """Petit parc en bois : barreaux tournés, main courante, litière de paille."""
    g = random.Random(graine); h = .46; m.boite("Chene", (0, .03, 0), (lx, .06, lz), .012, 3); m.boite("Paille", (0, .065, 0), (lx - .08, .02, lz - .08), .006)
    for _ in range(230):
        x, z, a = g.uniform(-lx / 2 + .1, lx / 2 - .1), g.uniform(-lz / 2 + .1, lz / 2 - .1), g.uniform(0, 3.14); l = g.uniform(.03, .07)
        m.boite("Paille", (x, .081 + g.uniform(0, .009), z), (l * 2, .0028, .005), 0, rot=Matrix.Rotation(a, 3, "Z") @ Matrix.Rotation(g.uniform(-.12, .12), 3, "Y"))
    for sx in (-1, 1):
        for sz in (-1, 1): m.boite("Chene", (sx * (lx / 2 - .03), h / 2 + .03, sz * (lz / 2 - .03)), (.06, h + .06, .06), .01, 3); oval(m, teinte, (sx * (lx / 2 - .03), h + .085, sz * (lz / 2 - .03)), (.035, .035, .035), 22, 14)
    for sz in (-1, 1):
        for y in (.13, h): m.boite("Chene", (0, y, sz * (lz / 2 - .03)), (lx - .1, .036, .03), .008, 3)
        n = int(lx / .105); [m.cyl("BoisClair", (-lx / 2 + .06 + (i + .5) * (lx - .12) / n, .295, sz * (lz / 2 - .03)), .0095, .32, "y", 14) for i in range(n)]
    for sx in (-1, 1):
        for y in (.13, h): m.boite("Chene", (sx * (lx / 2 - .03), y, 0), (.03, .036, lz - .1), .008, 3)
        n = int(lz / .105); [m.cyl("BoisClair", (sx * (lx / 2 - .03), .295, -lz / 2 + .06 + (i + .5) * (lz - .12) / n), .0095, .32, "y", 14) for i in range(n)]
    m.boite(teinte, (0, .3, -lz / 2 + .006), (.34, .15, .018), .018, 4); patte(m, "Coussin", (0, .3, -lz / 2 - .004), .1, .006)
    gamelle(m, lx / 2 - .2, lz / 2 - .2, .075); gamelle(m, lx / 2 - .42, lz / 2 - .19, .075, "Cuir")


def arbre(m):
    """Arbre à chat : trois plateaux, une cabane, une balle qui pend."""
    m.boite("Moquette", (0, .03, 0), (.86, .06, .62), .02, 4)
    for x, z, y0, y1 in ((-.32, .18, .06, 1.55), (.3, .18, .06, .5), (.3, .18, .9, 1.12), (-.3, -.18, .06, .5)): corde(m, x, z, y0, y1, .045)
    m.boite("Moquette", (.16, .7, .04), (.5, .4, .46), .03, 4); m.cyl("Noir", (.16, .7, -.188), .125, .012, "z", 44); m.anneau("Coussin", (.16, .7, -.196), .122, .145, .014, "z", 44)
    m.boite("Moquette", (-.3, .52, -.06), (.34, .045, .4), .02, 4); m.boite("Moquette", (.26, 1.14, .08), (.44, .045, .42), .02, 4)
    m.cyl("Moquette", (-.32, 1.58, .16), .23, .05, "y", 48, biseau=.02); m.anneau("Coussin", (-.32, 1.63, .16), .17, .235, .07, "y", 48); oval(m, "Coussin", (-.32, 1.61, .16), (.18, .035, .18), 36, 14)
    m.tuyau("Corde", [(.42, 1.12, -.1), (.42, 1.0, -.11), (.425, .9, -.1)], .003); oval(m, "Miel", (.425, .865, -.1), (.036, .036, .036), 24, 16)


def aquarium(m):
    """Grand bac planté sur son meuble."""
    lx, lz, h = 1.3, .48, .56; y = .78
    m.boite("Sarcelle", (0, .38, 0), (lx, .72, lz), .012, 3); m.boite("Chene", (0, y - .02, 0), (lx + .06, .04, lz + .06), .01, 3); m.boite("Noir", (0, .02, .01), (lx - .06, .04, lz - .06), .004)
    for s in (-1, 1): m.boite("Sarcelle", (s * lx / 4, .4, -lz / 2 - .008), (lx / 2 - .03, .62, .018), .008, 3); m.cyl("Or", (s * .05, .46, -lz / 2 - .03), .011, .03, "z", 18, biseau=.003)
    for s in (-1, 1): m.boite("Verre", (0, y + h / 2, s * lz / 2), (lx, h, .008), 0); m.boite("Verre", (s * lx / 2, y + h / 2, 0), (.008, h, lz), 0)
    m.boite("Nuit", (0, y + h / 2, lz / 2 - .01), (lx - .02, h - .02, .004), 0); m.boite("Noir", (0, y + h + .035, 0), (lx + .02, .07, lz + .02), .012, 3); m.boite("LedBlanche", (0, y + h - .002, 0), (lx - .2, .006, .12), 0)
    g = random.Random(5); m.boite("Graviers", (0, y + .035, 0), (lx - .02, .07, lz - .02), .01)
    for _ in range(90): r = g.uniform(.008, .02); oval(m, g.choice(("Gris", "Etiquette", "Beige", "BeigeFonce")), (g.uniform(-.6, .6), y + .072, g.uniform(-.2, .2)), (r, r * .6, r * .8), 9, 6)
    for x, z, r in ((-.42, .06, .13), (-.3, -.02, .08), (.36, .08, .11)): oval(m, "Fonte", (x, y + .07 + r * .5, z), (r, r * .85, r * .7), 14, 9)
    for _ in range(26):
        x, z, t, p = g.uniform(-.58, .58), g.uniform(-.1, .17), g.uniform(.16, .42), g.uniform(0, 6)
        m.tuyau(g.choice(("Feuille", "FeuilleClaire", "Vert")), [(x + math.sin(p + k * 1.1) * .018 * k, y + .06 + t * k / 5, z + math.cos(p + k) * .008 * k) for k in range(6)], .0065)
    for _ in range(30): oval(m, "Etiquette", (.18 + g.uniform(-.02, .02), y + g.uniform(.1, h - .06), .05 + g.uniform(-.02, .02)), (g.uniform(.003, .007),) * 3, 8, 6)
    for x, yy, t, c in ((-.1, .33, 1, "Corail"), (.02, .27, .8, "Corail"), (.44, .4, 1.1, "Miel"), (-.5, .42, .9, "Bleu"), (.28, .2, .8, "Miel")):
        s = 1 if x < .2 else -1; oval(m, c, (x, y + yy, -.08), (.04 * t, .022 * t, .012 * t), 20, 12); oval(m, c, (x - s * .046 * t, y + yy, -.08), (.014 * t, .024 * t, .004 * t), 12, 8); oval(m, "Noir", (x + s * .024 * t, y + yy + .005, -.09), (.004, .004, .003), 8, 6)


def perchoir(m):
    m.cyl("Chene", (0, .025, 0), .26, .05, "y", 48, biseau=.012); m.cyl("Paille", (0, .053, 0), .225, .008, "y", 40)
    m.tuyau("Ecorce", [(0, .04, 0), (.012, .5, .01), (-.01, .95, 0), (.01, 1.22, 0)], .028)
    m.tuyau("Ecorce", [(-.44, 1.27, .02), (-.2, 1.2, 0), (.05, 1.21, 0), (.3, 1.25, 0), (.46, 1.34, -.02)], .021); m.tuyau("Ecorce", [(0, .8, 0), (.14, .9, -.03), (.27, .93, -.06)], .015)
    for x, y in ((-.4, 1.3), (.42, 1.37)): m.cyl("Sarcelle", (x, y, 0), .055, .05, "y", 28, r2=.045, biseau=.006); m.cyl("Miel", (x, y + .024, 0), .045, .006, "y", 24)


def rayon(m, graine=1):
    """Étagère : sacs de croquettes, boîtes, jouets."""
    g = random.Random(graine)
    for y in (.1, .62, 1.1, 1.55, 1.95): m.boite("Chene", (0, y, 0), (1.5, .035, .4), .007)
    for s in (-1, 1): m.boite("Sarcelle", (s * .755, 1.0, 0), (.035, 2.0, .42), .008, 3)
    m.boite("Sarcelle", (0, 1.02, .205), (1.5, 1.9, .012), .002)
    def sac(x, y, l, h, c, b):
        surface(m, c, lambda u, v: (lambda a, k: (x + abs(math.cos(a)) ** .6 * math.copysign(1, math.cos(a)) * l / 2 * k, y + v * h, abs(math.sin(a)) ** .6 * math.copysign(1, math.sin(a)) * .085 * (1 - .82 * v ** 5) * k))(u * 2 * math.pi, 1 + .05 * math.sin(v * math.pi)), 40, 14, 0, True)
        m.boite(b, (x, y + h * .97, 0), (l * .96, h * .06, .02), .004); m.boite("Etiquette", (x, y + h * .45, -.089), (l * .62, h * .36, .004), .002); patte(m, b, (x, y + h * .46, -.092), l * .24, .003)
    for i in range(4): sac(-.55 + i * .365, .118, .32, .42, ("Miel", "Sarcelle", "Corail", "Nuit")[(i + graine) % 4], ("Sarcelle", "Miel", "Coussin", "Miel")[(i + graine) % 4])
    for i in range(6): sac(-.6 + i * .24, .638, .2, .3, ("Corail", "Coussin", "Sarcelle", "Violet")[(i * 3 + graine) % 4], ("Miel", "Corail", "Coussin", "Miel")[(i * 3 + graine) % 4])
    for i in range(10):
        for j in range(3 if i % 4 else 2): x, y = -.64 + i * .142, 1.118 + j * .092; m.cyl("Alu", (x, y + .045, -.06), .058, .088, "y", 28, biseau=.004); m.cyl(("Corail", "Miel", "Vert", "Bleu")[(i // 3 + graine) % 4], (x, y + .045, -.06), .0592, .064, "y", 28)
    for i in range(7): r = g.uniform(.05, .075); oval(m, ("Corail", "Miel", "Bleu", "Vert", "Rose")[i % 5], (-.6 + i * .2, 1.568 + r, -.03), (r, r, r), 26, 18)


def panier(m, teinte="Sarcelle"):
    surface(m, "Corde", lambda u, v: (lambda a, r: (math.cos(a) * r, v * .2, math.sin(a) * r * .8))(u * 2 * math.pi, .28 + .06 * v + .007 * math.sin(u * 2 * math.pi * 26 + int(v * 9) * math.pi)), 160, 12, 0, True)
    m.tuyau("Corde", [(math.cos(i / 40 * 2 * math.pi) * .345, .205, math.sin(i / 40 * 2 * math.pi) * .277) for i in range(41)], .016); oval(m, teinte, (0, .13, 0), (.3, .07, .24), 40, 18); oval(m, "Coussin", (.1, .2, .05), (.12, .04, .09), 28, 14)


def niche(m):
    m.boite("Planches", (0, .32, .02), (.72, .56, .8), .01); m.boite("Noir", (0, .27, -.382), (.3, .36, .008), .002); m.cyl("Noir", (0, .45, -.382), .15, .008, "z", 40); m.boite("Chene", (0, .02, 0), (.8, .04, .92), .008)
    for s in (-1, 1): m.boite("Sarcelle", (s * .235, .74, 0), (.62, .035, .98), .01, 3, rot=Matrix.Rotation(math.radians(s * 40), 3, "Y")); m.boite("Coussin", (s * .168, .255, -.39), (.034, .4, .03), .008)
    surface(m, "Planches", lambda u, v: ((u - .5) * .72 * (1 - v), .6 + v * .3, -.38), 8, 6); surface(m, "Planches", lambda u, v: ((.5 - u) * .72 * (1 - v), .6 + v * .3, .42), 8, 6); m.tuyau("Coussin", [(math.cos(i * math.pi / 14) * .168, .45 + math.sin(i * math.pi / 14) * .168, -.39) for i in range(15)], .017); patte(m, "Miel", (0, .72, -.392), .1, .008)


def bac(m):
    m.boite("Chene", (0, .2, 0), (.62, .36, .46), .014, 3); m.boite("Noir", (0, .37, 0), (.55, .03, .39), .002); patte(m, "Sarcelle", (0, .2, -.234), .2, .006); g = random.Random(3)
    for i in range(26): r = g.uniform(.045, .07); oval(m, ("Corail", "Miel", "Bleu", "Vert", "Rose", "Coussin")[i % 6], (g.uniform(-.21, .21), .4 + g.uniform(-.02, .05), g.uniform(-.13, .13)), (r, r, r), 22, 14)


def comptoir(m):
    m.boite("Sarcelle", (0, .5, 0), (2.0, .96, .6), .02, 4); m.boite("Chene", (0, 1.0, 0), (2.1, .05, .7), .014, 3); m.boite("Noir", (0, .03, .02), (1.94, .06, .56), .004)
    for i in range(5): patte(m, "Coussin", (-.72 + i * .36, .5 + (.1 if i % 2 else -.08), -.302), .17, .006)
    m.boite("Noir", (-.55, 1.04, .02), (.24, .02, .18), .008); m.boite("NoirMetal", (-.55, 1.16, .04), (.36, .24, .022), .01, 3); m.boite("Led", (-.55, 1.16, .053), (.32, .2, .002), .001); gamelle(m, .62, -.05, 1.025, "Miel", .1)
    m.cyl("Verre", (.25, 1.12, 0), .08, .19, "y", 32); m.cyl("Sarcelle", (.25, 1.225, 0), .084, .025, "y", 32, biseau=.005); [m.cyl("Cuir", (.25 + math.cos(i * 2.4) * .04, 1.04 + i * .009, math.sin(i * 2.4) * .04), .022, .012, "y", 16) for i in range(14)]


def socle(m): m.cyl("Chene", (0, .06, 0), .5, .12, "y", 64, biseau=.014); m.cyl("Sarcelle", (0, .135, 0), .46, .035, "y", 64, biseau=.016); m.anneau("LedAmbre", (0, .015, 0), .48, .504, .01, "y", 64)


def empreintes(m):
    """Traces de pas peintes au sol, de l'entrée vers le podium. Longueur 5 m, le long de +Z."""
    for i in range(11):
        x, z, t = (.13 if i % 2 else -.13), i * .46, .17; oval(m, "Sarcelle", (x, 0, z), (t * .34, .0015, t * .28), 28, 6)
        for a, d in ((-52, .48), (-18, .56), (18, .56), (52, .48)): oval(m, "Sarcelle", (x + math.sin(math.radians(a)) * t * d, 0, z + math.cos(math.radians(a)) * t * d + t * .12), (t * .125, .0015, t * .165), 18, 6)


def enseigne(m):
    m.boite("Sarcelle", (0, 0, .03), (5.0, .86, .06), .05, 5); m.texte("Lanterne", "Patte Douce", (.32, .02, -.004), .62, relief=.02); patte(m, "Miel", (-2.02, .0, -.01), .5, .03)


OBJETS = {"animalerie-" + n: v for n, v in {"enclos-1": (enclos, F()), "enclos-2": (enclos, F(teinte="Miel", graine=2)), "enclos-3": (enclos, F(lx=2.6, lz=1.7, graine=3)), "arbre": (arbre, F()), "aquarium": (aquarium, F()), "perchoir": (perchoir, F()),
    "rayon-1": (rayon, F()), "rayon-2": (rayon, F(graine=2)), "panier-1": (panier, F()), "panier-2": (panier, F(teinte="Miel")), "niche": (niche, F()), "bac": (bac, F()), "comptoir": (comptoir, F()), "socle": (socle, F()), "empreintes": (empreintes, F()), "enseigne": (enseigne, F())}.items()}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.55, -1.0, .45) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    noms = sys.argv[2:] or list(OBJETS)
    if sys.argv[1] == "modeles":
        for n in noms: C.exporter(n)
        C.ecrire_materiaux()
    else:
        noms = sys.argv[3:] or list(OBJETS); C.PHOTOS = C.Path(sys.argv[2])
        for n in noms: C.photo(n)
