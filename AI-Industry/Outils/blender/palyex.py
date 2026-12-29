"""Le PC de la chaîne Palyex (0.22) : 30 exemplaires dans le monde. Torii, soleil rouge, mont enneigé, et le personnage de la chaîne.

    python palyex.py modeles [identifiant...]  -> Assets/AIIndustry/Art/Composants/*-palyex.fbx
    python palyex.py photos <dossier> [identifiant...]
"""
import math, random, sys
from pathlib import Path
import bpy
from mathutils import Matrix
import composants as C
import charms as K

F, pi = dict, math.pi
PINCEAU = Path(__file__).parent / "polices/KaushanScript-Regular.ttf"
C.MATERIAUX.update({"VioletLaque": ((106, 24, 172), .15, .12, 0), "VioletMetal": ((142, 52, 214), .8, .26, 0), "VioletNuit": ((38, 10, 66), .1, .3, 0), "VioletVif": ((132, 38, 212), 0, .5, 0), "VioletBrume": ((186, 104, 246), 0, .5, 0), "CablePalyex": ((136, 62, 236), 0, .55, 0),
                    "Torii": ((178, 34, 30), .05, .34, 0), "ToriiNoir": ((26, 18, 24), .1, .3, 0), "Soleil": ((226, 16, 24), 0, .35, 0), "Echarpe": ((112, 112, 120), 0, .9, 0), "ManteauNoir": ((34, 34, 40), 0, .85, 0), "ColRouge": ((206, 24, 34), 0, .6, 0), "Petale": ((255, 168, 214), 0, .5, 0)})


def feu(m, mat, x, y, z, t):
    """Le signe « feu » brodé sur la manche du personnage. Quatre coups de pinceau."""
    for q in ([(-.06, .5), (.07, .46), (.05, .05), (-.12, -.25), (-.42, -.5), (-.47, -.44), (-.2, -.18), (-.06, .08)], [(.03, .08), (.1, .06), (.22, -.2), (.52, -.44), (.44, -.52), (.14, -.3)],
              [(-.36, .22), (-.27, .24), (-.28, .0), (-.38, -.08), (-.42, .0)], [(.38, .28), (.45, .2), (.26, -.02), (.18, .02)]): m.decoupe(mat, [(z + u * t, y + v * t) for u, v in q], "x", x, x + .0008)


def torii(m, x, y0, h, mz, l, e):
    """Portique : deux montants un peu penchés, une traverse, un linteau relevé aux bouts."""
    for a in (-1, 1):
        m.decoupe("Torii", [(mz + a * l * .40 - e, y0), (mz + a * l * .40 + e, y0), (mz + a * l * .36 + e * .86, y0 + h * .93), (mz + a * l * .36 - e * .86, y0 + h * .93)], "x", x, x + .015)
        m.boite("ToriiNoir", (x + .008, y0 + .010, mz + a * l * .40), (.019, .020, e * 2.5), .003, 3)
    m.boite("Torii", (x + .0085, y0 + h * .76, mz), (.012, .015, l * .92), .0022, 3)
    for a in (-1, 1): m.boite("ToriiNoir", (x + .0085, y0 + h * .76, mz + a * l * .29), (.0145, .021, .006), .001)
    def arc(b, ep, large):
        n = 16; f = lambda t: b + .013 * abs(t) ** 2.6; g = [(mz + large * t, f(t)) for t in [-1 + 2 * i / n for i in range(n + 1)]]; return g + [(z, y + ep) for z, y in reversed(g)]
    m.decoupe("Torii", arc(y0 + h * .90, .014, l * .485), "x", x, x + .018); m.decoupe("ToriiNoir", arc(y0 + h * .90 + .0142, .009, l * .497), "x", x, x + .023)
    # l'affichette aux deux lames croisées, sous le linteau
    m.boite("ToriiNoir", (x + .0135, y0 + h * .835, mz), (.004, .044, .036), .001); m.boite("Papier", (x + .0160, y0 + h * .835, mz), (.0014, .040, .032), .0004)
    for a in (-1, 1): m.boite("Puce", (x + .0171, y0 + h * .835, mz), (.0010, .031, .0020), .0002, rot=Matrix.Rotation(a * .7, 3, "X")); m.boite("Torii", (x + .0175, y0 + h * .835 - .0100, mz + a * .0085), (.0012, .0115, .0030), .0003, rot=Matrix.Rotation(-a * .7, 3, "X"))


