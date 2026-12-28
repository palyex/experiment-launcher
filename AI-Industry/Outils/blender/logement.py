"""Mobilier des logements et de l'atelier, fabriqué avec Blender. Même repère que mobilier.py : face avant vers -Z, posé à y = 0.

    python logement.py modeles [identifiant...]          -> Assets/AIIndustry/Art/Composants/deco-*.fbx et materiaux.json
    python logement.py apercu <dossier> [identifiant...]
"""
import math, random, sys
import bpy  # noqa: F401  (avant mathutils)
from mathutils import Matrix, Vector, noise
import composants as C
import alpages  # noqa: F401  (déclare les bois de la montagne)
from mobilier import TITRES, coussin, feuille, livre, surface
from montagnard import assise, incline

F = dict
C.MATERIAUX.update({"LaqueCuisine": ((58, 78, 74), 0, .34, 0), "PlanTravail": ((216, 210, 200), 0, .28, 0), "TapisAntistatique": ((36, 88, 122), 0, .8, 0), "BoisNoyer": ((112, 74, 50), 0, .42, 0), "ToileSauge": ((134, 152, 134), 0, .92, 0), "Lin": ((206, 198, 182), 0, .95, 0),
    "ToileCiel": ((92, 136, 160), 0, .9, 0), "AmpouleDouce": ((255, 214, 150), 0, .3, 2.2), "EcranTele": ((26, 44, 70), 0, .12, .5)})


def rouler(m, mat, pts, r): m.tuyau(mat, pts, r)


def poignee(m, c, l, vertical=False, mat="NoirMetal"):
    """Barre fine sur deux plots, devant une porte (-Z)."""
    x, y, z = c; d = (0, l / 2 - .015) if vertical else (l / 2 - .015, 0)
    m.boite(mat, (x, y, z - .022), (.01, l, .01) if vertical else (l, .01, .01), .002)
    for s in (-1, 1): m.boite(mat, (x + s * d[0], y + s * d[1], z - .011), (.008, .008, .022), 0)


def lit_double(m):
    """Lit de 1,68 m sur 2,1 m, tête capitonnée vers +Z, couette bouffante et plaid au pied."""
    for s in (-1, 1): m.boite("BoisNoyer", (s * .815, .24, -.02), (.05, .2, 2.0), .008, 3)
    m.boite("BoisNoyer", (0, .24, -1.02), (1.68, .2, .05), .008, 3)
    for x in (-.74, .74):
        for z in (-.92, .82): m.cyl("NoirMetal", (x, .07, z), .022, .14, "y", 20, r2=.028)
    m.boite("Lin", (0, .62, 1.0), (1.78, 1.02, .09), .03, 5)
    for i in range(6): assise(m, "Lin", (-.735 + i * .294, .76, .945), .29, .66, .06)
    m.boite("ToileBlanche", (0, .42, -.04), (1.6, .24, 1.92), .06, 6)
    def couette(u, v):
        x = (u - .5) * 1.86; z = -1.0 + v * 1.42; bord = max(0, abs(x) - .8); y = .575 + .03 * noise.noise(Vector((x * 3, z * 3, 1))) + .02 * math.sin(z * 9 + 2 * noise.noise(Vector((x * 2, z, 5))))
        y -= min(.26, bord * 4.2) + max(0, -.93 - z) * 2.6; return max(-.86, min(.86, x)) + .008 * noise.noise(Vector((z * 6, y * 5, 2))), y, max(-1.045, z)
    surface(m, "ToileSauge", couette, 74, 56, .035, False, (0, 1, 0))
    surface(m, "ToileBlanche", lambda u, v: ((u - .5) * 1.72, .625 + .012 * noise.noise(Vector((u * 9, v * 4, 3))) - max(0, abs(u - .5) * 1.72 - .8) * 2.2, .34 + v * .22), 60, 10, .03, False, (0, 1, 0))
    for s in (-1, 1): coussin(m, "ToileBlanche", (s * .41, .66, .70), .72, .19, .46, .006, 2 + s, incline(.35, 0)); coussin(m, "ToileSauge", (s * .37, .78, .60), .5, .16, .4, .006, 6 + s, incline(.95, s * .08))
    coussin(m, "ToileMoutarde", (.04, .76, .46), .46, .14, .3, .006, 9, incline(1.0, -.05))
    def plaid(u, v):
        x = (u - .5) * 1.92; z = -.92 + v * .52; y = .64 + .014 * noise.noise(Vector((x * 5, z * 5, 8))) - min(.3, max(0, abs(x) - .82) * 4.4); return max(-.885, min(.885, x)), y, z
    surface(m, "ToileMoutarde", plaid, 74, 18, .012, False, (0, 1, 0))
    for i in range(44):
        for s in (-1, 1): z = -.91 + i * .5 / 43; m.tuyau("ToileMoutarde", [(s * .885, .355, z), (s * .888, .315, z + .003)], .0028)


