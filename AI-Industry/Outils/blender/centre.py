"""Le centre-ville, le parc et le quartier sud, fabriqués avec Blender : immeubles, mairie, cinéma, kiosque, jeux et fontaine.

    python centre.py modeles [identifiant...]   -> Assets/AIIndustry/Art/Composants/rue-*.fbx et materiaux.json
    python centre.py photos <dossier> [identifiant...]
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector
import composants as C
import alpages   # apporte la pierre et les bois
from exterieur import V, applique, cheminee, dalle, fenetre, lucarne, mur, porte, toit
from mobilier import surface

F = dict
C.MATERIAUX.update({"EauVive": ((74, 128, 146), 0.1, 0.04, 0), "PierreClaire": ((232, 222, 202), 0, .85, 0), "StoreVert": ((38, 92, 74), 0, .9, 0), "StoreBleu": ((44, 78, 140), 0, .9, 0), "StoreRouge": ((168, 50, 44), 0, .9, 0), "LaqueSombre": ((34, 46, 50), 0, .35, 0),
                    "LaqueVerte": ((30, 74, 60), 0, .35, 0), "LaqueRouge": ((136, 34, 34), 0, .35, 0), "LaqueBleue": ((36, 62, 112), 0, .35, 0), "Cadran": ((250, 240, 214), 0, .4, 2), "JeuRouge": ((222, 66, 50), 0, .4, 0), "JeuJaune": ((246, 190, 52), 0, .4, 0), "JeuBleu": ((46, 128, 206), 0, .4, 0)})
C.IMAGES.update({"PierreClaire": ("Ext_Enduit.jpg", .4)})


def leger(m):
    """Ces bâtiments ne se voient jamais de très près : arêtes vives, dix fois plus légers."""
    pose = m.boite; m.boite = lambda mat, c, d, biseau=0, *a, **k: pose(mat, c, d, 0)


def corniche(m, l, p, y, mat="PierreClaire", saillie=.22):
    for h, s in ((.1, saillie * .5), (.12, saillie), (.05, saillie * 1.25)):
        m.boite(mat, (0, y + h / 2, 0), (l + s * 2, h, p + s * 2)); y += h


def garde_corps(m, x, y, z, l, h=.95, p=.0):
    """Balcon de fer forgé, le long de X. « p » : profondeur du balcon, 0 pour un simple appui."""
    if p: m.boite("PierreClaire", (x, y - .07, z + p / 2 - .02), (l + .1, .14, p + .04))
    for yy in (y + .1, y + h): m.boite("Fonte", (x, yy, z), (l, .035, .035))
    n = max(4, round(l / .13))
    for i in range(n + 1): m.boite("Fonte", (x - l / 2 + i * l / n, y + h / 2, z), (.014, h, .014))
    if p:
        for s in (-1, 1): m.boite("Fonte", (x + s * l / 2, y + h, z + p / 2), (.035, .035, p)); [m.boite("Fonte", (x + s * l / 2, y + h / 2, z + p * k / 4), (.014, h, .014)) for k in range(1, 4)]


def store(m, x, y, z, l, toile, avance=1.15):
    """Store rayé tendu au-dessus d'une vitrine, avec son lambrequin."""
    n = max(4, round(l / .42)); w = l / n
    for i in range(n):
        a, mat = x - l / 2 + i * w, toile if i % 2 == 0 else "ToileBlanche"
        dalle(m, mat, (a, y, z), (a + w, y, z), (a + w, y - .5, z - avance), (a, y - .5, z - avance), .02); m.boite(mat, (a + w / 2, y - .6, z - avance), (w, .22, .014))


