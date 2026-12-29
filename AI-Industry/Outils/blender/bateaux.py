"""Bateaux des îles : la barque à moteur, le hors-bord et le bateau de livraison. Avant vers +Z, la flottaison à y = 0.

Une coque est un vrai plan de formes : quille, bouchain vif et livet, étirés du tableau arrière à l'étrave.
« MasqueEau » est une surface invisible : elle empêche la mer de se voir à l'intérieur de la coque.
"""
import math
import bpy, bmesh
from mathutils import Matrix, Vector
import composants as C
import interieur as I
from carrosserie import tube
from mobilier import _nappe
from quad import arc_lisse

P = "PeintureVehicule"
C.MATERIAUX.update({"Gelcoat": ((236, 238, 238), 0, .28, 0), "Antifouling": ((112, 28, 30), 0, .72, 0), "Teck": ((214, 168, 118), 0, .74, 0), "TeckSombre": ((150, 104, 66), 0, .6, 0), "Corde": ((226, 214, 186), 0, .95, 0),
                    "Toile": ((34, 52, 84), 0, .92, 0), "Inox": ((214, 219, 224), 1, .16, 0), "Bouee": ((236, 92, 34), 0, .5, 0), "MasqueEau": ((0, 0, 0), 0, 1, 0), "JauneCargo": ((244, 184, 40), 0, .5, 0), "PontGris": ((150, 158, 164), 0, .88, 0)})
C.IMAGES.update({"Teck": ("Ext_Planches.jpg", 1.6), "TeckSombre": ("Ext_Planches.jpg", 1.6), "Corde": ("Ext_Enduit.jpg", 2.0)})


def galet(*a, **k):
    from vehicules import galet as g
    return g(*a, **k)


def surface(m, mat, f, nu, nv, epaisseur=0.0, ferme=False, vers=None):
    """Comme mobilier.surface, mais l'épaisseur est vraiment donnée : une tôle plate a deux faces séparées."""
    bm = bmesh.new(); _nappe(bm, f, nu, nv, ferme); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-6); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    if epaisseur: bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=epaisseur)
    ob = m._objet(bm, mat)
    if vers and sum((p.normal * p.area for p in ob.data.polygons), Vector()).dot(Vector((vers[0], vers[2], vers[1]))) < 0: ob.data.flip_normals()
    return ob


def pas_a_pas(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


class Coque:
    """Plan de formes. l : longueur ; b : largeur ; creux : profondeur sous l'eau ; franc : (arrière, avant) hauteur du bord ; fin : 1 = étrave ronde, 2 = effilée."""

    def __init__(self, l, b, creux, franc, arriere=.86, fin=1.6, elance=.7, bouchain=.80, releve=.42, evase=.16):
        self.l, self.b, self.creux, self.franc, self.arriere, self.fin, self.elance, self.bouchain, self.releve, self.evase = l, b, creux, franc, arriere, fin, elance, bouchain, releve, evase

    def demi(self, t):
        large = self.arriere + (1 - self.arriere) * pas_a_pas(0, .42, t)
        return self.b / 2 * large * max(0, 1 - max(0, (t - .42) / .58) ** (self.fin + .6)) ** (.62 if self.fin < 1.5 else .78)

    def livet(self, t): return self.franc[0] + (self.franc[1] - self.franc[0]) * max(0, (t - .15) / .85) ** 1.9
    def quille(self, t): return -self.creux + (self.creux + self.livet(t) * .30) * max(0, (t - .62) / .38) ** 2.3
    def angle(self, t): q, s = self.quille(t), self.livet(t); return q + (s - q) * (self.releve - .1 * (1 - t) + .12 * t * t)

    def z(self, t, y):
        q, s = self.quille(1), self.livet(t); h = min(1, max(0, (y - q) / max(.01, s - q)))
        return -self.l / 2 + self.l * t - self.elance * t ** 5 * (1 - h) ** 1.2 - .05 * (1 - t) ** 8 * (1 - h)

    def point(self, t, v, dedans=0.0):
        """v : 0 à la quille, 0,45 au bouchain, 1 au livet."""
        d, q, a, s = max(0, self.demi(t) - dedans), self.quille(t) + dedans * .8, self.angle(t), self.livet(t); c = d * (self.bouchain - self.evase * t * t)
        if v < .45: u = v / .45; x, y = c * u, q + (a - q) * u + .04 * math.sin(math.pi * u) * self.b / 2
        else: u = (v - .45) / .55; x, y = c + (d - c) * (u ** .72 if t < .6 else u ** (.72 + .7 * (t - .6))), a + (s - a) * u
        return x, y, self.z(t, y) + dedans * max(0, 1 - 6 * t)

    def a_hauteur(self, t, y, dedans=0.0):
        """Demi-largeur de la coque à une hauteur donnée."""
        a, b = 0.0, 1.0
        for _ in range(22):
            m = (a + b) / 2
            if self.point(t, m, dedans)[1] < y: a = m
            else: b = m
        return self.point(t, a, dedans)[0]


def coque(m, c, dedans=.07, interieur="Gelcoat", lisere=True, masque=(.0, .8)):
    n, k = 64, 30; vs = [.45 * i / 12 for i in range(13)] + [.45 + .55 * i / 17 for i in range(1, 18)]; ts = [1 - (1 - i / n) ** 1.35 for i in range(n + 1)]
    def peau(bm, dd, ordre=1):
        g = {}
        for s in (-1, 1):
            for i, t in enumerate(ts):
                for j, v in enumerate(vs): x, y, z = c.point(t, v, dd); g[s, i, j] = bm.verts.new((s * x, z, y))
            for i in range(n):
                for j in range(len(vs) - 1): bm.faces.new([g[s, a, b] for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))])
        for j in range(len(vs) - 1): bm.faces.new([g[a] for a in ((-1, 0, j), (1, 0, j), (1, 0, j + 1), (-1, 0, j + 1))])   # tableau arrière
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=2e-4); return bm
    bm = peau(bmesh.new(), 0); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-5)
    # Carène peinte jusqu'à la flottaison, liseré blanc, puis la couleur choisie.
    for y in (.035, .085): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, y), plane_no=(0, 0, 1))
    ob = m._objet(bm, P); [ob.data.materials.append(C.materiau(x)) for x in ("Antifouling", "Gelcoat")]
    for f in ob.data.polygons: f.material_index = 1 if f.center.z < .035 else 2 if f.center.z < .085 and lisere else 0
    if interieur:
        bm = peau(bmesh.new(), dedans); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-5); ob = m._objet(bm, interieur); ob.data.flip_normals()
    if masque:
        a, b = masque; surface(m, "MasqueEau", lambda u, v: (lambda t: ((v * 2 - 1) * max(.001, c.demi(t) - .02), c.livet(t) - .03, c.z(t, c.livet(t))))(a + (b - a) * u), 24, 2, 0, False, (0, 1, 0))