def chevet(m, livre_ouvert=True):
    """Table de nuit à deux tiroirs et sa lampe."""
    m.boite("BoisNoyer", (0, .3, 0), (.44, .36, .38), .01, 3); m.boite("BoisNoyer", (0, .5, 0), (.48, .024, .42), .006, 3)
    for y in (.215, .385): m.boite("BoisClair", (0, y, -.194), (.41, .155, .014), .004); m.cyl("Bronze", (0, y, -.212), .012, .022, "z", 20, biseau=.003)
    for x in (-.17, .17):
        for z in (-.14, .14): m.cyl("NoirMetal", (x, .06, z), .012, .12, "y", 16, r2=.016)
    surface(m, "Ceramique", lambda u, v: (lambda r, a: (-.08 + r * math.cos(a), .512 + .2 * v, .06 + r * math.sin(a)))(.02 + .055 * math.sin(math.pi * min(1, v * 1.05)) ** .8, u * 2 * math.pi), 40, 20, 0, True)
    m.cyl("Bronze", (-.08, .73, .06), .006, .05, "y", 14); surface(m, "Lin", lambda u, v: (-.08 + (.13 - .035 * v) * math.cos(u * 2 * math.pi), .74 + .17 * v, .06 + (.13 - .035 * v) * math.sin(u * 2 * math.pi)), 48, 3, .003, True); m.cyl("AmpouleDouce", (-.08, .8, .06), .032, .07, "y", 24, r2=.02)
    m.boite("ToileMarine", (.12, .521, -.06), (.13, .018, .19), .002); m.boite("Papier", (.123, .521, -.06), (.128, .014, .184), 0); m.cyl("Verre", (.13, .565, .1), .03, .1, "y", 28)


