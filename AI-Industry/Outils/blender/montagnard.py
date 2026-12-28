"""Meubles des logements de montagne, fabriqués avec Blender. Même repère que mobilier.py : face avant vers -Z, posés à y = 0.

    python montagnard.py modeles [identifiant...]          -> Assets/AIIndustry/Art/Composants/deco-*.fbx et materiaux.json
    python montagnard.py apercu <dossier> [identifiant...]
"""
import math, random, sys
import bpy  # noqa: F401  (avant mathutils)
from mathutils import Matrix, Vector, noise
import composants as C
import alpages  # noqa: F401  (déclare les bois de la montagne)
from mobilier import coussin, surface, tourner

F = dict
C.MATERIAUX.update({"LaineRouge": ((150, 48, 44), 0, .95, 0), "LaineCreme": ((226, 214, 194), 0, .95, 0), "LaineBleue": ((52, 74, 104), 0, .95, 0), "CuirCognac": ((126, 70, 38), 0, .46, 0)})


def incline(x, z): return Matrix.Rotation(-x, 3, "X") @ Matrix.Rotation(z, 3, "Z")


def pied(m, x, z, h, r=.04): m.cyl("BoisVieux", (x, h / 2, z), r * .75, h, "y", 18, r2=r, biseau=.004)


def assise(m, mat, c, l, h, p, rayon=.05):
    """Coussin d'assise : boîte aux arêtes rondes, dessus légèrement bombé."""
    e = lambda t, n: math.copysign(abs(t) ** n, t)
    def f(u, v):
        a, b = u * 2 * math.pi, (v - .5) * math.pi; x, y, z = e(math.cos(a), .28) * e(math.cos(b), .42), e(math.sin(b), .42), e(math.sin(a), .28) * e(math.cos(b), .42)
        return c[0] + x * l / 2, c[1] + y * h / 2 + (max(0, y) * .022 * (1 - x * x) * (1 - z * z)) + .004 * noise.noise(Vector((x * 5, y * 3, z * 5))), c[2] + z * p / 2
    surface(m, mat, f, 72, 28, 0, True)


def franges(m, mat, x0, x1, y, z, n=30):
    for i in range(n): x = x0 + (x1 - x0) * i / (n - 1); m.tuyau(mat, [(x, y, z), (x + .003 * math.sin(i * 3), y - .025, z - .004), (x, y - .05, z)], .0022)


def banquette(m):
    """Banquette de bois massif, coussins de laine et plaid à franges."""
    l = 1.75
    for s in (-1, 1):
        for z in (-.36, .36): pied(m, s * (l / 2 - .06), z, .16, .045)
        m.boite("BoisMiel", (s * (l / 2 - .035), .38, 0), (.07, .46, .82), .02); m.boite("BoisVieux", (s * (l / 2 - .035), .63, 0), (.11, .05, .88), .018)
    m.boite("BoisMiel", (0, .22, -.36), (l - .1, .13, .06), .012); m.boite("BoisMiel", (0, .22, .36), (l - .1, .13, .06), .012); m.boite("BoisMiel", (0, .2, 0), (l - .12, .03, .7), .004); m.boite("BoisVieux", (0, .86, .4), (l, .09, .06), .02)
    for i in range(6): m.boite("BoisMiel", (-l / 2 + .2 + i * (l - .4) / 5, .55, .4), (.13, .56, .025), .008)
    for s in (-1, 1): assise(m, "LaineCreme", (s * .39, .36, -.02), .77, .17, .74); dos = s * .39; assise(m, "LaineCreme", (dos, .62, .27), .75, .42, .17)
    coussin(m, "LaineRouge", (-.58, .60, .1), .40, .15, .36, .005, 3, incline(.9, .15)); coussin(m, "LaineBleue", (.56, .60, .1), .40, .15, .36, .005, 5, incline(.9, -.12))
    # Plaid jeté sur l'accoudoir et l'assise
    prof = [(.905, .30), (.90, .50), (.885, .655), (.84, .672), (.79, .655), (.765, .50), (.74, .462), (.6, .458), (.46, .455)]
    def plaid(u, v):
        t = u * (len(prof) - 1); i = min(int(t), len(prof) - 2); k = t - i; x = prof[i][0] * (1 - k) + prof[i + 1][0] * k; y = prof[i][1] * (1 - k) + prof[i + 1][1] * k; return x + .004, y + .008 + .006 * noise.noise(Vector((u * 9, v * 4, 2))), -.30 + v * .5
    surface(m, "LaineRouge", plaid, 40, 16, .008)


