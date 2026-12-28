"""Petit camion à caisse des joueurs : cabine avancée d'une seule coque, caisse à portes battantes. Avant vers +Z."""
import math
from mathutils import Matrix, Vector
from carrosserie import *
import interieur as I
from citadine import galet, P

RAYON, AV, AR = .38, 1.72, -1.38
TAILLE = 1.4   # hauteur du bas des vitres


def bas(cx, cz, v):
    y = .48 + (TAILLE - .48) * v; w = courbe([(0, .93), (.08, .965), (.4, .985), (.62, .99), (.7, .98), (1, .965)], v)
    f = courbe([(0, 2.5), (.08, 2.6), (.25, 2.63), (.5, 2.62), (.8, 2.58), (1, 2.5)], v); z = 1.72 + (cz * (f - 1.72) if cz > 0 else cz * .8) - (.11 * abs(cx) ** 2.4 * cz ** 3 if cz > 0 else 0)
    return cx * (w + .025 * cloche(z, AV, .42) * math.sin(math.pi * min(1, v * 1.25)) ** .6 * abs(cx) ** 4 * (v < .8)), y, z


def pont(s, cx, cz): x, y, z = bas(cx, cz, 1); return x * s, TAILLE + .02 * (1 - s * s), 1.72 + (z - 1.72) * s


def haut(cx, cz, v):
    f = courbe([(0, 2.49), (.5, 2.33), (.85, 2.17), (.95, 2.08), (1, 1.97)], v); w = courbe([(0, .962), (.5, .93), (.85, .895), (.95, .865), (1, .8)], v)
    z = 1.72 + (cz * (f - 1.72) if cz > 0 else cz * (.8 - .08 * max(0, v - .9) * 10)) - (.12 * abs(cx) ** 2.4 * cz ** 3 if cz > 0 else 0); return cx * w, TAILLE + (2.26 - TAILLE) * v, z


def pavillon(s, cx, cz): x, y, z = haut(cx, cz, 1); return x * s, 2.26 + .045 * (1 - abs(x * s / .8) ** 2.4) * (1 - s ** 4), 1.5 + (z - 1.5) * s


def coffrage(m, l, y0, y1, z0, z1):
    """Caisse creuse : plancher de bois, parois à rails d'arrimage, plafonnier."""
    h, p = y1 - y0, z1 - z0; y, z = (y0 + y1) / 2, (z0 + z1) / 2
    m.boite("AutoBlanche", (0, y0 + .03, z), (l * 2, .06, p), .01, 3); m.boite("AutoBlanche", (0, y1 - .025, z), (l * 2, .05, p), .01, 3); m.boite("AutoBlanche", (0, y, z1 - .025), (l * 2, h, .05), .01, 3)
    n = round(l * 2 / .19)
    for i in range(n): m.boite("PlancherBois", ((i + .5 - n / 2) * (l * 1.94 / n), y0 + .064, z), (l * 1.94 / n - .006, .012, p - .06), .002)
    for s in (-1, 1):
        m.boite("AutoBlanche", (s * (l - .02), y, z), (.04, h, p), .01, 3)
        for r in (.32, .62): m.boite("Alu", (s * (l - .046), y0 + h * r, z), (.014, .05, p - .1), .003); [m.boite("Puce", (s * (l - .054), y0 + h * r, z0 + .15 + i * .12), (.002, .016, .05), 0) for i in range(int((p - .2) / .12))]
        m.boite("LedBlanche", (s * .5, y1 - .053, z), (.05, .008, p * .6), .003)
    for r in (.32, .62): m.boite("Alu", (0, y0 + h * r, z1 - .056), (l * 1.9, .05, .014), .003)