def bibliotheque(m, large=1.1, graine=4):
    """Bibliothèque ouverte de cinq niveaux : livres, boîtes, plantes et souvenirs."""
    g = random.Random(graine); h, p = 2.0, .3; e = .026
    for x in (-large / 2 + e / 2, large / 2 - e / 2): m.boite("BoisNoyer", (x, h / 2, 0), (e, h, p), .003)
    niveaux = [.09 + i * .377 for i in range(6)]
    for y in niveaux: m.boite("BoisNoyer", (0, y, 0), (large - 2 * e, e, p - .006), .002)
    m.boite("BoisNoyer", (0, .04, .01), (large - .02, .08, p - .04), 0); m.boite("Bois", (0, h / 2, p / 2 - .006), (large - .03, h - .06, .006), 0)
    for k, y in enumerate(niveaux[:5]):
        b = y + e / 2; x = -large / 2 + e + .015; fin = large / 2 - e - .02
        if k % 2 == 0:
            n = 0
            while x < fin - (.36 if k != 2 else .05):
                t, mat = TITRES[g.randrange(len(TITRES))]; q = g.uniform(.02, .04); avant = len(m.formes); livre(m, x + q / 2, t, mat, q, g.uniform(.19, .27), g.uniform(.14, .18))
                for o in m.formes[avant:]: o.location.z += b
                x += q + .0015; n += 1
            if k == 0: m.boite("ToileEcrue", (fin - .15, b + .12, -.01), (.28, .24, .24), .02, 4); m.boite("Cuir", (fin - .15, b + .17, -.133), (.07, .03, .006), .002)
            if k == 4: surface(m, "Ceramique", lambda u, v: (lambda r, a: (fin - .14 + r * math.cos(a), b + .15 * v, r * math.sin(a)))(.045 + .035 * math.sin(v * 2.3), u * 2 * math.pi), 36, 14, .004, True); [feuille(m, g.choice(("Feuille", "FeuilleClaire")), (fin - .14, b + .14, 0), g.uniform(0, 6.28), g.uniform(.6, 1.4), g.uniform(.09, .15), .07, .5) for _ in range(13)]
        else:
            m.boite("ToileGrise", (x + .15, b + .11, -.01), (.28, .22, .24), .012, 3); m.boite("Papier", (x + .15, b + .13, -.133), (.1, .05, .003), .001)
            m.boite("BoisClair", (x + .42, b + .11, .05), (.17, .22, .014), .003); m.boite("ToileCiel", (x + .42, b + .11, .042), (.14, .19, .004), 0); m.cyl("ToileMoutarde", (x + .44, b + .15, .039), .025, .004, "z", 32)
            t = b
            for i in range(4): l = g.uniform(.17, .22); m.boite(TITRES[g.randrange(len(TITRES))][1], (fin - .15, t + .014, -.02), (l, .026, .15), .002); m.boite("Papier", (fin - .148, t + .014, -.022), (l - .004, .02, .15), 0); t += .0275
            if k == 3: m.cyl("Bronze", (fin - .15, t + .035, -.02), .035, .07, "y", 6, r2=.012)


def lampadaire(m):
    """Lampadaire à trépied, abat-jour de lin."""
    for i in range(3): a = i * 2 * math.pi / 3 + .4; m.tuyau("BoisNoyer", [(.23 * math.cos(a), .01, .23 * math.sin(a)), (.12 * math.cos(a), .62, .12 * math.sin(a)), (.02 * math.cos(a), 1.22, .02 * math.sin(a))], .0125)
    m.cyl("Bronze", (0, 1.22, 0), .034, .05, "y", 28, biseau=.004); m.cyl("Bronze", (0, 1.31, 0), .008, .16, "y", 16)
    surface(m, "Lin", lambda u, v: ((.22 - .05 * v) * math.cos(u * 2 * math.pi), 1.33 + .29 * v, (.22 - .05 * v) * math.sin(u * 2 * math.pi)), 64, 4, .003, True); m.anneau("Bronze", (0, 1.33, 0), .217, .223, .006, "y", 64); m.anneau("Bronze", (0, 1.62, 0), .167, .173, .006, "y", 64)
    m.cyl("AmpouleDouce", (0, 1.45, 0), .045, .1, "y", 28, r2=.03)