def pagode(m, mat, x, y, z, l, n):
    for i in range(n):
        k = l * (1 - i * .19); h = .017; b = y + i * h
        m.decoupe(mat, [(z - k * .30, b), (z + k * .30, b), (z + k * .30, b + h * .6), (z - k * .30, b + h * .6)], "x", x, x + .0016)
        m.decoupe(mat, [(z - k * .56, b + h * .66), (z - k * .34, b + h * .60), (z + k * .34, b + h * .60), (z + k * .56, b + h * .66), (z + k * .30, b + h * 1.04), (z - k * .30, b + h * 1.04)], "x", x, x + .0032)
    m.decoupe(mat, [(z - .0012, y + n * .017), (z + .0012, y + n * .017), (z, y + n * .017 + .020)], "x", x, x + .0016)


def personnage(m, x, y, z, s, face="x"):
    """Le personnage de la chaîne en buste : tête ronde et blanche, écharpe, col rouge, sabre dans le dos. Tourné vers +X, ou vers -Z pour le charm."""
    o = len(m.formes); B = lambda mat, c, r, rot=None, coupe=None: K.boule(m, mat, tuple(v * s for v in c), tuple(v * s for v in r), rot, 40, coupe)
    # dessiné face à -Z autour de l'origine, une unité = un rayon de tête
    c = K.tour(m, "ManteauNoir", (0, 0, 0), [(.30 * s, -.95 * s), (.74 * s, -1.06 * s), (.93 * s, -1.30 * s), (.98 * s, -1.75 * s), (1.10 * s, -2.45 * s), (1.16 * s, -2.62 * s), (1.10 * s, -2.68 * s), (0, -2.68 * s)], 48); c.data.transform(Matrix.Scale(.80, 4, (0, 1, 0)))
    B("ColRouge", (0, -1.04, .04), (.90, .30, .80), Matrix.Rotation(.16, 3, "X")); c = K.tour(m, "Cuir", (0, 0, 0), [(1.00 * s, -1.80 * s), (1.045 * s, -1.82 * s), (1.07 * s, -1.98 * s), (1.03 * s, -2.0 * s)], 48); c.data.transform(Matrix.Scale(.80, 4, (0, 1, 0))); m.boite("Or", (0, -1.90 * s, -.845 * s), (.26 * s, .20 * s, .06 * s), .02 * s)
    for a in (-1, 1): B("ManteauNoir", (a * .99, -1.74, -.10), (.27, .66, .34), Matrix.Rotation(-a * .20, 3, "Y")); B("ToriiNoir", (a * 1.10, -2.34, -.14), (.18, .18, .20)); B("ToriiNoir", (a * .42, -2.70, -.16), (.34, .16, .48))
    for i, (h, r) in enumerate(((-.98, .92), (-.76, .98), (-.60, .90))): K.tore(m, "Echarpe", (0, h * s, -.03 * s), r * .72 * s, .27 * s, "y", 40, 14)
    B("Echarpe", (.40, -1.30, -.80), (.20, .50, .11), Matrix.Rotation(-.14, 3, "Y")); B("VinyleBlanc", (0, .12, 0), (1.0, .98, .96))
    for a in (-1, 1): B("VinyleNoir", (a * .33 - .10, .16, -.905), (.145, .25, .07), Matrix.Rotation(.12, 3, "Y"))
    m.tuyau("VinyleNoir", [(-.30 * s, -.30 * s, -.90 * s), (-.08 * s, -.27 * s, -.945 * s), (.14 * s, -.31 * s, -.925 * s)], .032 * s)
    # sabre : poignée tressée, garde dorée, fourreau
    q = Matrix.Rotation(.62, 4, "Y"); d = len(m.formes)
    m.cyl("ToriiNoir", (0, .95 * s, 0), .115 * s, 1.15 * s, "y", 20, biseau=.03 * s); m.cyl("Or", (0, .34 * s, 0), .25 * s, .07 * s, "y", 28, biseau=.02 * s); m.cyl("NoirMetal", (0, -1.45 * s, 0), .125 * s, 3.4 * s, "y", 20, biseau=.03 * s)
    for i in range(6): m.boite("ColRouge", (0, (.52 + i * .17) * s, 0), (.235 * s, .045 * s, .235 * s), .01 * s, rot=Matrix.Rotation(.3 if i % 2 else -.3, 3, "Y"))
    for f in m.formes[d:]: f.data.transform(Matrix.Translation((.74 * s, .32 * s, .02 * s)) @ q)
    r = Matrix.Rotation(pi / 2, 4, "Z") if face == "x" else Matrix.Identity(4)
    for f in m.formes[o:]: f.data.transform(Matrix.Translation((x, z, y)) @ r)