def bord(c, t0=0.0, t1=1.0, dx=0.0, dy=0.0, n=40, s=1):
    return [(s * max(0, c.demi(t) + dx), c.livet(t) + dy, c.z(t, c.livet(t))) for t in [t0 + (t1 - t0) * i / max(1, n) for i in range(n + 1)]]


def tour(c, dx=0.0, dy=0.0): d = bord(c, 0, 1, dx, dy); return [(-x, y, z) for x, y, z in d] + d[::-1][1:]


def plat_bord(m, c, l=.12, mat="Teck", t0=0.0, t1=1.0, e=.035, dy=.012):
    """Lisse posée sur le livet, d'un bord à l'autre."""
    for s in (-1, 1): surface(m, mat, lambda u, v, s=s: (lambda t: (s * max(0, c.demi(t) + .02 - l * v), c.livet(t) + dy, c.z(t, c.livet(t)) - (.0 if t < .97 else 0)))(t0 + (t1 - t0) * u), 50, 3, e)


def pont(m, c, t0, t1, mat="Teck", bombe=.05, dy=0.0, dedans=.05, e=.03):
    return surface(m, mat, lambda u, v: (lambda t: ((v * 2 - 1) * max(0, c.demi(t) - dedans), c.livet(t) + dy + bombe * (1 - (v * 2 - 1) ** 2) * min(1, c.demi(t) * 2), c.z(t, c.livet(t))))(t0 + (t1 - t0) * u), 30, 14, e)


def plancher(m, c, y, t0, t1, mat="Teck", dedans=.08, e=.02):
    return surface(m, mat, lambda u, v: (lambda t: ((v * 2 - 1) * c.a_hauteur(t, y, dedans), y, c.z(t, y)))(t0 + (t1 - t0) * u), 40, 2, e)


def cloison(m, c, t, y0, y1, mat="Gelcoat", dedans=.07, e=.03):
    z = c.z(t, c.livet(t)); surface(m, mat, lambda u, v: (lambda y: ((u * 2 - 1) * c.a_hauteur(t, y, dedans), y, z))(y0 + (y1 - y0) * v), 2, 14, e)


def taquet(m, x, y, z, a=0.0):
    k = len(m.formes); galet(m, "Inox", (0, .05, 0), (.028, .024, .2), .8); [m.cyl("Inox", (0, .024, d * .035), .011, .05, "y", 14) for d in (-1, 1)]; m.boite("Inox", (0, .004, 0), (.04, .008, .11), .003)
    for o in m.formes[k:]: o.data.transform(Matrix.Translation((x, z, y)) @ Matrix.Rotation(a, 4, "Z"))


def chandelier(m, pts, h=.62, r=.013, filieres=1):
    """Balcon d'inox : une lisse en haut, un pied par point."""
    haut = [(x, y + h, z) for x, y, z in pts]; tube(m, "Inox", arc_lisse(haut, 8), r, False, 12); [tube(m, "Inox", [p, q], r * .86, False, 10) for p, q in zip(pts, haut)]
    for f in range(1, filieres + 1): tube(m, "Inox", arc_lisse([(x, y + h * f / (filieres + 1), z) for x, y, z in pts], 6), r * .5, False, 8)
    [m.cyl("Inox", (x, y + .006, z), .03, .012, "y", 20, biseau=.003) for x, y, z in pts]


def pare_battage(m, x, y, z, h=.5, r=.09, mat="Toile"):
    galet(m, mat, (x, y, z), (r * 2, h, r * 2), .7, 24, 18); [m.cyl("Gelcoat", (x, y + s * h * .47, z), r * .34, .06, "y", 18, biseau=.01) for s in (-1, 1)]; tube(m, "Corde", [(x, y + h * .5, z), (x * .985, y + h * .5 + .3, z)], .008, False, 6)


def glene(m, x, y, z, r=.16, tours=4, fil=.013):
    """Bout lové à plat sur le pont."""
    n = tours * 28; tube(m, "Corde", [(x + math.cos(a) * q, y + fil * (1 + .25 * math.sin(a * 3)), z + math.sin(a) * q) for a, q in [(i / 28 * 2 * math.pi, r - i / n * r * .62) for i in range(n + 1)]], fil, False, 7)


def bouee(m, c, r=.27, axe="z"):
    b = r * .23
    def f(u, v): a, q = u * 2 * math.pi, v * 2 * math.pi; d = r + b * math.cos(q); p = (math.cos(a) * d, math.sin(a) * d, b * .8 * math.sin(q)); return (c[0] + p[0], c[1] + p[1], c[2] + p[2]) if axe == "z" else (c[0] + p[2], c[1] + p[1], c[2] + p[0])
    ob = surface(m, "Bouee", f, 64, 16, 0, True); ob.data.materials.append(C.materiau("Gelcoat")); k = 0 if axe == "z" else 1
    for q in ob.data.polygons:
        a = math.degrees(math.atan2(q.center.z - c[1], (q.center.x - c[0]) if axe == "z" else (q.center.y - c[2]))) % 90
        if 34 < a < 56: q.material_index = 1


def feux(m, c, t=.9, y=.05):
    for s, k in ((-1, "LedRouge"), (1, "LedVerte")): x, h, z = c.demi(t) - .03, c.livet(t) + y, c.z(t, c.livet(t)); galet(m, "Noir", (s * x, h, z), (.06, .06, .13), .5); galet(m, k, (s * (x + .02), h + .004, z + .02), (.04, .04, .08), .6)