def cuisine(m):
    """Kitchenette de 2,1 m : réfrigérateur, évier, plaque, crédence et étagère garnie."""
    l, p = 1.5, .6; x0 = -1.05
    m.boite("Noir", (x0 + l / 2, .05, .02), (l - .02, .1, p - .08), 0); m.boite("LaqueCuisine", (x0 + l / 2, .48, .02), (l, .76, p - .04), .002)
    for i in range(3):
        x = x0 + .25 + i * .5
        if i == 1: [m.boite("LaqueCuisine", (x, y, -.289), (.488, k, .018), .003) or poignee(m, (x, y + k / 2 - .04, -.298), .2) for y, k in ((.755, .19), (.53, .245), (.255, .29))]
        elif i == 2: m.boite("NoirMetal", (x, .47, -.289), (.488, .56, .02), .004); m.boite("VitreSoir", (x, .43, -.3005), (.36, .3, .003), .001); poignee(m, (x, .7, -.299), .38, mat="Alu"); m.boite("NoirMetal", (x, .805, -.289), (.488, .1, .018), .003); [m.cyl("Alu", (x - .15 + j * .1, .805, -.306), .016, .02, "z", 28, biseau=.002) for j in range(4)]
        else: m.boite("LaqueCuisine", (x, .48, -.289), (.488, .74, .018), .003); poignee(m, (x + .19, .7, -.298), .2, True)
    m.boite("PlanTravail", (x0 + l / 2, .88, 0), (l + .01, .036, p + .02), .005, 3)
    m.boite("Acier", (x0 + .27, .9, .0), (.44, .008, .4), .003); m.boite("NoirMetal", (x0 + .27, .9045, -.01), (.38, .002, .33), 0); rouler(m, "Alu", [(x0 + .27, .9, .16), (x0 + .27, 1.13, .16), (x0 + .27, 1.19, .11), (x0 + .27, 1.17, .02), (x0 + .27, 1.12, .0)], .011); m.boite("Alu", (x0 + .33, .925, .16), (.07, .012, .014), .003)
    m.boite("Noir", (x0 + 1.25, .901, 0), (.46, .006, .42), .002); [m.anneau("Gris", (x0 + 1.25 + a, .9045, b), r - .003, r, .0006, "y", 48) for a, b, r in ((-.11, -.09, .08), (.11, -.09, .06), (-.11, .1, .06), (.11, .1, .08))]
    g = random.Random(2)
    for i in range(15):   # crédence de petits carreaux
        for j in range(4): m.boite(g.choice(("Ceramique", "Blanc", "Ceramique")), (x0 + .05 + i * .1, .95 + j * .1, .293), (.096, .096, .012), .002)
    m.boite("BoisNoyer", (x0 + l / 2, 1.52, .19), (l, .03, .22), .004)
    for x in (x0 + .12, x0 + l - .12): m.boite("NoirMetal", (x, 1.43, .285), (.018, .17, .012), .002); m.boite("NoirMetal", (x, 1.498, .2), (.018, .012, .18), .002)
    for i, mat in enumerate(("Ceramique", "ToileCiel", "Ceramique", "Corail")): m.cyl(mat, (x0 + .14 + i * .1, 1.578, .17), .036, .085, "y", 32, biseau=.004); m.anneau(mat, (x0 + .14 + i * .1, 1.578, .125), .016, .022, .008, "x", 24)
    for i in range(5): m.cyl("Blanc", (x0 + .68, 1.545 + i * .013, .18), .085 + (i % 2) * .003, .009, "y", 48, biseau=.003)
    for i, (mat, k) in enumerate((("Cafe", .13), ("ToileMoutarde", .1), ("BoisClair", .15))): m.cyl("Verre", (x0 + .92 + i * .12, 1.535 + .09, .18), .045, .18, "y", 32); m.cyl(mat, (x0 + .92 + i * .12, 1.538 + k / 2, .18), .041, k, "y", 32); m.cyl("BoisNoyer", (x0 + .92 + i * .12, 1.725, .18), .047, .02, "y", 32, biseau=.004)
    m.cyl("Fonte", (x0 + 1.14, .945, -.09), .085, .08, "y", 40, biseau=.008); m.cyl("Fonte", (x0 + 1.14, .99, -.09), .088, .012, "y", 40, biseau=.005); m.cyl("Bronze", (x0 + 1.14, 1.006, -.09), .014, .02, "y", 20, biseau=.004)
    m.boite("BoisClair", (x0 + .74, .9, .08), (.2, .008, .3), .003); m.cyl("Ceramique", (x0 + .66, .96, .2), .045, .13, "y", 32, biseau=.004)
    for i in range(5): a = i * 1.3; rouler(m, "BoisClair", [(x0 + .66 + .012 * math.cos(a), .95, .2 + .012 * math.sin(a)), (x0 + .66 + .04 * math.cos(a), 1.16 + .02 * (i % 3), .2 + .04 * math.sin(a))], .005)
    # Réfrigérateur
    x = x0 + l + .3; m.boite("Ceramique", (x, .93, .0), (.58, 1.8, .6), .03, 6)
    for y, k in ((.62, 1.12), (1.52, .6)): m.boite("Ceramique", (x, y, -.315), (.572, k, .05), .022, 5)
    poignee(m, (x - .23, .95, -.338), .34, True, "Alu"); poignee(m, (x - .23, 1.38, -.338), .2, True, "Alu"); m.boite("Alu", (x, 1.72, -.341), (.09, .018, .003), .001)
    for a, b, mat in ((.08, 1.5, "Papier"), (-.02, .98, "ToileMoutarde"), (.12, .9, "ToileCiel")): m.boite(mat, (x + a, b, -.3415), (.1, .13, .001), 0); m.cyl("Corail", (x + a, b + .05, -.344), .009, .006, "z", 20)