def facade(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    g = random.Random(30); b0, b1 = mz - pz / 2 + .008, mz + pz / 2 - .008; m.boite("VioletVif", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016)
    # ciel : traînées de pinceau, soleil rouge, mont enneigé
    for i in range(9):
        y = hy * (.50 + .050 * i); u = g.uniform(-.2, .3); w = pz * g.uniform(.45, .8); c = mz + u * pz * .4; p = [(max(b0, min(b1, c - w / 2 + w * k / 14)), y + .010 * math.sin(k * .45 + i)) for k in range(15)]
        m.decoupe(("VioletBrume", "VioletNuit", "VioletLaque")[i % 3], p + [(q, v + .0125 * math.sin(pi * k / 14) + .0004) for k, (q, v) in reversed(list(enumerate(p)))], "x", xf + .001, xf + .0016 + .0002 * (i % 3))
    cy = hy * .60; m.cyl("Soleil", (xf + .0026, cy, mz), .056, .0024, "x", 96, biseau=.0006); m.anneau("LedViolette", (xf + .0026, cy, mz), .0600, .0616, .0016, "x", 96)
    som, bas, dem = hy * .555, hy * .06, pz * .49; flanc = lambda t, a: (mz + a * (.012 + (dem - .012) * t ** 1.5), som + (bas - som) * t)
    m.decoupe("Echarpe", [flanc(k / 12, -1) for k in range(12, -1, -1)] + [flanc(k / 12, 1) for k in range(13)], "x", xf + .0044, xf + .0058)
    creux = [.40, .27, .45, .30, .50, .31, .42, .28, .40]; m.decoupe("Neige", [flanc(k / 20, -1) for k in range(8, -1, -1)] + [flanc(k / 20, 1) for k in range(9)] + [(mz + flanc(.40, 1)[0] * 0 + (flanc(.40, 1)[0] - mz) * (1 - 2 * (k + 1) / 10), som + (bas - som) * c) for k, c in enumerate(creux)], "x", xf + .0056, xf + .0068)
    m.montagnes("VioletNuit", b0, b1, .01, hy * .16, hy * .33, "x", xf + .0066, xf + .0084, 8, None, 11)
    pagode(m, "VioletNuit", xf + .0066, hy * .255, mz - pz * .30, .062, 4)
    torii(m, xf + .0085, .030, hy - .044, mz, pz - .012, .0092)
    # sol, lanternes, personnage
    m.boite("VioletLaque", (xf + .0255, .020, mz), (.058, .030, pz - .006), .004, 3); m.boite("LedViolette", (xf + .0549, .0335, mz), (.0014, .0014, pz - .02), .0003)
    m.texte("Etiquette", "Palyex", (xf + .0547, .0185, mz), .030, "x", .0005, PINCEAU)
    for a in (-1, 1):
        z = mz + a * pz * .245; m.cyl("ToriiNoir", (xf + .016, hy * .705, z), .0006, .030, "y", 8); m.cyl("LedRouge", (xf + .016, hy * .655, z), .0092, .021, "y", 28, biseau=.004); [m.cyl("ToriiNoir", (xf + .016, hy * .655 + b * .0115, z), .0066, .003, "y", 24) for b in (-1, 1)]
    personnage(m, xf + .0245, .036 + 2.80 * .0345, mz + pz * .01, .0345)
    m.boite("Papier", (xf + .0330, .0610, mz - pz * .315), (.0040, .046, .028), .0010); m.boite("ToriiNoir", (xf + .0330, .0610, mz - pz * .315), (.0030, .049, .031), .0010); feu(m, "ColRouge", xf + .0348, .0610, mz - pz * .315, .024)
    for i in range(26):   # pétales au vent
        y, z, t, r = hy * g.uniform(.16, .93), g.uniform(b0 + .008, b1 - .008), g.uniform(0, pi), g.uniform(.0030, .0052); f = [(math.cos(k * pi / 6) * r, math.sin(k * pi / 6) * r * .52) for k in range(12)]
        m.decoupe("Petale", [(z + u * math.cos(t) - v * math.sin(t), y + u * math.sin(t) + v * math.cos(t)) for u, v in f], "x", xf + .0032, xf + .0046 + .004 * (i % 3))
    # les indices : deux yeux rouges dans la forêt, un cube de terre et d'herbe, une manette, le numéro de l'ami
    for a in (-1, 1): m.boite("LedRouge", (xf + .0088, hy * .222, mz + pz * .335 + a * .0036), (.0008, .0016, .0036), .0002, rot=Matrix.Rotation(-a * .4, 3, "X"))
    for r in range(4):
        for k in range(4): m.boite(("Vert" if r > 1 or (r == 1 and k in (0, 2)) else "Meleze"), (xf + .0400, .0385 + r * .0042, mz + pz * .31 + (k - 1.5) * .0042), (.0150 + .0004 * ((r + k) % 2), .0042, .0042), 0)
    m.texte("LedRouge", "35120", (xf + .0547, .0095, b1 - .016), .0060, "x", .0003)
    # crête du boîtier : le toit du portique continue sur le dessus
    for a in (-1, 1):
        z = mz + a * (pz / 2 - .008); m.decoupe("ToriiNoir", [(.004, hy), (lx * .97, hy), (lx * .97 + .028, hy + .020), (lx * .90, hy + .0125), (.060, hy + .0125), (-.012, hy + .020)], "z", z - .007, z + .007); m.boite("LedViolette", (lx * .48, hy + .0132, z), (lx * .74, .0012, .003), .0003)
        m.boite("VioletMetal", ((lx + av) / 2, .006, mz + a * (pz / 2 + .003)), (lx + av - .03, .018, .010), .004, 3); m.boite("LedViolette", ((lx + av) / 2, -.0045, mz + a * (pz / 2 + .003)), (lx + av - .06, .002, .004), .0004)


def vitre(m, lx, hy, z1):
    """Le nom au pinceau en bas de la vitre, des pétales et la mention de la série."""
    p = m.panneau; g = random.Random(7); m.texte("LedBlanche", "Palyex", (lx * .5, .062, z1 - .0050), .088, "-z", .0005, PINCEAU); p.append(m.formes.pop())
    m.decoupe("LedViolette", [(lx * .5 + u, .0265 + .0040 * math.sin((u + .11) * 14) + e) for u, e in [(-.11 + .22 * i / 16, 0) for i in range(17)] + [(.11 - .22 * i / 16, .0032 * math.sin(pi * i / 16)) for i in range(17)]], "z", z1 - .0055, z1 - .0050); p.append(m.formes.pop())
    m.texte("LedBlanche", "série limitée à 30 exemplaires", (lx * .5, .0150, z1 - .0050), .0105, "-z", .0003); p.append(m.formes.pop())
    for i in range(14):
        a = i / 13; x, y, t, r = lx * (.06 + .88 * a), hy * (.94 - .10 * a) - g.uniform(0, .035), g.uniform(0, pi), g.uniform(.004, .007); q = [(math.cos(k * pi / 6) * r, math.sin(k * pi / 6) * r * .5) for k in range(12)]
        m.decoupe("Petale", [(x + u * math.cos(t) - v * math.sin(t), y + u * math.sin(t) + v * math.cos(t)) for u, v in q], "z", z1 - .0053, z1 - .0048); p.append(m.formes.pop())


def charm(m):
    K.chaine(m, "Or"); personnage(m, 0, K.HAUT - .0125, 0, .0122, "-z")


C.FACADES["palyex"] = facade; C.VITRES["palyex"] = vitre
PIECES = {
    "boitier-palyex": (C.boitier, F(lx=.45, hy=.48, corps="VioletLaque", cadre="VioletLaque", facade="palyex", fin="VioletMetal", pale="VioletMetal", led="LedViolette")),
    "alimentation-palyex": (C.alimentation, F(watts=3500, coque="VioletLaque", acc="Torii", prises=6, fond="Laque", encre="Etiquette")),
    "carte-mere-palyex": (C.carte_mere, F(grand=True, pcb="CircuitViolet", acc="VioletMetal", gamme=3, nom="PALYEX", led="LedViolette")),
    "processeur-palyex": (C.processeur, F(nom="PALYEX", support="C6", ligne="VioletLaque", large=True)),
    "watercooling-palyex": (C.watercooling, F(corps="VioletLaque", tuyaux="CablePalyex", pale="VioletMetal", led="LedRouge", acc="VioletMetal", ecran="30°")),
    "memoire-palyex": (C.memoire, F(n=2, h=.05, coque="VioletMetal", acc="Torii", eclaire=True, pas=.019, pcb="CircuitViolet", led="LedRouge")),
    "stockage-palyex": (C.stockage, F(go=64000, radiateur="VioletMetal", acc="Torii")),
    "graphique-palyex": (C.carte_graphique, F(nom="PALYEX", L=.335, ep=.064, P=.134, n=3, coque="VioletLaque", acc="Torii", rang=2, pcb="CircuitViolet", led="LedViolette", style="facettes")),
    "cables-palyex": (C.cables, F(couleur="CablePalyex")), "cordon-palyex": (C.cordon, F(metres=12, couleur="CablePalyex")), "reseau-palyex": (C.reseau, F(metres=20, couleur="CablePalyex")),
    "charm-palyex": (charm, F()),
}
C.COMPOSANTS.update(PIECES); C.VUES["boitier-palyex"] = (1.0, -.9, .26); C.VUES[charm] = (.30, -1.0, .10)

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or PIECES: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = Path(sys.argv[2])
        for n in sys.argv[3:] or PIECES: C.photo(n)