def hors_bord(m, x, y, z, k=1.0, capot=P, nom="140"):
    """Moteur hors-bord : capot, fût, pied et hélice. (x, y, z) : la platine en haut du tableau arrière."""
    d = len(m.formes)
    # Capot : une goutte plus large devant, ceinture d'aluminium et prise d'air
    def dessus(u, v): a, b = u * 2 * math.pi, v * math.pi / 2; e = lambda q, w: math.copysign(abs(q) ** w, q); return .165 * e(math.cos(a), .62) * math.cos(b) ** .42 * (1 + .1 * math.sin(a)), .34 + (.36 - .05 * math.sin(a)) * math.sin(b) ** .86, -.31 + .33 * e(math.sin(a), .7) * math.cos(b) ** .4
    surface(m, capot, dessus, 48, 22, 0, True); surface(m, "Noir", lambda u, v: (lambda a, e: ((.168 - .03 * (1 - v)) * e(math.cos(a), .62) * (1 + .1 * math.sin(a)), .19 + .15 * v, -.31 + (.334 - .05 * (1 - v)) * e(math.sin(a), .7)))(u * 2 * math.pi, lambda q, w: math.copysign(abs(q) ** w, q)), 48, 6, 0, True)
    surface(m, "Inox", lambda u, v: (lambda a, e: (.1705 * e(math.cos(a), .62) * (1 + .1 * math.sin(a)), .335 + .014 * v, -.31 + .337 * e(math.sin(a), .7)))(u * 2 * math.pi, lambda q, w: math.copysign(abs(q) ** w, q)), 48, 1, 0, True)
    for i in range(5): m.boite("Puce", (0, .585 - i * .022, -.625 + i * .006), (.2 - i * .006, .009, .03), .003)
    for s in (-1, 1): m.boite("Inox", (s * .1535, .5, -.3), (.012, .02, .3), .004, 3); m.texte("Etiquette", nom, (s * .1665, .425, -.32), .1, "x" if s > 0 else "-x", .002)
    # Fût, plaque anti-ventilation, torpille, aileron, hélice
    surface(m, "Noir", lambda u, v: (lambda a, w: (.06 * math.cos(a) * w, .2 - .74 * v, -.3 + .17 * math.sin(a) * (1 - .22 * v)))(u * 2 * math.pi, 1 - .35 * v), 28, 8, 0, True); m.boite("Noir", (0, -.42, -.35), (.24, .016, .42), .006, 3)
    galet(m, "Noir", (0, -.66, -.3), (.12, .12, .5), .8); surface(m, "Noir", lambda u, v: (lambda a: (.035 * math.cos(a) * (1 - v * .6), -.48 - .34 * v, -.27 + .13 * math.sin(a) * (1 - .45 * v)))(u * 2 * math.pi), 20, 6, 0, True)
    m.cyl("Inox", (0, -.66, -.575), .045, .12, "z", 24, r2=.032)
    for i in range(3):
        a0 = i * 2 * math.pi / 3; surface(m, "Inox", lambda u, v, a0=a0: (lambda a, q: (math.cos(a) * q, -.66 + math.sin(a) * q, -.575 + .085 * (u - .5) * (1 - .3 * v)))(a0 + (u - .5) * 1.5 * math.sin(math.pi * (.18 + .8 * v)) ** .8, .04 + .125 * v), 12, 8, .006)
    # Chaise : presse et vérin
    m.boite("Noir", (0, .02, -.06), (.2, .34, .14), .02, 3); [m.boite("Noir", (s * .085, .05, .02), (.035, .24, .16), .012, 3) for s in (-1, 1)]; tube(m, "Inox", [(0, -.1, -.03), (0, .1, -.16)], .016, False, 14)
    [m.cyl("Inox", (s * .085, .0, .085), .014, .05, "z", 16) for s in (-1, 1)]; tube(m, "Noir", arc_lisse([(.05, .25, -.03), (.09, .32, .12), (.12, .12, .3), (.14, -.1, .42)]), .017, False, 10)
    for o in m.formes[d:]: o.data.transform(Matrix.Translation((x, z, y)) @ Matrix.Scale(k, 4))


def barre(m, c, rayon, angle, nom_roue=True):
    """Barre à roue : jante gainée, branches d'inox et moyeu."""
    k = len(m.formes); m.anneau("CuirSiege", (0, 0, 0), rayon - .026, rayon, .028, "z", 56)
    surface(m, "CuirSiege", lambda u, v: (lambda a, b: (math.cos(a) * (rayon - .013 + .017 * math.cos(b)), math.sin(a) * (rayon - .013 + .017 * math.cos(b)), .017 * math.sin(b)))(u * 2 * math.pi, v * 2 * math.pi), 60, 12, 0, True)
    for i in range(3): a = math.pi / 2 + i * 2 * math.pi / 3; tube(m, "Inox", [(0, 0, .02), (math.cos(a) * rayon * .5, math.sin(a) * rayon * .5, .012), (math.cos(a) * (rayon - .02), math.sin(a) * (rayon - .02), 0)], .009, False, 10)
    galet(m, "Noir", (0, 0, .01), (.09, .09, .05), .7); m.cyl("Inox", (0, 0, -.017), .02, .005, "z", 24, biseau=.001); m.anneau("Corde", (0, rayon - .013, 0), .017, .022, .02, "x", 20)
    formes = m.formes[k:]; I.tourner(formes, c, angle); k = len(m.formes); m.cyl("Noir", (0, 0, .07), .03, .1, "z", 24, biseau=.006); I.tourner(m.formes[k:], c, angle)
    n = Matrix.Rotation(math.radians(-angle), 3, "X") @ Vector((0, 1, 0)); m.points["Volant"] = c; m.points["VolantAxe"] = (c[0], c[1] + n.z * .1, c[2] + n.y * .1); I.piece(m, "Volant", c, formes)


def manette(m, x, y, z):
    m.boite("Noir", (x, y, z), (.07, .13, .15), .02, 3); tube(m, "Inox", [(x - .045, y + .02, z), (x - .06, y + .12, z + .03), (x - .06, y + .19, z + .05)], .009, False, 12); m.cyl("Noir", (x - .04, y + .195, z + .052), .017, .09, "x", 20, biseau=.004); m.boite("LedRouge", (x, y + .07, z - .04), (.02, .008, .02), .003)


def compas(m, x, y, z): m.cyl("Noir", (x, y + .015, z), .055, .03, "y", 32, biseau=.006); galet(m, "VerreAuto", (x, y + .035, z), (.095, .07, .095), 1); m.cyl("Etiquette", (x, y + .034, z), .036, .006, "y", 28)