def table_repas(m):
    """Table ronde et deux chaises."""
    m.cyl("BoisNoyer", (0, .735, 0), .46, .032, "y", 96, biseau=.008); m.cyl("NoirMetal", (0, .38, 0), .035, .68, "y", 28); m.cyl("NoirMetal", (0, .018, 0), .26, .03, "y", 64, r2=.24, biseau=.006)
    m.cyl("Ceramique", (.03, .772, .05), .13, .04, "y", 48, r2=.09, biseau=.004); [m.cyl(c, (.03 + .055 * math.cos(a), .815, .05 + .055 * math.sin(a)), .036, .062, "y", 24, r2=.03, biseau=.016) for c, a in (("Corail", 0), ("ToileMoutarde", 2.1), ("Vert", 4.2))]
    for s in (-1, 1):
        z = s * .66
        assise(m, "ToileCiel", (0, .465, z), .43, .06, .42)
        for x in (-.18, .18):
            for q in (-.17, .17): rouler(m, "BoisNoyer", [(x * 1.12, 0, z + q * 1.12), (x, .44, z + q)], .014)
        def dos(u, v): a = (u - .5) * 1.5; return .235 * math.sin(a), .66 + v * .19, z + s * (.0 + .215 * math.cos(a) + .02 * v)
        surface(m, "BoisNoyer", dos, 28, 6, .014)
        for x in (-.17, .17): rouler(m, "BoisNoyer", [(x, .44, z + s * .17), (x * 1.02, .7, z + s * .185)], .011)


def meuble_tele(m):
    """Meuble bas, grand téléviseur, barre de son et console."""
    m.boite("BoisNoyer", (0, .3, 0), (1.7, .34, .4), .008, 3)
    for i in range(3): m.boite("Lin" if i == 1 else "BoisClair", (-.56 + i * .56, .3, -.203), (.545, .3, .012), .003)
    for x in (-.56, .56): m.cyl("Bronze", (x, .3, -.216), .011, .02, "z", 20)
    for x in (-.75, .75):
        for z in (-.13, .13): m.cyl("NoirMetal", (x, .065, z), .013, .13, "y", 16, r2=.018)
    m.boite("Noir", (0, .935, .09), (1.32, .76, .03), .006, 3); m.boite("EcranTele", (0, .938, .0735), (1.295, .73, .002), 0); m.boite("NoirMetal", (0, .5, .08), (.5, .012, .2), .004); m.boite("NoirMetal", (0, .53, .1), (.12, .08, .02), .004)
    # paysage affiché : une vallée au crépuscule
    m.decoupe("ToileCiel", [(-.64, .58), (-.64, .86), (-.42, 1.0), (-.25, .87), (-.02, 1.1), (.2, .9), (.4, 1.04), (.64, .82), (.64, .58)], "z", .0722, .0728); m.decoupe("Nuit", [(-.64, .578), (-.64, .72), (-.3, .82), (.05, .7), (.35, .84), (.64, .7), (.64, .578)], "z", .0714, .072); m.cyl("AmpouleDouce", (.36, 1.18, .0722), .05, .001, "z", 40)
    m.boite("Noir", (0, .5, -.1), (.86, .055, .09), .018, 4); m.boite("Blanc", (-.62, .6, .02), (.1, .25, .22), .012, 4); m.boite("LedCyan", (-.62, .69, -.092), (.05, .004, .003), 0)
    m.boite("ToileMarine", (.62, .485, 0), (.2, .025, .14), .003); m.boite("Corail", (.61, .508, 0), (.17, .02, .12), .003)