def fauteuil(m):
    """Fauteuil club en cuir cognac, bras ronds et clous de laiton."""
    for x in (-.32, .32):
        for z in (-.3, .3): pied(m, x, z, .12, .035)
    assise(m, "CuirCognac", (0, .24, .02), .8, .26, .78); assise(m, "CuirCognac", (0, .41, -.05), .54, .17, .62); assise(m, "CuirCognac", (0, .66, .30), .62, .6, .2)
    for s in (-1, 1): assise(m, "CuirCognac", (s * .37, .42, -.02), .2, .46, .78); m.cyl("CuirCognac", (s * .37, .615, -.03), .105, .76, "z", 36, biseau=.03); m.anneau("Bronze", (s * .37, .615, -.412), .078, .084, .006, "z", 36); [m.cyl("Bronze", (s * .37 + .09 * math.cos(a), .615 + .09 * math.sin(a), -.413), .006, .006, "z", 10) for a in (i * math.pi / 8 for i in range(16))]
    for x in (-.15, 0, .15):
        for y in (.62, .76): m.cyl("CuirCognac", (x, y, .197), .012, .012, "z", 14)
    coussin(m, "LaineCreme", (0, .62, .12), .38, .14, .34, .005, 8, incline(1.0, 0))


def table(m):
    """Table basse taillée dans un tronc, avec deux tasses, un livre et une bougie."""
    r = lambda a: .36 + .022 * math.sin(a * 3 + .6) + .014 * math.sin(a * 7); surface(m, "Ecorce", lambda u, v: ((r(u * 2 * math.pi) + .008 * noise.noise(Vector((u * 40, v * 6, 1)))) * math.cos(u * 2 * math.pi), .05 + v * .33, r(u * 2 * math.pi) * math.sin(u * 2 * math.pi)), 90, 10, 0, True)
    surface(m, "BoisMiel", lambda u, v: (r(u * 2 * math.pi) * v * math.cos(u * 2 * math.pi), .385 + .006 * (1 - v ** 8), r(u * 2 * math.pi) * v * math.sin(u * 2 * math.pi)), 90, 8, 0, True, (0, 1, 0))
    for k in (.3, .55, .8): surface(m, "Meleze", lambda u, v, k=k: (r(u * 2 * math.pi) * (k + v * .012) * math.cos(u * 2 * math.pi), .3925, r(u * 2 * math.pi) * (k + v * .012) * math.sin(u * 2 * math.pi)), 90, 1, 0, True, (0, 1, 0))
    for i in range(3): a = i * 2.1; pied(m, .22 * math.cos(a), .22 * math.sin(a), .06, .045)
    for x, z, t in ((-.16, -.1, .6), (.14, -.16, 2.4)): surface(m, "Ceramique", lambda u, v, x=x, z=z: (x + (.036 + .004 * v) * math.cos(u * 2 * math.pi), .392 + v * .085, z + (.036 + .004 * v) * math.sin(u * 2 * math.pi)), 36, 6, .004, True); m.cyl("Cafe", (x, .46, z), .035, .004, "y", 30); m.tuyau("Ceramique", [(x + math.cos(t) * q, y, z + math.sin(t) * q) for q, y in ((.036, .46), (.062, .455), (.064, .425), (.036, .41))], .0045)
    m.boite("LaineBleue", (.02, .404, .13), (.2, .022, .14), .003); m.boite("Papier", (.02, .404, .128), (.196, .016, .14), .001); m.cyl("Etiquette", (-.2, .44, .14), .03, .095, "y", 28, biseau=.004); m.tuyau("Noir", [(-.2, .487, .14), (-.2, .497, .141), (-.199, .505, .14)], .0015)