def _caisse(m, P, immat):
    """Caisse fermée, portes battantes et groupe froid."""
    # ---- Caisse ----
    l, y0, y1, z0, z1 = 1.04, .72, 2.78, -2.6, .9; coffrage(m, l, y0, y1, z0, z1); m.boite("NoirMetal", (0, y0 - .045, (z0 + z1) / 2), (1.9, .07, z1 - z0 - .06), .006)
    for s in (-1, 1):
        for y in (y0 + .045, y1 - .03): m.boite("Alu", (s * (l + .004), y, (z0 + z1) / 2), (.03, .1, z1 - z0 + .02), .006); [m.cyl("Acier", (s * (l + .021), y, z0 + .1 + i * .3), .006, .004, "x", 8) for i in range(12)]
        for z in (z0 + .02, z1 - .02): m.boite("Alu", (s * (l + .002), (y0 + y1) / 2, z), (.036, y1 - y0, .07), .012, 3)
        for i in range(11): m.boite("AutoBlanche", (s * (l + .003), (y0 + y1) / 2, z0 + .3 + i * .29), (.012, y1 - y0 - .24, .05), .004)
        m.boite("Laque", (s * (l + .007), 1.06, (z0 + z1) / 2), (.008, .3, z1 - z0 - .18), .002); m.boite(P, (s * (l + .007), 1.27, (z0 + z1) / 2), (.008, .05, z1 - z0 - .18), .002)
        for z in (-2.3, -1.0, .3): m.boite("Clignotant", (s * (l + .012), y0 + .1, z), (.014, .03, .09), .006, 3)
        for y in (y0 + .1, y1 - .1): m.boite("FeuRouge" if y < 2 else "Clignotant", (s * (l - .1), y, z0 - .012), (.09, .05, .02), .008, 3)
    # Portes arrière : cadres, charnières, barres de fermeture
    for s in (-1, 1):
        k = len(m.formes)
        m.boite("AutoBlanche", (s * .505, (y0 + y1) / 2 + .02, z0 - .018), (1.0, 1.98, .034), .008, 3); m.tuyau("Acier", [(s * .3, y0 + .1, z0 - .055), (s * .3, 1.7, z0 - .055), (s * .3, y1 - .06, z0 - .055)], .014)
        for y in (y0 + .16, 1.2, 2.2, y1 - .14): m.boite("Alu", (s * .3, y, z0 - .042), (.07, .06, .03), .008, 3)
        for y in (.95, 1.5, 2.05, 2.6): m.boite("Alu", (s * .93, y, z0 - .04), (.19, .055, .014), .005, 3); m.cyl("Acier", (s * 1.03, y, z0 - .03), .016, .09, "y", 16)
        m.boite("Acier", (s * .3 - s * .1, 1.32, z0 - .075), (.24, .035, .018), .006, 3); m.boite("Corail", (s * .13, 1.32, z0 - .078), (.09, .042, .026), .01, 3)
        m.boite("BandeReflet", (s * .505, .86, z0 - .037), (.9, .04, .002), 0); m.boite("Caoutchouc", (s * .006, 1.77, z0 - .02), (.01, 1.94, .036), .002); I.piece(m, "PorteG" if s < 0 else "PorteD", (s * 1.03, 1.75, z0 - .03), m.formes[k:])
        m.boite("Noir", (s * .8, .55, -2.6), (.34, .16, .05), .02, 3); m.boite("FeuRouge", (s * .86, .55, -2.63), (.13, .11, .02), .01, 3); m.boite("Clignotant", (s * .75, .58, -2.63), (.07, .05, .02), .008, 3); m.boite("LedBlanche", (s * .75, .52, -2.63), (.07, .04, .02), .008, 3)
    m.boite("NoirMetal", (0, .44, -2.58), (1.9, .09, .09), .012, 3); m.boite("NoirMetal", (0, .58, -2.56), (1.2, .16, .03), .006); immat(-2.59, .585, -1)
    for s in (-1, 1):
        k = len(m.formes); m.texte("Laque", "CIRCUIT BLEU", (0, 0, 0), .3, "-z", .002)
        for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((s * (l + .012), 1.95, -.85))) @ Matrix.Rotation(math.pi / 2 * (1 if s > 0 else -1), 4, "Z"))
    # Groupe froid et déflecteur au-dessus de la cabine
    surface(m, P, lambda u, v: ((u * 2 - 1) * (.72 + .18 * v), 2.31 + .4 * math.sin(v * math.pi / 2) ** 1.4, 1.95 - .85 * v - .1 * abs(u * 2 - 1) ** 3 * (1 - v)), 22, 12, .02)