def tableau(m, sujet):
    """Trois cadres au mur, dos en Z = 0."""
    for i, (x, y, l, h) in enumerate(((-.36, 0, .5, .7), (.17, .17, .4, .36), (.17, -.21, .4, .28))):
        bord = "BoisNoyer" if sujet == 0 else "NoirMetal"; m.boite("Papier", (x, y, -.006), (l - .02, h - .02, .004), 0)
        for s in (-1, 1): m.boite(bord, (x + s * (l - .02) / 2, y, -.012), (.02, h, .024), .003); m.boite(bord, (x, y + s * (h - .02) / 2, -.012), (l - .0395, .02, .024), .003)
        a, b = l * .32, h * .34
        if i == 0:
            m.cyl("Corail" if sujet == 0 else "ToileCiel", (x + .04, y + .1, -.0095), .1, .002, "z", 48); m.decoupe("ToileMarine", [(x - a, y - b), (x - a, y - .02), (x - .06, y + .08), (x + .02, y - .03), (x + .1, y + .05), (x + a, y - .06), (x + a, y - b)], "z", -.0125, -.0105)
        elif i == 1:
            for k in range(5): m.boite(("ToileMoutarde", "ToileSauge", "Corail", "ToileMarine", "Lin")[k], (x - a + .025 + k * a / 2.2, y - b + (.05 + .03 * ((k * 7) % 4)), -.0095), (.034, .1 + .06 * ((k * 7) % 4), .002), 0)
        else: [m.anneau("ToileMarine" if k % 2 else "ToileMoutarde", (x, y, -.0095), .02 + k * .022, .03 + k * .022, .002, "z", 48) for k in range(3)]


def grande_plante(m, graine=8):
    """Monstera dans un grand pot de grès."""
    g = random.Random(graine)
    surface(m, "Ceramique", lambda u, v: (lambda r, a: (r * math.cos(a), .36 * v, r * math.sin(a)))(.13 + .05 * v ** .7, u * 2 * math.pi), 60, 12, .012, True); m.cyl("Ceramique", (0, .006, 0), .13, .012, "y", 48); m.cyl("Terre", (0, .335, 0), .17, .01, "y", 40); m.anneau("ToileEcrue", (0, .27, 0), .172, .177, .02, "y", 60)
    for i in range(17):
        a = i * 2.4 + g.uniform(-.2, .2); r = g.uniform(.1, .38); h = g.uniform(.75, 1.5) - r * .4; cap = (r * math.cos(a), h, r * math.sin(a)); rouler(m, "FeuilleClaire", [(.03 * math.cos(a), .33, .03 * math.sin(a)), (.4 * cap[0], .33 + (h - .33) * .62, .4 * cap[2]), cap], .0065)
        t = g.uniform(.24, .36); feuille(m, g.choice(("Feuille", "Feuille", "FeuilleClaire")), cap, a, g.uniform(-.1, .5), t, t * .92, g.uniform(.6, 1.0), 5)