def extincteur(m, x, y, z): m.cyl("LedRouge" if False else "Corail", (x, y + .14, z), .05, .26, "y", 26, biseau=.02); m.cyl("Noir", (x, y + .29, z), .018, .05, "y", 14); m.boite("Noir", (x, y + .325, z), (.02, .02, .09), .005)


def oeil(m, x, assise, z): m.points["Oeil"] = (x, assise + .927, z)


# ---------- Barque à moteur ----------

BARQUE = Coque(4.7, 1.86, .3, (.52, .82), .84, 1.2, .5, .78, .4, .12)

def barque(m):
    c = BARQUE; coque(m, c, .06, "Gelcoat", masque=(.02, .76)); sol = .12
    plat_bord(m, c, .11, "Teck"); m.boite("Teck", (0, c.livet(0) + .012, -c.l / 2 + .03), (c.demi(0) * 2, .035, .11), .01)
    for s in (-1, 1): tube(m, "TeckSombre", bord(c, 0, .995, .018, -.05, 50, s), .024, False, 10, 1.4); tube(m, "Corde", bord(c, .02, .985, .036, -.115, 50, s), .012, False, 6)
    # Plancher à lattes, membrures
    plancher(m, c, sol, .02, .8, "Teck", .07); [m.boite("Puce", (x, sol + .0115, -.1), (.008, .002, 3.4), 0) for x in (-.4, -.24, -.08, .08, .24, .4)]
    for i in range(9):
        t = .06 + i * .085
        for s in (-1, 1): tube(m, "TeckSombre", [(s * c.point(t, v, .075)[0], max(sol, c.point(t, v, .075)[1]), c.point(t, v, .075)[2]) for v in [.5 + .48 * k / 8 for k in range(9)]], .016, False, 8)
    # Pontage avant, avec sa trappe et le mouillage
    pont(m, c, .77, .985, "Teck", .045, .015, .05); cloison(m, c, .77, sol, c.livet(.77) + .03, "Gelcoat", .06); z = c.z(.86, .7); taquet(m, 0, c.livet(.9) + .07, c.z(.9, c.livet(.9))); glene(m, .0, c.livet(.82) + .065, c.z(.82, .7), .15)
    m.boite("Inox", (0, c.livet(.985) + .035, c.z(.985, c.livet(.98)) - .02), (.09, .03, .2), .01, 3)
    # Bancs : la nage devant, les pilotes au milieu
    def banc(z, y=.42, p=.3):
        t = (z + c.l / 2) / c.l; l = c.a_hauteur(t, y, .07); m.boite("Teck", (0, y, z), (l * 2, .035, p), .01, 3); [m.boite("TeckSombre", (x, (sol + y) / 2, z), (.05, y - sol - .02, p * .7), .006) for x in (-l * .5, l * .5)]; return l
    banc(1.02, .46, .26); zs = -.62; banc(zs, .4, .4)
    for x in (-.36, .36):
        galet(m, "CuirSiege", (x, .46, zs), (.5, .11, .42), .4); galet(m, "Toile", (x, .475, zs), (.36, .1, .34), .42); k = len(m.formes); galet(m, "CuirSiege", (0, .2, 0), (.48, .38, .09), .4); galet(m, "Toile", (0, .2, .012), (.34, .27, .08), .42); [tube(m, "Inox", [(d * .17, -.08, -.02), (d * .17, .3, -.05)], .012, False, 10) for d in (-1, 1)]
        for o in m.formes[k:]: o.data.transform(Matrix.Translation((x, zs - .21, .5)) @ Matrix.Rotation(.18, 4, "X"))
    # Console de pilotage, à gauche
    zc, xc = .2, -.36; m.boite("Gelcoat", (xc, .5, zc + .06), (.56, .76, .26), .05, 4); m.boite("Teck", (xc, .885, zc + .05), (.6, .03, .32), .012, 3); m.boite("Noir", (xc, .16, zc + .05), (.5, .08, .22), .01)
    I.compteurs(m, (xc, .965, zc + .06), 28, .24, .1, False); barre(m, (xc, .8, zc - .15), .155, 22); manette(m, xc + .33, .84, zc); compas(m, xc + .2, .9, zc + .1); oeil(m, xc, .5, zs - .08)
    surface(m, "VerreAuto", lambda u, v: (xc + (u * 2 - 1) * .29, .9 + .26 * v, zc + .19 + .05 * v - .05 * (u * 2 - 1) ** 2), 16, 6, .006); tube(m, "Inox", [(xc + (u / 8 * 2 - 1) * .29, 1.165, zc + .24 - .05 * (u / 8 * 2 - 1) ** 2) for u in range(9)], .009, False, 10)
    extincteur(m, .3, sol, .3); m.boite("Corail", (.55, sol + .13, .32), (.24, .22, .34), .03, 3); m.cyl("Noir", (.55, sol + .26, .4), .03, .04, "y", 16)   # réservoir
    # Espace de chargement : caillebotis, taquets et sangles
    m.boite("TeckSombre", (0, sol + .02, -1.5), (1.06, .03, 1.06), .006); [m.boite("Teck", (-.48 + i * .137, sol + .042, -1.5), (.11, .016, 1.04), .004) for i in range(8)]
    for s in (-1, 1): [m.anneau("Inox", (s * .56, sol + .06, z), .02, .028, .008, "x", 20) for z in (-1.1, -1.9)]
    m.boite("Gelcoat", (0, .42, -c.l / 2 + .15), (.5, .5, .1), .02, 3); hors_bord(m, 0, .56, -c.l / 2 - .06, .92, P, "40")
    for s in (-1, 1): taquet(m, s * (c.demi(.12) - .04), c.livet(.12) + .03, c.z(.12, .5)); taquet(m, s * (c.demi(.62) - .04), c.livet(.62) + .03, c.z(.62, .5)); pare_battage(m, s * (c.demi(.36) + .1), .18, c.z(.36, .5), .4, .075, "Bouee"); m.cyl("NeonVehicule", (s * .55, -.03, -.9), .008, 1.8, "z", 10)
    # Une rame le long du bord, une perche avec son fanion
    tube(m, "Teck", [(.66, .4, -1.9), (.7, .46, .4)], .019, False, 12); m.boite("Teck", (.705, .47, .62), (.022, .14, .5), .01, 3); tube(m, "Inox", [(-.74, .52, -2.24), (-.76, 1.5, -2.38)], .011, False, 10); surface(m, P, lambda u, v: (-.75 + .03 * math.sin(u * 6), 1.46 - .18 * v * (1 - u * .8) - .05 * u, -2.38 - .34 * u), 14, 4, .003); feux(m, c, .87, .06)
    galet(m, "LedBlanche", (-.76, 1.52, -2.385), (.04, .05, .04), .9)