def devanture(m, l, z, nom, laque="LaqueSombre", toile="StoreVert", h=3.3, taille=.5):
    """Boutique du rez-de-chaussée : vitrines éclairées le soir, porte vitrée, enseigne et store."""
    m.boite(laque, (0, .28, z - .06), (l, .56, .16)); m.boite(laque, (0, h + .06, z - .1), (l, .62, .22)); m.boite("Or", (0, h - .24, z - .2), (l, .03, .03)); m.boite("Or", (0, h + .36, z - .2), (l, .03, .03))
    m.texte("Etiquette", nom, (0, h + .06, z - .2125), taille); n = max(2, round((l - 1.4) / 2.0)); w = (l - 1.35) / n; bas, haut = .56, h - .25
    porte_x = -l / 2 + w * (n // 2) + 1.35 / 2; xs = [-l / 2 + w * (i + .5) + (1.35 if i >= n // 2 else 0) for i in range(n)]
    for x in xs:
        m.boite("VitreSoir", (x, (bas + haut) / 2, z + .02), (w - .1, haut - bas, .02)); m.boite(laque, (x, haut - .42, z - .02), (w - .1, .04, .05)); m.boite("Chene", (x, bas + .03, z + .22), (w - .16, .05, .4))
        for i, mat in enumerate(("Corail", "Menthe", "Or", "Violet")): m.boite(mat, (x - w * .3 + i * w * .2, bas + .16 + .05 * (i % 2), z + .2), (.16, .22 + .1 * (i % 2), .16))
    for x in {round(v, 3) for q in xs for v in (q - w / 2, q + w / 2)}: m.boite(laque, (x, (bas + haut) / 2, z - .05), (.14, haut - bas + .04, .16))
    m.boite("VitreSoir", (porte_x, 1.32, z + .06), (1.1, 2.3, .03))
    for s in (-1, 1): m.boite(laque, (porte_x + s * .56, 1.3, z + .04), (.08, 2.6, .1))
    for y in (.12, 2.5): m.boite(laque, (porte_x, y, z + .04), (1.15, .2, .1))
    m.boite("VitreSoir", (porte_x, 2.83, z + .06), (1.1, .46, .03)); m.boite("Or", (porte_x + .4, 1.2, z - .04), (.03, .6, .03)); m.boite("PierreGrise", (porte_x, .05, z - .25), (1.5, .12, .5))
    for x in xs: store(m, x, h - .3, z - .16, w - .06, toile)


def immeuble(m, l=11.0, p=10.0, etages=3, murs="EnduitCreme", nom="CAFÉ DU BUS", laque="LaqueSombre", toile="StoreVert", volets=None, travees=4, comble="Ardoise", graine=1, brique=False, taille=.5):
    """Immeuble de ville, façade vers -Z, centré : une boutique, des étages à balcons, un toit brisé à lucarnes."""
    leger(m); g = random.Random(graine); rez, haut_etage = 3.9, 3.05; h = rez + etages * haut_etage; z0, z1 = -p / 2, p / 2
    m.boite("PierreClaire", (0, rez / 2 + .02, z0 + .38), (l - .1, rez, .1))   # fond clair derrière la vitrine
    for s in (-1, 1): m.boite("PierreClaire", (s * (l / 2 - .22), rez / 2, z0 + .15), (.44, rez, .42))
    devanture(m, l - .9, z0 - .02, nom, laque, toile, taille=taille); m.boite("PierreClaire", (0, rez + .02, z0), (l + .16, .22, .3))
    pas = l / travees; xs = [-l / 2 + pas * (i + .5) for i in range(travees)]; fh, fl = 1.95, 1.12
    trous = [(x, .55 + e * haut_etage, fl, fh) for e in range(etages) for x in xs]; mur(m, murs, (0, rez, z0), l, h - rez, trous)
    for e in range(etages):
        y = rez + .55 + e * haut_etage
        for x in xs:
            fenetre(m, (x, y + fh / 2, z0), fl, fh, volets=volets, soir=g.random() < .5, appui=e == etages - 1)
            for q, r in (((0, fh + .1, 0), (fl + .34, .16, .08)), ((-fl / 2 - .09, fh / 2, 0), (.14, fh, .06)), ((fl / 2 + .09, fh / 2, 0), (.14, fh, .06))):
                if not volets or q[0] == 0: m.boite("PierreClaire", (x + q[0], y + q[1], z0 - r[2] / 2), r)
            if 0 < e < etages - 1 or etages < 3: garde_corps(m, x, y, z0 - .1, fl + .1, .9)
        if e == 0 and etages >= 3: garde_corps(m, 0, y - .02, z0 - .75, l - .7, .95, .75)
        if e: m.boite("PierreClaire", (0, y - .42, z0 - .02), (l + .06, .12, .1))
    mur(m, murs, (0, 0, z1), l, h, [(x, rez + .7 + e * haut_etage, .95, 1.4) for e in range(etages) for x in xs[::2]], sens=1)
    for e in range(etages):
        for x in xs[::2]: fenetre(m, (x, rez + 1.4 + e * haut_etage, z1), .95, 1.4, sens=1, soir=g.random() < .4)
    for s in (-1, 1):
        cotes = [(u, rez + .7 + e * haut_etage, .9, 1.4) for e in range(etages) for u in (-p * .2, p * .22)]; mur(m, murs, (s * l / 2, 0, 0), p - .4, h, cotes, "x", s)
        for u, y, w, k in cotes: fenetre(m, (s * l / 2, y + k / 2, u), w, k, "x", s, soir=g.random() < .4)
        for i in range(int(h / .62)): m.boite("PierreClaire", (s * (l / 2 - .2), .3 + i * .62, z0 - .03), (.52 if i % 2 else .36, .56, .08)) if i * .62 > rez - .2 else None
    corniche(m, l, p, h)
    y = h + .27; b, r, t = 2.15, .75, .7   # brisis presque droit, puis terrasson de zinc
    if comble:
        for (a, c), (d, e) in ((((-l / 2, z0), (l / 2, z0)), ((l / 2 - r, z0 + r), (-l / 2 + r, z0 + r))), (((l / 2, z1), (-l / 2, z1)), ((-l / 2 + r, z1 - r), (l / 2 - r, z1 - r))), (((-l / 2, z1), (-l / 2, z0)), ((-l / 2 + r, z0 + r), (-l / 2 + r, z1 - r))), (((l / 2, z0), (l / 2, z1)), ((l / 2 - r, z1 - r), (l / 2 - r, z0 + r)))):
            dalle(m, comble, (a[0], y, a[1]), (c[0], y, c[1]), (d[0], y + b, d[1]), (e[0], y + b, e[1]), .12)
        q = [(-l / 2 + r - .06, z0 + r - .06), (l / 2 - r + .06, z0 + r - .06), (l / 2 - r + .06, z1 - r + .06), (-l / 2 + r - .06, z1 - r + .06)]; f = [(-l / 2 + 2.4, 0), (l / 2 - 2.4, 0)]
        for i, j, a, c in ((0, 1, 1, 0), (2, 3, 0, 1)): dalle(m, "Zinc", (q[i][0], y + b, q[i][1]), (q[j][0], y + b, q[j][1]), (f[a][0], y + b + t, f[a][1]), (f[c][0], y + b + t, f[c][1]), .08)
        for i, j, a in ((1, 2, 1), (3, 0, 0)): dalle(m, "Zinc", (q[i][0], y + b, q[i][1]), (q[j][0], y + b, q[j][1]), (f[a][0], y + b + t, f[a][1] + .01), (f[a][0], y + b + t, f[a][1] - .01), .08)
        for x in xs[(travees % 2 == 0) * 0::1 if travees < 5 else 2]: lucarne(m, (x, y + .1, z0 + .16), "PierreClaire", "Zinc", 1.25, 1.35, 1.2, g.random() < .6)
        for s in (-1, 1): cheminee(m, s * (l / 2 - .7), g.uniform(-1.5, 1.8), y + .4, y + b + t + .9, "BriqueClaire" if not brique else "Brique")
    else:   # toit plat des immeubles modernes
        m.boite("Graviers", (0, h + .3, 0), (l - .2, .1, p - .2)); [m.boite("Zinc", (0, h + .55, s * (p / 2 - .05)), (l, .5, .1)) for s in (-1, 1)]; [m.boite("Zinc", (s * (l / 2 - .05), h + .55, 0), (.1, .5, p)) for s in (-1, 1)]
        m.boite("EnduitBlanc", (l * .22, h + 1.3, 1.2), (2.6, 2.1, 2.4)); m.boite("BardageSombre", (-l * .2, h + .9, .8), (2.2, 1.0, 1.5)); [m.cyl("Fonte", (-l * .2 + d, h + 1.42, .8), .42, .08, "y", 28) for d in (-.55, .55)]


def cinema(m, l=14.0, p=14.0):
    """Cinéma années 30 : fronton arrondi, marquise à ampoules, affiches et enseigne verticale."""
    leger(m); h, z0 = 10.4, -p / 2; mur(m, "EnduitRose", (0, 0, z0), l, h, ((0, .1, 7.2, 3.1), (0, 5.4, 5.6, 2.6))); mur(m, "EnduitRose", (0, 0, p / 2), l, h, sens=1)
    for s in (-1, 1): mur(m, "EnduitRose", (s * l / 2, 0, 0), p - .4, h, (), "x", s); m.boite("LaqueRouge", (s * (l / 2 - .3), h / 2, z0 - .06), (.6, h, .2)); [m.boite("PierreClaire", (s * (4.15 + i * .34), 6.6 + i * .1, z0 - .1), (.16, 6.4 + i * .5 - 3.2, .22)) for i in range(4)]
    m.boite("Graviers", (0, h - .1, .1), (l - .2, .1, p - .3)); corniche(m, l, p, h, "LaqueRouge", .16)
    # Fronton en gradins
    for i, (w, k) in enumerate(((9.0, .7), (6.6, .7), (4.2, .7))): m.boite("EnduitRose", (0, h + .27 + i * .7 + k / 2, z0 + .3), (w, k, .6)); m.boite("LaqueRouge", (0, h + .27 + i * .7 + k, z0 + .28), (w + .12, .08, .72))
    m.texte("LaqueRouge", "LE PIXEL", (0, h + .98, z0 - .012), 1.25)
    m.boite("VitreSoir", (0, 6.7, z0 + .1), (5.6, 2.6, .03)); [m.boite("LaqueRouge", (x, 6.7, z0 + .04), (.1, 2.6, .12)) for x in (-2.8, -1.4, 0, 1.4, 2.8)]; [m.boite("LaqueRouge", (0, y, z0 + .04), (5.7, .1, .12)) for y in (5.4, 6.7, 8.0)]
    # Hall : portes vitrées et guichet
    m.boite("LaqueSombre", (0, 1.65, z0 + 1.7), (7.2, 3.1, .1)); m.boite("Soubassement", (0, .06, z0 + .75), (7.2, .12, 1.9))
    for x in (-2.7, -1.55, 1.55, 2.7): m.boite("VitreSoir", (x, 1.35, z0 + 1.6), (1.0, 2.4, .04)); m.boite("Or", (x + .36, 1.25, z0 + 1.54), (.04, .8, .04)); [m.boite("LaqueRouge", (x + s * .53, 1.35, z0 + 1.58), (.06, 2.5, .08)) for s in (-1, 1)]
    m.boite("LaqueRouge", (0, .6, z0 + .9), (1.7, 1.2, 1.0)); m.boite("VitreSoir", (0, 1.7, z0 + .9), (1.6, 1.0, .9)); m.boite("Or", (0, 2.25, z0 + .9), (1.75, .1, 1.05)); m.texte("Etiquette", "CAISSE", (0, .75, z0 + .398), .22)
    # Marquise
    m.boite("LaqueRouge", (0, 3.55, z0 - 1.0), (9.0, .7, 2.0)); m.boite("Cadran", (0, 3.55, z0 - 2.012), (8.6, .5, .03)); m.texte("Puce", "CE SOIR : LA NUIT DES MACHINES", (0, 3.55, z0 - 2.032), .42); m.boite("Cadran", (0, 3.19, z0 - 1.0), (8.7, .02, 1.8))
    for i in range(36): m.cyl("LedAmbre", (-4.4 + i * 8.8 / 35, 3.93, z0 - 1.98), .045, .07, "y", 10); m.cyl("LedAmbre", (-4.4 + i * 8.8 / 35, 3.17, z0 - 1.98), .045, .07, "y", 10)
    # Affiches
    for s in (-1, 1):
        x = s * 5.25; m.boite("Or", (x, 1.75, z0 - .06), (1.7, 2.4, .1)); m.boite("Nuit" if s < 0 else "Corail", (x, 1.75, z0 - .115), (1.5, 2.2, .02)); m.texte("Etiquette", "ROBOT 9" if s < 0 else "CUIVRE", (x, 2.5, z0 - .128), .26); m.cyl("Or" if s < 0 else "Nuit", (x, 1.55, z0 - .13), .46, .02, "z", 40); m.boite("Puce" if s < 0 else "Or", (x, 1.55, z0 - .145), (.42, .42, .02))
    # Enseigne verticale
    m.boite("LaqueRouge", (l / 2 - .3, 7.4, z0 - .95), (.36, 4.6, 1.5)); [m.boite("LedAmbre", (l / 2 - .3, 7.4, z0 - .95 + d * .77), (.12, 4.6, .03)) for d in (-1, 1)]
    for i, q in enumerate("CINÉ"):
        for s, face in ((-1, "-x"), (1, "x")):
            try: m.texte("Cadran", q, (l / 2 - .3 + s * .19, 9.0 - i * 1.06, z0 - .95), .95, face)
            except Exception: pass


def mairie(m, l=20.0, p=11.0):
    """Hôtel de ville : perron, colonnes, balcon d'honneur, beffroi à quatre cadrans."""
    leger(m); z0, h = -p / 2, 9.4; g = random.Random(4); xs = [-8.4, -6.0, 6.0, 8.4]; mil = [-2.6, 0, 2.6]
    trous = [(x, y, 1.3, k) for x in xs for y, k in ((1.3, 2.3), (5.4, 2.6))] + [(x, .7, 1.5, 3.2) for x in mil] + [(x, 5.2, 1.5, 2.9) for x in mil]; mur(m, "PierreClaire", (0, 0, z0), l, h, trous)
    for x, y, w, k in trous:
        if y != .7: fenetre(m, (x, y + k / 2, z0), w, k, soir=g.random() < .7); m.boite("EnduitBlanc", (x, y + k + .14, z0 - .08), (w + .5, .2, .2)); [m.boite("EnduitBlanc", (x + s * (w / 2 + .14), y + k / 2, z0 - .04), (.2, k, .1)) for s in (-1, 1)]
    for x in mil: porte(m, (x, .7, z0), 1.5, 3.1, mat="PorteBois")
    mur(m, "PierreClaire", (0, 0, p / 2), l, h, sens=1); [mur(m, "PierreClaire", (s * l / 2, 0, 0), p - .4, h, ((-2.4, 1.3, 1.2, 2.3), (2.4, 1.3, 1.2, 2.3), (-2.4, 5.4, 1.2, 2.6), (2.4, 5.4, 1.2, 2.6)), "x", s) for s in (-1, 1)]
    for s in (-1, 1): [fenetre(m, (s * l / 2, y + k / 2, u), 1.2, k, "x", s, soir=g.random() < .6) for u in (-2.4, 2.4) for y, k in ((1.3, 2.3), (5.4, 2.6))]
    m.boite("Soubassement", (0, .35, z0 - .05), (l + .2, .7, .2)); m.boite("EnduitBlanc", (0, 4.75, z0 - .03), (l + .12, .26, .16))
    # Perron, colonnes et balcon
    for i in range(5): m.boite("PierreGrise", (0, .07 + i * .14, z0 - 2.9 + i * .17), (9.6 - i * .3, .14, 1.6))
    m.boite("PierreGrise", (0, .35, z0 - 1.1), (8.4, .7, 2.2))
    for x in (-3.9, -1.3, 1.3, 3.9):
        m.boite("EnduitBlanc", (x, .82, z0 - 1.8), (.62, .24, .62)); m.cyl("EnduitBlanc", (x, 2.6, z0 - 1.8), .24, 3.4, "y", 26, r2=.2); m.anneau("EnduitBlanc", (x, 1.0, z0 - 1.8), .2, .3, .1, "y", 26); m.boite("EnduitBlanc", (x, 4.38, z0 - 1.8), (.6, .18, .6))
    m.boite("EnduitBlanc", (0, 4.68, z0 - 1.05), (8.8, .42, 2.1)); m.texte("LaqueSombre", "HÔTEL DE VILLE", (0, 4.6, z0 - 2.112), .4); garde_corps(m, 0, 4.92, z0 - 2.0, 8.5, 1.0); [garde_corps(m, 0, 4.92, z0 - 2.0, .1, 1.0, 0) for _ in ()]
    for s in (-1, 1): m.boite("Fonte", (s * 4.25, 5.92, z0 - 1.0), (.035, .035, 2.0)); [m.boite("Fonte", (s * 4.25, 5.42, z0 - 2.0 + k * .2), (.014, 1.0, .014)) for k in range(1, 10)]
    for s, q in ((-1, "JeuBleu"), (0, "Etiquette"), (1, "JeuRouge")): m.tuyau("Alu", [(s * .5, 5.4, z0 - 1.9), (s * 1.2, 6.9, z0 - 2.6), (s * 1.5, 7.6, z0 - 2.9)], .025); m.boite(q, (s * 1.32, 6.75, z0 - 2.75), (.5, .9, .02))
    corniche(m, l, p, h, "EnduitBlanc", .3); y = h + .27; toit(m, "Ardoise", -l / 2, l / 2, z0, p / 2, y, 34, .1, "PierreClaire")
    # Beffroi
    w = 3.6; cz = z0 + 2.2; m.boite("PierreClaire", (0, y + 3.2, cz), (w, 6.4, w)); [m.boite("EnduitBlanc", (sx * w / 2, y + 3.2, cz + sz * w / 2), (.34, 6.4, .34)) for sx in (-1, 1) for sz in (-1, 1)]; m.boite("EnduitBlanc", (0, y + 6.5, cz), (w + .7, .3, w + .7)); m.boite("EnduitBlanc", (0, y + 2.6, cz), (w + .3, .16, w + .3))
    for axe, s in (("z", -1), ("z", 1), ("x", -1), ("x", 1)):
        q = lambda u, v, d: (u, y + 4.6 + v, cz + s * (w / 2 + d)) if axe == "z" else (s * (w / 2 + d), y + 4.6 + v, cz + u)
        m.cyl("Cadran", q(0, 0, .04), 1.18, .06, axe, 56); m.anneau("LaqueSombre", q(0, 0, .06), 1.16, 1.32, .12, axe, 56)
        for i in range(12): a = i * math.pi / 6; r = 1.0; m.boite("LaqueSombre", q(r * math.sin(a), r * math.cos(a), .08), ((.07, .2, .02) if i % 6 == 0 else (.2, .07, .02) if i % 3 == 0 else (.08, .08, .02)) if axe == "z" else ((.02, .2, .07) if i % 6 == 0 else (.02, .07, .2) if i % 3 == 0 else (.02, .08, .08)))
        for a, r, e in ((-.9, .62, .07), (1.05, .88, .045)):   # dix heures dix
            m.tuyau("LaqueSombre", [q(-.12 * math.sin(a), -.12 * math.cos(a), .1), q(r * math.sin(a), r * math.cos(a), .1)], e * .6)
    y += 6.65
    for sx in (-1, 1):
        for sz in (-1, 1): m.boite("EnduitBlanc", (sx * 1.25, y + 1.0, cz + sz * 1.25), (.4, 2.0, .4))
    m.cyl("Or", (0, y + .95, cz), .62, 1.0, "y", 36, r2=.3); m.boite("EnduitBlanc", (0, y + 2.1, cz), (3.3, .24, 3.3)); k = 1.75
    for a, b in (((-k, -k), (k, -k)), ((k, -k), (k, k)), ((k, k), (-k, k)), ((-k, k), (-k, -k))): dalle(m, "Ardoise", (a[0], y + 2.2, cz + a[1]), (b[0], y + 2.2, cz + b[1]), (b[0] * .03, y + 6.2, cz + b[1] * .03), (a[0] * .03, y + 6.2, cz + a[1] * .03), .06)
    m.cyl("Or", (0, y + 6.7, cz), .05, 1.2, "y", 12); m.cyl("Or", (0, y + 6.4, cz), .16, .16, "y", 20)


def puce_geante(m):
    """La fontaine de la place : une puce dorée géante, posée en équilibre sur l'eau."""
    m.cyl("PierreGrise", (0, .12, 0), 4.6, .24, "y", 72, biseau=.04); m.anneau("PierreGrise", (0, .5, 0), 3.6, 4.05, .62, "y", 72); m.anneau("PierreClaire", (0, .84, 0), 3.52, 4.13, .08, "y", 72); m.cyl("EauVive", (0, .62, 0), 3.62, .06, "y", 72)
    m.cyl("PierreGrise", (0, .9, 0), .8, 1.4, "y", 40, r2=.5, biseau=.03); r = Matrix.Rotation(math.radians(45), 3, "Y"); y = 3.5; t = 2.5
    def bloc(mat, c, d, b=.02): p = r @ Vector((c[0], -c[2], c[1])); m.boite(mat, (p.x, y + p.z, -p.y), d, b, rot=r)
    # Boîtier sombre, capot doré et pattes, tout incliné sur la pointe
    bloc("LaqueSombre", (0, 0, 0), (t, t, .42), .05); bloc("Or", (0, 0, -.26), (t * .7, t * .7, .14), .05); bloc("Or", (0, 0, .26), (t * .7, t * .7, .14), .05); bloc("LedCyan", (0, 0, -.335), (t * .46, .05, .02), .004); bloc("LedCyan", (0, 0, .335), (t * .46, .05, .02), .004); [bloc("LedCyan", (s * t * .23, 0, z), (.05, t * .3, .02), .004) for s in (-1, 1) for z in (-.335, .335)]
    for i in range(7):
        u = (i - 3) * .32
        for s in (-1, 1): bloc("Or", (u, s * (t / 2 + .16), 0), (.13, .36, .09), .012); bloc("Or", (s * (t / 2 + .16), u, 0), (.36, .13, .09), .012)
    for i in range(12):   # jets d'eau
        a = i * math.pi / 6; pts = [(math.cos(a) * (3.3 - k * .29), .64 + 1.25 * math.sin(math.pi * k / 7) ** .8, math.sin(a) * (3.3 - k * .29)) for k in range(8)]; m.tuyau("Glace", pts, .022); m.cyl("Zinc", (math.cos(a) * 3.3, .68, math.sin(a) * 3.3), .05, .1, "y", 14)


def kiosque(m):
    """Kiosque à musique du parc, à huit côtés."""
    r = 3.1; p = [(r * math.cos(math.pi / 8 + i * math.pi / 4), r * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    m.cyl("PierreGrise", (0, .3, 0), r + .35, .6, "y", 8, biseau=.03); m.cyl("Planches", (0, .62, 0), r + .1, .06, "y", 8); [m.boite("PierreGrise", (0, .1 + i * .2, -r - .75 + i * .28), (1.9, .2, .6), .01) for i in range(3)]
    for x, z in p: m.cyl("LaqueVerte", (x, 2.1, z), .07, 2.9, "y", 18, biseau=.01); m.cyl("LaqueVerte", (x, .85, z), .12, .4, "y", 18, r2=.08); m.anneau("Or", (x, 3.3, z), .06, .1, .05, "y", 18); m.cyl("LaqueVerte", (x, 3.5, z), .08, .2, "y", 18, r2=.17)
    for i in range(8):
        a, b = Vector((p[i][0], 0, p[i][1])), Vector((p[(i + 1) % 8][0], 0, p[(i + 1) % 8][1]))
        for y, e in ((3.62, .07), (3.3, .025)): m.tuyau("LaqueVerte", [(a.x, y, a.z), (b.x, y, b.z)], e)
        for k in range(1, 9): q = a.lerp(b, k / 9); m.tuyau("LaqueVerte", [(q.x, 3.3, q.z), (q.x, 3.6, q.z)], .012)
        if (a + b).z > -4:   # pas de garde-corps devant les marches
            for y in (.8, 1.55): m.tuyau("LaqueVerte", [(a.x, y, a.z), (b.x, y, b.z)], .028)
            for k in range(1, 14): q = a.lerp(b, k / 14); m.tuyau("LaqueVerte", [(q.x, .8, q.z), (q.x, 1.55, q.z)], .012)
        k = 1.16; h, c = 3.68, 5.0; bm = bmesh.new()   # pan de toit qui se cintre vers la pointe
        for (u0, y0), (u1, y1) in zip(((k, h), (.72, 4.08), (.42, 4.6), (.16, 5.3)), ((.72, 4.08), (.42, 4.6), (.16, 5.3), (.03, 5.75))): bm.faces.new([bm.verts.new(V(q.x * u, y, q.z * u)) for q, u, y in ((a, u0, y0), (b, u0, y0), (b, u1, y1), (a, u1, y1))])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.05); m._objet(bm, "Zinc", lisse=False)
        m.tuyau("Or", [(a.x * k, h + .02, a.z * k), (b.x * k, h + .02, b.z * k)], .03); q = a.lerp(b, .5); m.cyl("LedAmbre", (q.x, 3.46, q.z), .05, .1, "y", 14)
    m.cyl("Or", (0, 6.0, 0), .03, .7, "y", 12); m.cyl("Or", (0, 5.85, 0), .1, .12, "y", 20)


def portail(m, texte="PARC DES PUCES", l=4.6):
    """Entrée du parc : deux piliers de pierre et une arche de fer forgé."""
    for s in (-1, 1): x = s * l / 2; m.boite("PierreGrise", (x, 1.25, 0), (.62, 2.5, .62), .03); m.boite("PierreClaire", (x, 2.56, 0), (.8, .14, .8), .03); m.boite("PierreClaire", (x, .16, 0), (.76, .32, .76), .03); m.cyl("Lanterne", (x, 2.86, 0), .13, .34, "y", 6, r2=.17); m.cyl("Fonte", (x, 3.1, 0), .22, .16, "y", 6, r2=.04)
    arc = lambda r, h: [(-l / 2 * math.cos(math.pi * i / 24) * r, h + 1.15 * math.sin(math.pi * i / 24), 0) for i in range(25)]; m.tuyau("LaqueVerte", arc(.93, 2.6), .04); m.tuyau("LaqueVerte", arc(.93, 3.2), .04)
    for i in range(1, 24, 2): a, b = arc(.93, 2.6)[i], arc(.93, 3.2)[i]; m.tuyau("LaqueVerte", [a, b], .016)
    m.boite("LaqueVerte", (0, 3.62, -.05), (3.3, .5, .06), .02); m.boite("Or", (0, 3.62, -.045), (3.38, .58, .04), .02); m.texte("Or", texte, (0, 3.62, -.0812), .3)


def balancoire(m):
    for x in (-1.9, 1.9): m.tuyau("JeuRouge", [(x, 0, -1.0), (x, 2.4, 0), (x, 0, 1.0)], .05); m.tuyau("JeuRouge", [(x, .9, -.62), (x, .9, .62)], .03)
    m.tuyau("JeuJaune", [(-2.0, 2.4, 0), (2.0, 2.4, 0)], .055)
    for x, a in ((-.9, .25), (.9, -.18)):
        for s in (-1, 1): m.tuyau("Acier", [(x + s * .24, 2.38, 0), (x + s * .24, .58, a)], .009)
        m.boite("JeuBleu", (x, .55, a), (.54, .05, .24), .02, 3)


def toboggan(m):
    """Tour de jeu à toit pointu, échelle et toboggan."""
    for x in (-.6, .6):
        for z in (-.6, .6): m.cyl("Chene", (x, 1.45, z), .06, 2.9, "y", 18)
    m.boite("Planches", (0, 1.35, 0), (1.3, .08, 1.3), .01); [m.boite("JeuBleu", (s * .62, 1.72, 0), (.05, .6, 1.1), .015) for s in (-1, 1)]
    for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): dalle(m, "JeuRouge", (a[0] * .9, 2.75, a[1] * .9), (b[0] * .9, 2.75, b[1] * .9), (b[0] * .02, 3.7, b[1] * .02), (a[0] * .02, 3.7, a[1] * .02), .05)
    surface(m, "JeuJaune", lambda u, v: ((v - .5) * .56, 1.4 - 1.22 * (u - math.sin(2 * math.pi * u) / (2 * math.pi) * .55) + .12 * abs(2 * v - 1) ** 6, -.62 - 2.5 * u), 26, 12, .03)
    for s in (-1, 1): m.tuyau("JeuJaune", [(s * .3, 1.55 - 1.22 * (u - math.sin(2 * math.pi * u) / (2 * math.pi) * .55), -.62 - 2.5 * u) for u in [i / 16 for i in range(17)]], .035); m.tuyau("JeuRouge", [(s * .26, 0, 1.25), (s * .26, 1.4, .66), (s * .26, 2.1, .62)], .03)
    for i in range(5): y = .22 + i * .25; m.cyl("JeuRouge", (0, y, 1.25 - .59 * y / 1.4), .022, .52, "x", 14)


def bascule(m):
    m.boite("JeuBleu", (0, .28, 0), (.3, .56, .3), .03); m.boite("JeuJaune", (0, .6, 0), (2.8, .07, .24), .02, rot=Matrix.Rotation(math.radians(9), 3, "Y"))
    for s in (-1, 1): m.boite("JeuRouge", (s * 1.18, .68 - s * .185, 0), (.32, .05, .3), .02); m.tuyau("Acier", [(s * .9, .62 - s * .14, -.15), (s * .9, .92 - s * .14, -.12), (s * .9, .92 - s * .14, .12), (s * .9, .62 - s * .14, .15)], .016)


def terrasse(m, toile="StoreRouge"):
    """Table de café, parasol et deux chaises."""
    m.cyl("Fonte", (0, .02, 0), .24, .04, "y", 32, biseau=.008); m.cyl("Fonte", (0, .38, 0), .03, .7, "y", 18); m.cyl("PierreClaire", (0, .74, 0), .38, .035, "y", 48, biseau=.008); m.anneau("Or", (0, .74, 0), .378, .39, .02, "y", 48)
    m.cyl("Chene", (0, 1.4, 0), .022, 1.4, "y", 16); n = 8
    for i in range(n):
        a, b = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n; r = 1.25; q = lambda t, k, y: (math.cos(t) * k, y, math.sin(t) * k); mat = toile if i % 2 == 0 else "ToileBlanche"; dalle(m, mat, q(a, r, 2.02), q(b, r, 2.02), q(b, .03, 2.46), q(a, .03, 2.46), .015); dalle(m, mat, q(a, r, 1.88), q(b, r, 1.88), q(b, r - .01, 2.02), q(a, r - .01, 2.02), .01)
    m.cyl("Chene", (0, 2.5, 0), .035, .1, "y", 16, r2=.01)
    for s in (-1, 1): m.cyl("Ceramique", (s * .16, .79, .06 * s), .032, .055, "y", 20, r2=.04); m.cyl("Cafe", (s * .16, .815, .06 * s), .034, .004, "y", 20); m.cyl("Ceramique", (s * .16, .762, .06 * s), .06, .008, "y", 24)
    for s in (-1, 1):
        x = s * .82; m.cyl("Chene", (x, .45, 0), .2, .03, "y", 32, biseau=.008)
        for a in (.8, 2.35, 3.93, 5.5): m.tuyau("Fonte", [(x + math.cos(a) * .15, .44, math.sin(a) * .15), (x + math.cos(a) * .22, 0, math.sin(a) * .22)], .012)
        m.tuyau("Fonte", [(x + s * .16, .44, -.15), (x + s * .24, .86, -.13), (x + s * .25, .92, 0), (x + s * .24, .86, .13), (x + s * .16, .44, .15)], .012); m.tuyau("Fonte", [(x + s * .2, .66, -.14), (x + s * .22, .68, 0), (x + s * .2, .66, .14)], .01)


def ponton(m, l=4.2):
    """Ponton de bois sur l'étang, vers -Z."""
    for i in range(int(l / .2)): m.boite("Planches", (0, .3, -.1 - i * .2), (1.7, .05, .185), .006)
    for z in (-.2, -l / 2, -l + .1):
        for s in (-1, 1): m.cyl("Ecorce", (s * .82, .22, z), .07, 1.1, "y", 14); m.cyl("Ecorce", (s * .82, .78, z), .078, .04, "y", 14)
    for s in (-1, 1): m.tuyau("Carton", [(s * .82, .66, -.2), (s * .82, .5, -l / 4 - .1), (s * .82, .66, -l / 2), (s * .82, .5, -l * .75), (s * .82, .66, -l + .1)], .02)


def barque(m):
    """Barque et ses deux rames."""
    f = lambda k: lambda u, v: ((v * 2 - 1) * .62 * k * (1 - abs(2 * u - 1) ** 2.6) ** .7, .5 * abs(2 * v - 1) ** 2.4 + .14 * abs(2 * u - 1) ** 3 - .1 + (1 - k), (u - .5) * 3.1 * k); surface(m, "JeuBleu", f(1), 36, 18, .035, False, (0, .4, 0)); surface(m, "Chene", f(.95), 36, 18, .01, False, (0, .4, 0))
    for z, w in ((-.8, .84), (0, 1.12), (.8, .84)): m.boite("Chene", (0, .28, z), (w, .035, .26), .008)
    for s in (-1, 1): m.tuyau("BoisMiel", [(s * .2, .34, -.9), (s * .34, .36, .9)], .02); m.boite("BoisMiel", (s * .36, .36, 1.1), (.13, .02, .46), .008)


def panier(m):
    """Panneau de basket."""
    m.boite("Fonte", (0, .05, .9), (.7, .1, .7), .02); m.tuyau("MatPublic", [(0, .1, .9), (0, 2.6, .9), (0, 3.25, .55), (0, 3.4, .1)], .07); m.boite("Etiquette", (0, 3.45, 0), (1.8, 1.05, .05), .02); m.cadre("JeuRouge", (0, 3.45, -.03), 1.8, 1.05, .05, .02, "z", -1); m.cadre("JeuRouge", (0, 3.3, -.03), .6, .45, .04, .02, "z", -1)
    m.anneau("JeuRouge", (0, 3.05, -.4), .225, .245, .02, "y", 40); m.boite("JeuRouge", (0, 3.05, -.1), (.16, .04, .2), .006)
    for i in range(12): a, b = i * math.pi / 6, (i + 1) * math.pi / 6; [m.tuyau("CableBlanc", [(math.cos(p) * .23, 3.04, -.4 + math.sin(p) * .23), (math.cos(q) * .18, 2.85, -.4 + math.sin(q) * .18), (math.cos(p) * .14, 2.64, -.4 + math.sin(p) * .14)], .005) for p, q in ((a, b), (b, a))]


OBJETS = {
    "rue-immeuble-1": (immeuble, F()),
    "rue-immeuble-2": (immeuble, F(murs="Brique", etages=4, nom="BOULANGERIE", laque="LaqueBleue", toile="StoreBleu", graine=5, brique=True)),
    "rue-immeuble-3": (immeuble, F(murs="EnduitSable", etages=3, nom="LIBRAIRIE", laque="LaqueRouge", toile="StoreRouge", graine=9, volets="VoletVert")),
    "rue-immeuble-4": (immeuble, F(murs="EnduitBlanc", etages=5, nom="BANQUE DU BIT", laque="LaqueSombre", toile="ToileGrise", graine=12, comble=None, travees=5)),
    "rue-immeuble-5": (immeuble, F(murs="BriqueClaire", etages=3, nom="FLEURISTE", laque="LaqueVerte", toile="StoreVert", graine=17)),
    "rue-immeuble-6": (immeuble, F(murs="EnduitBleu", etages=4, nom="PIZZERIA", laque="LaqueRouge", toile="StoreRouge", graine=21)),
    "rue-cinema": (cinema, F()), "rue-mairie": (mairie, F()), "rue-puce-geante": (puce_geante, F()), "rue-kiosque": (kiosque, F()), "rue-portail": (portail, F()), "rue-balancoire": (balancoire, F()), "rue-toboggan": (toboggan, F()), "rue-bascule": (bascule, F()),
    "rue-terrasse-1": (terrasse, F()), "rue-terrasse-2": (terrasse, F(toile="StoreBleu")), "rue-ponton": (ponton, F()), "rue-barque": (barque, F()), "rue-panier": (panier, F()),
}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.55, -1.0, .32) for f, _ in OBJETS.values()}); C.VUES[barque] = C.VUES[ponton] = (.6, -1, .6)

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