def etabli_pro(m):
    """Poste de montage de 1,4 m : tapis antistatique, tiroirs, lampe à bras, tournevis et bacs à vis."""
    m.boite("BoisClair", (0, .88, 0), (1.4, .04, .8), .006, 3)
    for x in (-.66, .66):
        for z in (-.35, .35): m.boite("ChariotSombre" if "ChariotSombre" in C.MATERIAUX else "NoirMetal", (x, .43, z), (.05, .86, .05), .004); m.cyl("Caoutchouc", (x, .01, z), .03, .02, "y", 20)
        m.boite("NoirMetal", (x, .2, 0), (.03, .04, .66), .003)
    m.boite("NoirMetal", (0, .2, .1), (1.28, .02, .5), .002); m.boite("NoirMetal", (0, .82, .34), (1.28, .07, .03), .003)
    m.boite("TapisAntistatique", (-.02, .9015, -.03), (1.16, .004, .62), .001); m.cyl("Bronze", (-.57, .905, -.3), .009, .006, "y", 20); rouler(m, "Noir", [(-.57, .907, -.3), (-.63, .905, -.36), (-.69, .84, -.4), (-.69, .5, -.38)], .0025)
    for i, y in enumerate((.77, .66, .53)): m.boite("LaqueBleue" if "LaqueBleue" in C.MATERIAUX else "Bleu", (.42, y, -.12), (.4, .1 if i < 2 else .13, .5), .004); poignee(m, (.42, y + .02, -.37), .16, mat="Alu")
    # bacs à vis
    for i, mat in enumerate(("Corail", "ToileMoutarde", "Bleu")): x = -.6 + i * .115; m.boite(mat, (x, .905, .3), (.105, .006, .13), .001); [m.boite(mat, c, d, .001) for c, d in (((x, .925, .362), (.105, .05, .005)), ((x, .915, .238), (.105, .03, .005)), ((x - .05, .922, .3), (.005, .044, .13)), ((x + .05, .922, .3), (.005, .044, .13)))]; [m.cyl("Acier", (x + .03 * math.cos(k * 2.4) * (k % 3) / 2, .912, .3 + .035 * math.sin(k * 2.4) * (k % 3) / 2), .005, .009, "y", 8) for k in range(14)]
    # tournevis debout
    m.boite("BoisNoyer", (.56, .93, .32), (.2, .06, .07), .005)
    for i, mat in enumerate(("Corail", "Bleu", "Vert", "ToileMoutarde")): x = .49 + i * .047; m.cyl("Acier", (x, .96, .32), .0028, .1, "y", 12); m.cyl(mat, (x, 1.04, .32), .011, .085, "y", 20, r2=.013, biseau=.004)
    # lampe à bras, éclairée
    m.cyl("NoirMetal", (-.28, .912, .35), .05, .024, "y", 36, biseau=.004); rouler(m, "NoirMetal", [(-.28, .92, .35), (-.36, 1.28, .37)], .008); rouler(m, "NoirMetal", [(-.36, 1.28, .37), (-.08, 1.5, .22)], .008); m.cyl("Alu", (-.36, 1.28, .37), .016, .03, "z", 24)
    m.boite("NoirMetal", (.02, 1.5, .12), (.46, .026, .09), .01, 4); m.boite("LedBlanche", (.02, 1.4865, .12), (.42, .003, .06), 0)