# ---------- Hors-bord ----------

HORSBORD = Coque(6.9, 2.4, .42, (.72, 1.08), .92, 1.8, 1.15, .82, .44, .3)

def horsbord(m):
    c = HORSBORD; coque(m, c, .09, "Gelcoat", masque=(.02, .62)); sol = .2; pont_y = lambda t: c.livet(t) + .02
    # Virures de carène, liston d'inox, bande graphique
    for s in (-1, 1):
        for v in (.17, .31): tube(m, "Antifouling", [(s * c.point(t, v)[0], c.point(t, v)[1] - .008, c.point(t, v)[2]) for t in [.02 + .72 * i / 30 for i in range(31)]], .022, False, 6)
        tube(m, "Noir", bord(c, 0, .998, .012, -.03, 60, s), .032, False, 10, 1.5); tube(m, "Inox", bord(c, 0, .998, .046, -.03, 60, s), .011, False, 8)
        surface(m, "Noir", lambda u, v, s=s: (lambda t: (lambda q: (s * (q[0] + .004), q[1], q[2]))(c.point(t, .62 + .16 * u + (.13 - .11 * u) * (v - .5))))(.05 + .72 * u), 50, 3, .004); surface(m, "Gelcoat", lambda u, v, s=s: (lambda t: (lambda q: (s * (q[0] + .004), q[1], q[2]))(c.point(t, .555 + .15 * u + .022 * (v - .5))))(.05 + .66 * u), 50, 2, .004)
    plancher(m, c, sol, .02, .68, "Teck", .1); [m.boite("Puce", (x * .16, sol + .0115, -1.1), (.007, .002, 4.2), 0) for x in range(-5, 6)]
    # Pont avant long, écoutille, bain de soleil et balcon
    pont(m, c, .6, .996, "Gelcoat", .1, .01, .02, .04); cloison(m, c, .6, sol, c.livet(.6) + .09, "Gelcoat", .09); plat_bord(m, c, .24, "Gelcoat", 0, .62, .045, .012)
    for s in (-1, 1): surface(m, "Toile", lambda u, v, s=s: (lambda t: (s * (.05 + (min(.52, c.demi(t) * .6) - .05) * v), c.livet(t) + .115 + .05 * math.sin(math.pi * u) ** .3 * math.sin(math.pi * v) ** .3, c.z(t, 1)))(.665 + .17 * u), 16, 12, .02)
    m.boite("VerreAuto", (0, c.livet(.89) + .1, c.z(.89, 1)), (.4, .03, .36), .02, 3); m.boite("Inox", (0, c.livet(.89) + .092, c.z(.89, 1)), (.44, .024, .4), .02, 3)
    pts = [bord(c, t, t, -.09, .02, 0, 1)[0] for t in (.66, .76, .85, .925)]; chandelier(m, [(-x, y, z) for x, y, z in pts] + [(0, c.livet(.985) + .02, c.z(.985, 1.05) - .02)] + pts[::-1], .34, .014)
    m.boite("Inox", (0, c.livet(1) + .02, c.z(1, 1.05) - .05), (.12, .035, .3), .012, 3); feux(m, c, .95, .07); taquet(m, 0, c.livet(.955) + .08, c.z(.955, 1.05))
    # Pare-brise galbé et son cadre
    zp = c.z(.6, 1.0) + .16; bas = lambda u: (math.sin((u * 2 - 1) * 1.28) * 1.02, c.livet(.6) + .06 + .05 * math.cos((u * 2 - 1) * 1.4), zp + .2 * math.cos((u * 2 - 1) * 1.28) - .52 * abs(u * 2 - 1) ** 2.6)
    haut = lambda u: (bas(u)[0] * .9, bas(u)[1] + .4 - .12 * abs(u * 2 - 1) ** 3, bas(u)[2] - .3); surface(m, "VerreAuto", lambda u, v: tuple(a + (b - a) * v for a, b in zip(bas(u), haut(u))), 48, 8, .008)
    tube(m, "Noir", [bas(i / 48) for i in range(49)], .018, False, 10); tube(m, "Inox", [haut(i / 48) for i in range(49)], .014, False, 12); [tube(m, "Inox", [bas(u), haut(u)], .012, False, 10) for u in (0, .3, .7, 1)]
    # Tableau de bord, barre, écran
    zc = zp - .42; surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * .98, .62 + .42 * v ** .8, zc - .06 + .1 * v + .34 * v ** 4), 24, 16, .02); m.boite("PlastiqueBord", (0, 1.0, zc + .28), (1.96, .06, .4), .025, 4)
    xc = -.46; I.compteurs(m, (xc, 1.085, zc + .12), 24, .32, .12); I.reperer(m, "Ecran", (.02, 1.1, zc + .13), 24, .27, .15, .012); k = len(m.formes); m.boite("Laque", (0, 0, .004), (.3, .18, .03), .01, 3); I.tourner(m.formes[k:], (.02, 1.1, zc + .13), 24)
    barre(m, (xc, .9, zc - .16), .175, 26); manette(m, -.1, .9, zc - .06); compas(m, xc, 1.17, zc + .22); m.boite("Alu", (.52, .86, zc - .03), (.5, .16, .012), .006, 3); m.boite("Corail", (.52, .86, zc - .038), (.42, .006, .004), .001)
    # Deux baquets, coffre-banquette derrière
    zs = zc - .74
    for x in (xc, -xc): I.siege(m, x, .62, zs, .54, .56, .2, "CuirSiege", "Alcantara", "Corail"); m.cyl("Inox", (x, .38, zs), .055, .36, "y", 28); m.cyl("Inox", (x, sol + .02, zs), .16, .03, "y", 36, biseau=.008)
    oeil(m, xc, .7, zs - .1)
    # Arceau : bandes d'alu, feux et projecteurs
    za = zs - .42
    for s in (-1, 1): m.boite("NoirMetal", (s * (c.demi(.3) - .12), c.livet(.3) + .03, za - .1), (.12, .03, .36), .01)
    for d in (0, -.2): tube(m, P, arc_lisse([(-(c.demi(.3) - .12), c.livet(.3) + .03, za + d), (-.98, 1.5, za - .12 + d), (-.7, 1.86, za - .2 + d), (0, 1.92, za - .22 + d), (.7, 1.86, za - .2 + d), (.98, 1.5, za - .12 + d), (c.demi(.3) - .12, c.livet(.3) + .03, za + d)], 10), .036, False, 16)
    m.boite(P, (0, 1.925, za - .32), (1.1, .035, .3), .015, 3); [m.boite("NoirMetal", (x, 1.98, za - .24), (.16, .07, .05), .015, 3) for x in (-.4, -.2, .2, .4)]; [m.boite("LedBlanche", (x, 1.98, za - .212), (.14, .05, .006), .004) for x in (-.4, -.2, .2, .4)]
    m.cyl("Gelcoat", (0, 2.0, za - .34), .11, .12, "y", 36, r2=.08, biseau=.02); galet(m, "LedBlanche", (0, 2.1, za - .34), (.05, .07, .05), .9); tube(m, "Noir", [(.5, 1.94, za - .36), (.52, 2.9, za - .6)], .006, False, 8)
    # Pont de charge : antidérapant, rails et anneaux
    m.boite("PontGris", (0, sol + .02, -2.28), (1.64, .02, 1.3), .008); [m.boite("Alu", (-.75 + i * .25, sol + .035, -2.28), (.03, .012, 1.28), .003) for i in range(7)]; [m.anneau("Inox", (s * .86, sol + .08, z), .024, .034, .01, "x", 20) for s in (-1, 1) for z in (-1.8, -2.75)]
    # Tableau arrière, échelle, plage et deux moteurs
    m.boite("Gelcoat", (0, .5, -c.l / 2 + .16), (c.demi(0) * 2 - .1, .64, .16), .03, 3); m.boite("Teck", (0, c.livet(0) + .03, -c.l / 2 + .14), (c.demi(0) * 2 - .06, .03, .3), .012, 3); [hors_bord(m, x, .72, -c.l / 2 - .08, 1.12, P, "225") for x in (-.36, .36)]
    for s in (-1, 1): m.boite("Teck", (s * .86, .12, -c.l / 2 - .28), (.44, .04, .6), .014, 3); m.boite("Inox", (s * .86, .09, -c.l / 2 - .28), (.48, .03, .64), .012); taquet(m, s * (c.demi(.1) - .1), c.livet(.1) + .06, c.z(.1, .7)); taquet(m, s * (c.demi(.56) - .1), c.livet(.56) + .06, c.z(.56, .9)); m.cyl("NeonVehicule", (s * .8, -.02, -1.5), .012, 2.6, "z", 10)
    for x in (.76, .96): tube(m, "Inox", [(x, .14, -c.l / 2 - .56), (x, -.5, -c.l / 2 - .6)], .012, False, 10)
    extincteur(m, .95, sol, za + .3); glene(m, -.78, sol + .02, za - .2, .15)