def buffet(m):
    """Vaisselier : tiroirs sculptés, étagères garnies de tasses, d'assiettes, de livres et d'une lanterne."""
    g = random.Random(4); l, p = 1.25, .42
    m.boite("BoisChalet", (0, .44, 0), (l, .8, p), .01); m.boite("BoisVieux", (0, .865, -.01), (l + .06, .05, p + .06), .014); m.boite("BoisVieux", (0, .035, .01), (l - .06, .07, p - .06), .004)
    for s in (-1, 1): m.boite("BoisChalet", (s * (l / 2 - .02), 1.42, .07), (.04, 1.08, .28), .008)
    m.boite("BoisChalet", (0, 1.42, .2), (l - .05, 1.08, .02), .002); m.boite("BoisVieux", (0, 1.98, .05), (l + .08, .06, .36), .016)
    for y in (1.2, 1.56): m.boite("BoisVieux", (0, y, .06), (l - .06, .03, .25), .005)
    for i in range(3):
        x = (i - 1) * (l - .06) / 3; w = (l - .1) / 3 - .015; m.boite("BoisMiel", (x, .72, -p / 2 - .006), (w, .17, .022), .006); m.cyl("Bronze", (x, .72, -p / 2 - .028), .014, .024, "z", 20, biseau=.003); m.boite("BoisMiel", (x, .35, -p / 2 - .006), (w, .5, .022), .006); m.boite("BoisChalet", (x, .35, -p / 2 - .019), (w - .1, .4, .01), .004); m.cyl("Bronze", (x + w / 2 - .035, .38, -p / 2 - .028), .011, .024, "z", 20, biseau=.003)
        for a in range(6): b = a * math.pi / 3; m.boite("BoisVieux", (x + .055 * math.cos(b), .35 + .055 * math.sin(b), -p / 2 - .026), (.062, .012, .004), .001, rot=None)
    for i in range(6):   # assiettes dressées
        x = -.48 + i * .19; m.cyl(("Ceramique", "LaineBleue", "Ceramique")[i % 3], (x, 1.30, .155), .083, .012, "z", 40, r2=.075, biseau=.003); m.anneau("LaineRouge" if i % 3 != 1 else "Ceramique", (x, 1.30, .147), .058, .063, .004, "z", 40)
    for i in range(5): x = -.5 + i * .13; m.cyl(("LaineRouge", "Ceramique", "VoletSapin")[i % 3], (x, 1.625, .04), .036, .09, "y", 28, biseau=.005); m.tuyau("Ceramique" if i % 3 == 1 else ("LaineRouge", "Ceramique", "VoletSapin")[i % 3], [(x + .035, 1.655, .04), (x + .06, 1.645, .04), (x + .06, 1.61, .04), (x + .035, 1.6, .04)], .005)
    x = .18
    for i in range(6): e = g.uniform(.022, .04); h = g.uniform(.17, .23); m.boite(("LaineBleue", "CuirCognac", "VoletSapin", "LaineRouge", "Cuir", "LaineCreme")[i], (x + e / 2, 1.575 + h / 2, .05), (e, h, .15), .003); x += e + .002
    m.boite("Fonte", (.38, .9, -.03), (.13, .02, .13), .003); m.boite("LedAmbre", (.38, .985, -.03), (.07, .11, .07), .02); [m.boite("Fonte", (.38 + a * .058, .985, -.03 + b * .058), (.01, .17, .01), 0) for a in (-1, 1) for b in (-1, 1)]; m.cyl("Fonte", (.38, 1.095, -.03), .095, .06, "y", 4, r2=.03); m.anneau("Fonte", (.38, 1.14, -.03), .02, .026, .006, "z", 24)
    m.cyl("Ceramique", (-.38, .97, -.02), .05, .16, "y", 32, r2=.034, biseau=.006)
    for i in range(9): a = g.uniform(0, 6.28); r = g.uniform(.03, .1); m.tuyau("Ecorce", [(-.38, 1.04, -.02), (-.38 + r * .4 * math.cos(a), 1.16, -.02 + r * .4 * math.sin(a)), (-.38 + r * math.cos(a), 1.26 + g.uniform(0, .1) - .1, -.02 + r * math.sin(a))], .003); m.cyl("LaineRouge", (-.38 + r * math.cos(a), 1.2 + .06 * (i % 3) - .02, -.02 + r * math.sin(a)), .011, .022, "y", 12, biseau=.004)


def coucou(m):
    """Pendule de bois : cadran, toit à deux pentes, balancier et pommes de pin."""
    m.boite("BoisVieux", (0, 0, -.06), (.24, .28, .12), .008)
    for s in (-1, 1): ob = m.boite("BoisChalet", (s * .1, .185, -.07), (.26, .022, .18), .006); tourner(ob if ob else m.formes[-1], (s * .1, .185, -.07), s * .72, "Y")
    m.cyl("Ceramique", (0, 0, -.124), .078, .008, "z", 48, biseau=.002); m.anneau("Bronze", (0, 0, -.127), .076, .084, .01, "z", 48)
    for i in range(12): a = i * math.pi / 6; m.boite("Noir", (.062 * math.sin(a), .062 * math.cos(a), -.1295), (.005, .012, .002) if i % 3 else (.008, .016, .002), 0)
    m.boite("Noir", (0, .022, -.131), (.006, .05, .002), 0); m.boite("Noir", (.016, 0, -.133), (.038, .006, .002), 0); m.boite("LaineRouge", (0, .125, -.122), (.056, .06, .008), .003)
    m.tuyau("Bronze", [(0, -.14, -.05), (0, -.34, -.05)], .003); m.cyl("Bronze", (0, -.36, -.05), .036, .01, "z", 36, biseau=.003)
    for s, y in ((-1, -.48), (1, -.4)): m.tuyau("Bronze", [(s * .07, -.14, -.06), (s * .07, y + .05, -.06)], .0016); m.cyl("Cafe", (s * .07, y, -.06), .02, .1, "y", 16, r2=.028, biseau=.006)


OBJETS = {"deco-banquette": (banquette, F()), "deco-fauteuil": (fauteuil, F()), "deco-table-tronc": (table, F()), "deco-vaisselier": (buffet, F()), "deco-coucou": (coucou, F())}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (-.5, -1.0, .42) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