def etagere_atelier(m):
    """Rayonnage d'acier de 1,6 m : deux tablettes libres pour les PC prêts, du matériel en haut et en bas."""
    l, p = 1.6, .52
    for x in (-l / 2, l / 2):
        for z in (-p / 2, p / 2): m.boite("NoirMetal", (x, .98, z), (.04, 1.96, .04), .003)
        for k in range(4): m.boite("NoirMetal", (x, .2 + k * .5, 0), (.02, .02, p), 0)
    for y in (.12, .58, 1.2, 1.8): m.boite("BoisClair", (0, y, 0), (l - .05, .028, p - .01), .003); [m.boite("NoirMetal", (0, y - .02, z), (l - .04, .05, .02), .002) for z in (-p / 2, p / 2)]
    for i, (x, w) in enumerate(((-.52, .42), (-.02, .46), (.5, .4))): m.boite("Carton", (x, .134 + .16, 0), (w, .3, .4), .004); m.boite("Beige", (x, .4455, 0), (.05, .002, .4), 0); m.boite("Papier", (x + .08, .32, -.2015), (.12, .07, .001), 0)
    for i, mat in enumerate(("Bleu", "Corail", "Bleu", "Gris")): x = -.57 + i * .3; m.boite(mat, (x, 1.89, 0), (.27, .15, .38), .012, 3); m.boite("Papier", (x, 1.9, -.1915), (.12, .05, .001), 0)
    m.boite("LedBlanche", (0, 1.775, -.18), (l - .2, .006, .02), 0)
    m.boite("Noir", (0, 1.5, -p / 2 - .006), (.01, .01, .01), 0)


def porte_manteau(m):
    """Patères murales, une veste, une écharpe et un bonnet. Dos en Z = 0, l'origine est au milieu de la planche."""
    m.boite("BoisNoyer", (0, 0, -.012), (.9, .11, .024), .006, 3)
    for i in range(5): x = -.36 + i * .18; m.tuyau("Bronze", [(x, -.01, -.02), (x, -.02, -.06), (x, .012, -.09)], .0065); m.cyl("Bronze", (x, .018, -.092), .011, .014, "y", 18, biseau=.003)
    def veste(u, v): a = u * 2 * math.pi; w = .07 + .15 * min(1, v * 3.2) + .025 * v; q = .045 + .03 * v; return -.27 + w * math.cos(a), -.0 - .72 * v + .02 * math.cos(2 * a), -.085 - q * .3 + q * math.sin(a) * (1 + .18 * math.sin(7 * a) * v)
    surface(m, "ToileMarine", veste, 64, 24, .004, True)
    for s in (-1, 1): m.tuyau("ToileMarine", [(-.27 + s * .17, -.12, -.1), (-.27 + s * .225, -.36, -.1), (-.27 + s * .235, -.62, -.115)], .042)
    for i in range(5): m.cyl("Bronze", (-.255, -.2 - i * .11, -.148 - i * .004), .008, .005, "z", 18)
    for x, k in ((.1, .62), (.135, .5)): surface(m, "LaineRouge", lambda u, v, x=x, k=k: (x + (u - .5) * .1 + .006 * math.sin(v * 9), .0 - k * v, -.075 - .012 * math.sin(u * 7) - .01 * v), 14, 22, .01)
    surface(m, "ToileMoutarde", lambda u, v: (.36 + .085 * math.cos(u * 2 * math.pi) * math.cos(v * 1.5), -.12 + .16 * math.sin(v * 1.5), -.1 + .06 * math.sin(u * 2 * math.pi) * math.cos(v * 1.5)), 40, 14, .005, True); m.anneau("ToileMoutarde", (.36, -.12, -.1), .07, .088, .04, "y", 40)


def pouf(m): assise(m, "ToileMoutarde", (0, .2, 0), .5, .38, .5, .1); m.cyl("Cuir", (0, .4, 0), .03, .012, "y", 28, biseau=.004)


OBJETS = {"deco-lit-double": (lit_double, F()), "deco-chevet": (chevet, F()), "deco-bibliotheque": (bibliotheque, F()), "deco-lampadaire": (lampadaire, F()), "deco-cuisine": (cuisine, F()), "deco-table-repas": (table_repas, F()), "deco-meuble-tele": (meuble_tele, F()),
    "deco-cadres-1": (tableau, F(sujet=0)), "deco-cadres-2": (tableau, F(sujet=1)), "deco-grande-plante": (grande_plante, F()), "deco-etabli-pro": (etabli_pro, F()), "deco-etagere-atelier": (etagere_atelier, F()), "deco-porte-manteau": (porte_manteau, F()), "deco-pouf": (pouf, F())}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (-.5, -1.0, .42) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