# ---------- Bateau de livraison ----------

CABOTEUR = Coque(10.4, 3.5, .62, (.98, 1.62), .94, 1.1, .9, .86, .4, .16)

def caboteur(m):
    c = CABOTEUR; coque(m, c, .1, "PontGris", masque=(.01, .8)); sol = .42; ch = "Gelcoat"
    # Liston épais, défenses de caoutchouc et pneus d'accostage
    for s in (-1, 1):
        tube(m, "Caoutchouc", bord(c, 0, .998, .03, -.06, 60, s), .062, False, 12); tube(m, "Caoutchouc", [(s * (c.a_hauteur(t, .42 + .3 * t) + .02), .42 + .3 * t, c.z(t, .5)) for t in [i / 40 * .82 for i in range(41)]], .05, False, 10)
        for t in (.08, .24, .4, .56):
            x, z = c.demi(t) + .1, c.z(t, .9); k = len(m.formes); surface(m, "Caoutchouc", lambda u, v: (lambda a, b: (.1 * math.sin(b), (.24 + .1 * math.cos(b)) * math.sin(a), (.24 + .1 * math.cos(b)) * math.cos(a)))(u * 2 * math.pi, v * 2 * math.pi), 40, 14, 0, True); [m.boite("Caoutchouc", (.0, .335 * math.sin(a), .335 * math.cos(a)), (.17, .03, .05), .006, rot=Matrix.Rotation(-a, 3, "X")) for a in [i * math.pi / 14 for i in range(28)]]
            for o in m.formes[k:]: o.data.transform(Matrix.Translation((s * x, z, .5)))
            tube(m, "Corde", [(s * (x - .06), .76, z), (s * (x - .1), c.livet(t) + .05, z)], .014, False, 7)
    plat_bord(m, c, .2, P, 0, 1, .06, .02); m.boite(P, (0, c.livet(0) + .02, -c.l / 2 + .08), (c.demi(0) * 2, .06, .2), .012)
    # Pont de charge : tôle larmée, bordures, anneaux, bandes jaunes
    plancher(m, c, sol, .01, .56, "PontGris", .12, .03); zp0, zp1 = -4.9, .3
    bm = bmesh.new()
    for i in range(46):
        for j in range(24):
            z, x = zp0 + .1 + (zp1 - zp0 - .2) * i / 45, -1.32 + j * .1148; q = Matrix.Translation((x, z, sol + .002)) @ Matrix.Rotation(math.radians(45 if (i + j) % 2 else -45), 4, "Z") @ Matrix.Diagonal((.055, .016, .006, 1)); bmesh.ops.create_cube(bm, size=1, matrix=q)
    m._objet(bm, "Alu", lisse=False)
    for s in (-1, 1): m.boite("JauneCargo", (s * 1.4, sol + .006, (zp0 + zp1) / 2), (.07, .01, zp1 - zp0 - .2), .002); [m.anneau("Inox", (s * 1.5, sol + .1, z), .034, .048, .014, "x", 22) for z in (-4.4, -3.4, -2.4, -1.4, -.4)]
    [m.boite("Noir", (s * (c.a_hauteur(.03 + i * .06, .7, .1) - .02), .72, c.z(.03 + i * .06, .7)), (.05, .56, .07), .008) for i in range(9) for s in (-1, 1)]
    # Timonerie : murs percés de grandes fenêtres, toit débordant
    x0, z0, z1, y0, y1 = 1.12, .72, 2.95, sol, 2.92; inc = lambda y: .22 * (y - 1.55) / 1.37   # la façade s'incline vers l'avant
    pont(m, c, .77, .995, P, .05, .0, .1, .05)
    for s in (-1, 1):   # passavants de chaque côté, le milieu reste libre pour entrer
        surface(m, P, lambda u, v, s=s: (lambda t: (s * (x0 - .03 + (c.demi(t) - .07 - x0) * v), c.livet(t) + .012, c.z(t, c.livet(t))))(.555 + .24 * u), 14, 2, .05); q = c.z(.555, c.livet(.555))
        surface(m, ch, lambda u, v, s=s: (lambda y: (s * (.6 + (c.a_hauteur(.555, y, .1) - .6) * u), y, q))(sol + (c.livet(.555) - sol + .03) * v), 2, 10, .04); m.boite(ch, (s * .6, (sol + c.livet(.555)) / 2, (q + z0) / 2), (.04, c.livet(.555) - sol, z0 - q + .04), .006)
    def panneau(a, b, y_bas, y_haut, mat=ch, e=.06):   # mur entre deux points du sol (x, z)
        d = Vector((b[0] - a[0], 0, b[1] - a[1])); f = lambda p, y: (p[0], y, p[1] + (inc(y) if p[1] >= z1 - .01 and y > 1.55 else 0)); surface(m, mat, lambda u, v: (lambda y: tuple(Vector(f(a, y)).lerp(Vector(f(b, y)), u)))(y_bas + (y_haut - y_bas) * v), 1, 6, e)
    def vitre(a, b, y_bas=1.6, y_haut=2.62, n=1):
        for i in range(n):
            g, h = 1 - (i + .06 / n * 1.5) / n, 1 - (i + 1 - .06 / n * 1.5) / n; p = lambda t: (a[0] + (b[0] - a[0]) * (1 - t), a[1] + (b[1] - a[1]) * (1 - t)); q, r = p(g), p(h); panneau(q, r, y_bas, y_haut, "VerreAuto", .008)
            f = lambda w, y: Vector((w[0], y, w[1] + (inc(y) if w[1] >= z1 - .01 and y > 1.55 else 0))); tube(m, "Noir", [f(q, y_bas), f(r, y_bas), f(r, y_haut), f(q, y_haut)], .02, True, 8)
    coins = [(-x0, z0), (-x0, z1), (x0, z1), (x0, z0)]
    for a, b, n in ((coins[0], coins[1], 2), (coins[1], coins[2], 3), (coins[2], coins[3], 2)):
        panneau(a, b, 1.12, 1.58); panneau(a, b, 2.64, y1); vitre(a, b, n=n)
        for i in range(n + 1): p = (a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n); tube(m, ch, [(p[0], 1.55, p[1]), (p[0], 2.66, p[1] + (inc(2.66) if p[1] >= z1 - .01 else 0))], .055, False, 12)
    # Fond de cabine ouvert sur le pont de charge : montants et linteau
    m.boite(ch, (-.86, (y0 + y1) / 2, z0), (.58, y1 - y0, .06), .012); m.boite(ch, (.86, (y0 + y1) / 2, z0), (.58, y1 - y0, .06), .012); m.boite(ch, (0, 2.74, z0), (1.2, .36, .06), .012); [m.boite("Inox", (s * .585, 1.45, z0 - .05), (.03, 1.0, .03), .01, 3) for s in (-1, 1)]
    bouee(m, (-.86, 1.75, z0 - .07), .25); extincteur(m, .86, 1.0, z0 - .09); m.boite("LedBlanche", (0, 2.72, z0 - .045), (.5, .05, .03), .012, 3)
    m.boite(P, (0, y1 + .05, (z0 + z1) / 2 + .12), (x0 * 2 + .34, .1, z1 - z0 + .75), .045, 4); m.boite(ch, (0, y1 + .115, (z0 + z1) / 2 + .1), (x0 * 2 + .1, .05, z1 - z0 + .5), .02, 3); m.boite("Garniture", (0, y1 - .02, (z0 + z1) / 2 + .1), (x0 * 2 - .05, .03, z1 - z0 + .1), .008); m.boite("LedBlanche", (0, y1 - .04, 1.7), (.4, .012, .12), .004)
    # Dedans : pupitre, barre, sièges
    plancher(m, c, sol + .035, .572, .8, "Teck", .12, .03); zc = z1 - .34; m.boite(ch, (0, 1.33, zc + .06), (x0 * 2 - .14, .46, .44), .03, 3); m.boite("PlastiqueBord", (0, 1.57, zc + .04), (x0 * 2 - .1, .05, .54), .02, 4); surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * (x0 - .08), 1.28 + .3 * v, zc - .24 + .1 * v), 8, 4, .02)
    xc = -.5; I.compteurs(m, (xc, 1.655, zc - .04), 20, .34, .13); I.reperer(m, "Ecran", (.06, 1.7, zc - .03), 20, .36, .2, .012); k = len(m.formes); m.boite("Laque", (0, 0, .004), (.39, .23, .03), .01, 3); I.tourner(m.formes[k:], (.06, 1.7, zc - .03), 20)
    barre(m, (xc, 1.42, zc - .36), .21, 24); manette(m, -.12, 1.44, zc - .24); compas(m, .42, 1.595, zc + .08); m.boite("Noir", (.66, 1.66, zc - .02), (.22, .14, .1), .012, 3); [m.boite("LedVerte" if i else "LedAmbre", (.6 + i * .04, 1.68, zc - .072), (.018, .018, .004), .003) for i in range(4)]   # radio
    zs = 1.72
    for x in (xc, -xc): I.siege(m, x, 1.12, zs, .54, .6, .16, "CuirSiege", "Toile", "Gelcoat"); m.cyl("Inox", (x, .76, zs), .06, .64, "y", 28); m.cyl("Inox", (x, sol + .07, zs), .19, .035, "y", 36, biseau=.008); m.boite("Inox", (x, .74, zs + .24), (.36, .025, .14), .008, 3)
    oeil(m, xc, 1.2, zs - .06)
    # Toit : mât, radar, projecteurs, feux, corne
    yt = y1 + .14; [tube(m, "Gelcoat", [(s * .34, yt, 1.0), (s * .1, yt + 1.15, 1.1)], .034, False, 14) for s in (-1, 1)]; m.boite("Gelcoat", (0, yt + .7, 1.06), (.44, .04, .3), .012, 3); m.cyl("Gelcoat", (0, yt + .79, 1.12), .21, .13, "y", 44, biseau=.035); m.boite("Gelcoat", (0, yt + 1.16, 1.1), (.24, .05, .1), .012, 3); m.boite("Gelcoat", (0, yt + 1.24, 1.1), (.94, .07, .07), .022, 4)
    galet(m, "LedBlanche", (0, yt + 1.36, 1.1), (.06, .09, .06), .9); [tube(m, "Noir", [(x, yt, .8), (x * 1.03, yt + 1.7, .66)], .006, False, 8) for x in (-.8, .8)]; surface(m, P, lambda u, v: (.03 * math.sin(u * 7) * u, yt + 1.12 - .3 * v - .04 * u, .98 - .46 * u), 16, 5, .003)
    for x in (-.7, .7): m.cyl("NoirMetal", (x, yt + .08, z1 + .12), .085, .13, "z", 32, biseau=.012); m.cyl("LedBlanche", (x, yt + .08, z1 + .19), .072, .012, "z", 32); m.boite("NoirMetal", (x, yt, z1 + .12), (.05, .05, .05), .008)
    for x in (-.1, .02): m.cyl("Inox", (x, yt + .05, z1 + .06), .02, .3, "z", 20, r2=.05)
    feux(m, c, .8, .12)
    # Plage avant : guindeau, chaîne, ancre, bittes, balcon
    ya = lambda t: c.livet(t) + .07; m.boite("NoirMetal", (0, ya(.86) + .1, c.z(.86, 1.5)), (.3, .2, .34), .03, 3); m.cyl("Inox", (0, ya(.86) + .16, c.z(.86, 1.5)), .09, .44, "x", 32, biseau=.012)
    for i in range(16): z = c.z(.875, 1.5) + .16 + i * .042; m.anneau("Acier", (0, ya(.92) + .02, z), .012, .021, .009, "y" if i % 2 else "x", 14)
    for s in (-1, 1):
        [m.cyl("NoirMetal", (s * (c.demi(t) - .3), ya(t) + .1, c.z(t, 1.4)), .05, .22, "y", 24, biseau=.012) for t in (.7, .74)]; tube(m, "NoirMetal", [(s * (c.demi(.72) - .3) , ya(.72) + .15, c.z(.68, 1.4)), (s * (c.demi(.72) - .3), ya(.72) + .15, c.z(.76, 1.4))], .02, False, 10); taquet(m, s * (c.demi(.05) - .1), c.livet(.05) + .08, c.z(.05, 1)); taquet(m, s * (c.demi(.45) - .1), c.livet(.45) + .08, c.z(.45, 1))
    pts = [bord(c, t, t, -.12, .06, 0, 1)[0] for t in (.6, .7, .8, .9)]; chandelier(m, [(-x, y, z) for x, y, z in pts] + [(0, c.livet(.985) + .05, c.z(.985, 1.6) - .06)] + pts[::-1], .62, .018, 2)
    glene(m, .6, ya(.77) + .01, c.z(.77, 1.4), .22, 5, .018)
    # Grue de pont, repliée sur le côté droit
    gx, gz = 1.36, .32; m.cyl("NoirMetal", (gx, .72, gz), .13, .6, "y", 36, biseau=.02); m.cyl("JauneCargo", (gx, 1.5, gz), .085, 1.1, "y", 32, biseau=.01); a, b, d = Vector((gx, 2.02, gz)), Vector((gx, 2.16, -1.5)), Vector((gx, 1.62, -2.5))
    k = len(m.formes)
    for p, q, w in ((a, b, .16), (b, d, .12)): v = q - p; m.boite("JauneCargo", (0, 0, 0), (w, w * 1.1, v.length + .1), .02, 3, rot=Matrix.Rotation(math.atan2(v.y, v.z), 3, "X")); m.formes[-1].data.transform(Matrix.Translation(((p.x + q.x) / 2, (p.z + q.z) / 2, (p.y + q.y) / 2)))
    tube(m, "Chrome", [a + Vector((0, -.32, -.06)), a.lerp(b, .5)], .025, False, 14); tube(m, "NoirMetal", [a + Vector((0, -.4, -.02)), a.lerp(b, .3) + Vector((0, -.12, 0))], .042, False, 16); [m.cyl("NoirMetal", tuple(p), .06, .24, "x", 26, biseau=.008) for p in (a, b)]; tube(m, "Acier", [d, d + Vector((0, -.5, 0))], .007, False, 6); m.anneau("Inox", tuple(d + Vector((0, -.56, 0))), .035, .055, .024, "x", 24)
    # Arrière : hayon plat, hélice, gouvernail, nom
    m.boite("Inox", (0, c.livet(0) + .07, -c.l / 2 + .08), (2.4, .03, .12), .012, 3); m.texte("Gelcoat", "LAGON EXPRESS", (0, .72, -c.l / 2 - .055), .25, "-z", .012); m.texte("Gelcoat", "PORT-CORAIL", (0, .48, -c.l / 2 - .06), .13, "-z", .012)
    m.boite("Antifouling", (0, -.3, -c.l / 2 - .14), (.05, .62, .34), .02, 3); [m.cyl("NeonVehicule", (s * 1.2, -.05, -2.2), .014, 4.0, "z", 10) for s in (-1, 1)]
    for s in (-1, 1): tube(m, "NoirMetal", arc_lisse([(s * .95, .62, z0 + .3), (s * 1.3, .62, z0 + .1), (s * 1.38, .8, z0), (s * 1.38, 3.3, z0)]), .05, False, 14) if s < 0 else None


OBJETS = {"vehicule-barque": (barque, {}), "vehicule-horsbord": (horsbord, {}), "vehicule-caboteur": (caboteur, {})}