def camion(m, P=P, caisse=True):
    """Sans « caisse », il reste la cabine, le châssis et les roues : la déneigeuse part de là."""
    lerp = lambda p, q: (lambda u: (p[0] + (q[0] - p[0]) * u, p[1] + (q[1] - p[1]) * u))
    # ---- Cabine, bas ----
    A = Coque(bas, pont, .24, 180); bm = A.maillage([i / 180 for i in range(180)], [0, .03, .07, .13] + [.2 + .06 * i for i in range(8)] + [.66, .7, .74, .8, .87, .94, 1], 6); pose = Pose(bm); corps = m._objet(bm, P, []); trous = []
    def loger(b, h, prof, nu=22, nv=6, mat="Noir"): g = pose.nappe("z+", (b, h), nu, nv); trous.append(poche(m, mat, g, prof)); return g
    phares = {s: loger(lambda u, s=s: (s * (.5 + .4 * u), .8 + .01 * u), lambda u, s=s: (s * (.48 + .425 * u), .99 + .03 * u), .09) for s in (-1, 1)}
    calandre = loger(lerp((-.43, .8), (.43, .8)), lerp((-.45, 1.16), (.45, 1.16)), .06); bouche = loger(lerp((-.5, .56), (.5, .56)), lerp((-.53, .69), (.53, .69)), .06)
    brume = {s: loger(lambda u, s=s: (s * (.62 + .22 * u), .57), lambda u, s=s: (s * (.61 + .235 * u), .69), .05, 12) for s in (-1, 1)}
    for s in (-1, 1): t = []; m.cyl("Puce", (s * .9, RAYON, AV), RAYON + .07, .52, "x", 64, cible=t); trous.append(t[0])
    I.creux(m, trous, (0, 1.26, 1.66), (1.8, .74, 1.24))
    creuser(corps, trous, True); m.formes.append(corps)
    # ---- Cabine, haut et vitres ----
    H = Coque(haut, pavillon, .16, 128)
    pare = (H.u_de(.5, 0, .845, (.08, .25)), H.u_de(.5, 0, -.845, (.25, .42))); vitres = [(*pare, .04, .87)]; cotes = {}
    for s, z in ((1, (-.2, .2)), (-1, (.3, .7))): q = sorted((H.u_de(.4, 2, 2.14, z), H.u_de(.4, 2, 1.28, z))); cotes[s] = q; vitres.append((*q, .05, .84))
    us = sorted({round(u % 1, 6) for u in [i / 128 for i in range(128)] + [x for w in vitres for x in w[:2]]}); vs = [0, .04, .05, .15, .3, .45, .6, .75, .84, .87, .91, .95, .98, 1]; dans = lambda u, a, b: any(a <= u + k <= b for k in (-1, 0, 1))
    bm = H.maillage(us, vs, 8, lambda u, v: not any(dans(u, a, b) and c < v < d for a, b, c, d in vitres), False); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.025); I.garnir(m._objet(bm, P), (0, 1.8, 1.6))
    def nappe(a, b, c, d, nu, nv): return [[(Vector(H.point(a + (b - a) * i / nu, c + (d - c) * j / nv)), H.normale(a + (b - a) * i / nu, c + (d - c) * j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]
    for w in vitres: g = nappe(*w, 24, 8); plaque(m, "VerreAuto", g, -.008); tube(m, "Noir", bord_nappe(g, -.002), .011, True, 6)
    tube(m, "Noir", [Vector(H.point(i / 90, .0)) + H.normale(i / 90, .01) * -.002 for i in range(90)], .008, True, 6)
    # Visière, feux de toit, balais, poignées de maintien
    surface(m, "VerreAuto", lambda u, v: ((u * 2 - 1) * (.86 - .03 * v), 2.13 + .1 * v, 2.27 - .13 * v - .13 * abs(u * 2 - 1) ** 2.6), 26, 4, .012); [m.boite("Clignotant", (x, 2.285, 1.93), (.1, .035, .05), .012, 3) for x in (-.55, -.18, .18, .55)]
    for x0, x1 in ((-.72, -.08), (.02, .66)): a, b = Vector((x0, 1.455, 2.49)), Vector((x1, 1.49, 2.52)); tube(m, "Noir", [a.lerp(b, i / 10) + Vector((0, .02 * i / 10, .02 * math.sin(math.pi * i / 10) - .05 * abs(x0 + (x1 - x0) * i / 10) ** 3)) for i in range(11)], .009, False, 6)
    # ---- Jeux, poignées, marchepieds, rétroviseurs ----
    trait = lambda vue, pts, r=.004: tube(m, "Puce", pose.ligne(vue, pts, -.001), r, False, 6)
    for s in (-1, 1):
        vue = "x+" if s > 0 else "x-"
        trait(vue, arrondi([(1.16, 1.39), (1.16, .56), (1.3, .56), (1.34, .86), (1.62, .98), (2.14, .98), (2.2, 1.39)], .07)[1:-1]); trait(vue, [(1.02, .72), (1.16, .72)])
        g = pose.nappe(vue, (lerp((1.36, 1.2), (1.2, 1.2)), lerp((1.36, 1.26), (1.2, 1.26))), 8, 4); plaque(m, "Puce", g, .001); p, n = pose.sur(vue, 1.28, 1.23); tube(m, "Noir", [p + n * .016 + Vector((0, 0, d)) for d in (.075, .04, 0, -.04, -.075)], .013, False, 10)
        m.boite("Clignotant", tuple(pose.sur(vue, 2.28, 1.12, .004)[0]), (.012, .04, .1), .005, 3)
        m.boite("Noir", (s * .93, .45, 1.24), (.17, .035, .3), .012, 3); [m.boite("Alu", (s * .93, .47, 1.14 + i * .05), (.14, .006, .012), .002) for i in range(5)]; m.boite("Noir", (s * .9, .3, 1.24), (.17, .03, .28), .01, 3); [m.tuyau("Noir", [(s * .86, .48, z), (s * .87, .3, z)], .012) for z in (1.13, 1.35)]
        arc = [pose.sur(vue, AV + math.cos(a) * (RAYON + .072), RAYON + math.sin(a) * (RAYON + .072))[0] for a in [math.radians(8 + 164 * i / 36) for i in range(37)]]; tube(m, "Noir", arc, .024, False, 10)
        m.tuyau("Noir", [(s * .94, 1.46, 2.2), (s * 1.08, 1.5, 2.24), (s * 1.14, 1.62, 2.25)], .014); m.tuyau("Noir", [(s * .9, 2.02, 2.1), (s * 1.08, 2.02, 2.2), (s * 1.14, 1.94, 2.25)], .014)
        galet(m, "Noir", (s * 1.15, 1.78, 2.26), (.24, .42, .13), .5); m.boite("Miroir", (s * 1.15, 1.84, 2.193), (.19, .24, .006), .02, 4); m.boite("Miroir", (s * 1.15, 1.64, 2.193), (.19, .11, .006), .02, 4); m.boite("Clignotant", (s * 1.2, 1.78, 2.325), (.09, .016, .01), .004, 3)
    # ---- Optiques ----
    for s, g in phares.items():
        plaque(m, "VerrePhare", g, .002); tube(m, "Noir", bord_nappe(g, -.002), .008, True, 6); at = lambda u, v, e: (lambda i: g[i][0][0].lerp(g[i][-1][0], v) + g[i][3][1] * e)(round(u * 22))
        for u in (.22, .55): c = at(u, .5, -.045); m.cyl("Chrome", tuple(c), .062, .04, "z", 40, biseau=.006); m.cyl("Puce", tuple(c + Vector((0, 0, .019))), .052, .006, "z", 36); galet(m, "PhareFourgon", tuple(c + Vector((0, 0, .018))), (.094, .094, .04), 1.0)
        tube(m, "PhareFourgon", [at(.05 + .9 * i / 20, .92, -.012) for i in range(21)] + [at(.95, .92 - .8 * i / 6, -.012) for i in range(7)], .009, False, 8); [m.boite("Clignotant", tuple(at(.8, .2 + .13 * k, -.02)), (.07, .014, .01), .003, 2) for k in range(5)]
    for s, g in brume.items(): tube(m, "Noir", bord_nappe(g), .009, True, 6); c = sum((r[3][0] for r in g), Vector()) / len(g); m.cyl("Chrome", (c.x, c.y, c.z - .02), .046, .03, "z", 32, biseau=.005); galet(m, "PhareFourgon", (c.x, c.y, c.z - .005), (.074, .074, .024), 1.0)
    # ---- Calandre ----
    tube(m, "Chrome", bord_nappe(calandre), .009, True, 8)
    for i in range(6): y = .83 + i * .055; tube(m, "Noir" if i % 2 else "Laque", [pose.sur("z+", x / 12 * (.42 + (y - .8) * .05), y, -.022)[0] for x in range(-12, 13)], .014, False, 8, 1.6)
    p = pose.sur("z+", 0, 1.0)[0]; m.boite("Chrome", (0, 1.0, p.z + .004), (.3, .1, .014), .02, 4); m.texte("Puce", "TRANSVY", (0, 1.0, p.z + .0112), .055, "z"); [tube(m, "Noir", [pose.sur("z+", x / 12 * .5, y, -.02)[0] for x in range(-12, 13)], .008, False, 6) for y in (.6, .645)]
    def immat(z, y, sens): m.boite("Noir", (0, y, z), (.54, .125, .014), .006, 3); m.boite("Etiquette", (0, y, z + sens * .007), (.52, .11, .006), .004, 3); [m.boite("Bleu", (d * .241, y, z + sens * .0105), (.034, .106, .001), 0) for d in (-1, 1)]; m.texte("Puce", "CB-204-AI", (0, y, z + sens * .0112), .088, "-z" if sens < 0 else "z")
    immat(pose.sur("z+", 0, .74)[0].z + .01, .745, 1)
    # ---- Châssis ----
    for s in (-1, 1):
        m.boite("NoirMetal", (s * .4, .6, -.4), (.08, .17, 4.3), .008); [m.cyl("Acier", (s * .443, .6 + d, -2.2 + i * .42), .011, .012, "x", 6) for i in range(8) for d in (-.05, .05)]
        # Protection latérale et garde-boue
        for y in (.42, .62): m.boite("Alu", (s * .96, y, .1), (.03, .09, 1.55), .008)
        for z in (-.55, .1, .75): m.boite("NoirMetal", (s * .93, .55, z), (.03, .34, .05), .004)
        surface(m, "Noir", lambda u, v, s=s: (lambda a: (s * (.74 + .3 * v), RAYON + math.sin(a) * (RAYON + .09), AR + math.cos(a) * (RAYON + .09)))(math.radians(8 + 164 * u)), 24, 2, .012); m.boite("Caoutchouc", (s * .89, .33, AR - .5), (.28, .32, .012), .003)
        for k in range(5): m.boite("Fonte", (s * .55, .44 + .018 * k, AR), (.07, .012, 1.1 - .17 * k), .003)   # lames de ressort
    m.cyl("NoirMetal", (0, RAYON, AR), .075, 1.4, "x", 24); galet(m, "Fonte", (0, RAYON, AR), (.3, .32, .32), .8); m.cyl("Acier", (0, .42, .1), .035, 2.7, "z", 20); m.cyl("Alu", (-.72, .53, .15), .17, .85, "z", 40, biseau=.03); [m.anneau("Acier", (-.72, .53, z), .168, .177, .04, "z", 40) for z in (-.12, .42)]; m.cyl("Noir", (-.72, .71, .45), .045, .04, "y", 24, biseau=.006)
    m.boite("Noir", (.72, .53, .3), (.34, .26, .5), .02, 3); [m.boite("Puce", (.895, .53, .1 + i * .08), (.004, .16, .02), .003) for i in range(6)]; m.tuyau("Acier", [(.3, .45, 1.2), (.36, .42, 0), (.3, .42, -1.0), (.62, .38, -2.3), (.62, .37, -2.6)], .032)
    for z in (AV, AR):
        for s in (-1, 1): roue(m, (s * .885, RAYON, z), RAYON, .27, s, "tole", rayon=.64)
    if caisse: _caisse(m, P, immat)
    if caisse:
        for s in (-1, 1): m.cyl("NeonVehicule", (s * .82, .36, .1), .016, 1.7, "z", 12)
    # ---- Cabine ----
    I.cabine(m, .895, 2.29, .895, 1.86, 1.5, 1.05, cote=-.47, siege_z=1.36, assise=1.2, inclinaison=40, rayon=.21, ecran=(.3, .17), ceinture=1.4); m.points["Oeil"] = (-.47, 1.89, 1.42)
    surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * .92, 1.495 - .05 * v, 2.0 + .42 * v - .12 * v * (u * 2 - 1) ** 2), 24, 8, .012); m.boite("PlastiqueBord", (0, 2.16, 1.98), (1.5, .1, .2), .03, 4)
    for s in (-1, 1): m.boite("Garniture", (s * .42, 2.09, 1.96), (.5, .014, .16), .006, 3)
