"""Animaux de compagnie de l'animalerie. Même repère que composants.py, ils regardent vers +Z.

    python animaux.py modeles [identifiant...]
    python animaux.py vignettes [identifiant...]   -> Assets/AIIndustry/UI/Images/Vetements
    python animaux.py apercu DOSSIER [identifiant...]

Pièces à part (« Rotor »), dans cet ordre : tête, pattes avant gauche, avant droite, arrière gauche, arrière droite, queue, puis ailes
gauche et droite. PetView les reconnaît à leur numéro : un animal sans queue ou sans pattes en a une vide, réduite à un point.
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector
import composants as C  # charge Blender
from mobilier import surface

F = dict; V = lambda p: Vector((p[0], p[2], p[1]))
PELAGES = {"Roux": (222, 118, 44), "Noir": (38, 37, 42), "Blanc": (244, 240, 232), "Gris": (140, 146, 156), "GrisFonce": (84, 90, 102), "Creme": (240, 212, 164), "Brun": (124, 78, 48), "BrunFonce": (72, 44, 30), "Rose": (246, 164, 178), "RoseVif": (236, 104, 136),
    "Vert": (106, 178, 76), "VertClair": (188, 214, 116), "Bleu": (56, 124, 214), "Jaune": (252, 206, 58), "Violet": (138, 92, 206), "Rouge": (206, 48, 44), "Turquoise": (62, 188, 184), "Orange": (246, 146, 34), "Sable": (206, 164, 104)}
C.MATERIAUX.update({"Pelage" + n: (c, 0.0, 0.82, 0) for n, c in PELAGES.items()})
C.MATERIAUX.update({"OeilAnimal": ((16, 14, 18), 0.0, 0.06, 0), "OeilReflet": ((255, 255, 255), 0.0, 0.2, 0.8), "Truffe": ((34, 28, 32), 0.0, 0.3, 0)})


def decouper(me, f):
    """Coupe les faces pile à la frontière entre deux couleurs : des bords nets, sans escalier."""
    bm = bmesh.new(); bm.from_mesh(me); g = lambda c: f(c.x, c.z, c.y); teinte = {v: g(v.co) for v in bm.verts}; neufs = []
    for e in [e for e in bm.edges if teinte[e.verts[0]] != teinte[e.verts[1]]]:
        a, b = e.verts; p, q, t = a.co.copy(), b.co.copy(), teinte[a]; bas, haut = 0.0, 1.0
        for _ in range(9):
            k = (bas + haut) / 2; bas, haut = (k, haut) if g(p.lerp(q, k)) == t else (bas, k)
        neufs.append(bmesh.utils.edge_split(e, a, max(.03, min(.97, bas)))[1])
    if neufs: bmesh.ops.connect_verts(bm, verts=neufs)
    bm.to_mesh(me); bm.free()


def peau(m, boules, couleur, vox=.0095, lisse=6, prefixe="Pelage"):
    """Fond des volumes en une seule peau souple. boules : (centre, demi-axes[, angle X]). couleur : nom, ou fonction (x, y, z) -> nom."""
    bm = bmesh.new()
    for c, r, *a in boules:
        r = (r, r, r) if isinstance(r, (int, float)) else r; t = Matrix.Translation(V(c)) @ (Matrix.Rotation(math.radians(-a[0]), 4, "X") if a else Matrix()) @ (Matrix.Rotation(math.radians(a[1]), 4, "Y") if len(a) > 1 else Matrix()) @ Matrix.Diagonal((r[0], r[2], r[1], 1)); bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=1, matrix=t)
    me = bpy.data.meshes.new("peau"); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new("peau", me); bpy.context.collection.objects.link(ob)
    r = ob.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = vox; s = ob.modifiers.new("s", "SMOOTH"); s.iterations = lisse; s.factor = .6
    fini = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); ob.modifiers.clear(); ob.data = fini
    f = couleur if callable(couleur) else lambda x, y, z: couleur; callable(couleur) and decouper(fini, f); noms = {}; fini.materials.clear(); index = []
    for p in fini.polygons:
        n = f(p.center.x, p.center.z, p.center.y); index.append(noms.setdefault(n, len(noms)))
    for n in noms: fini.materials.append(C.materiau(n if n in ("Truffe", "OeilAnimal") else prefixe + n))
    fini.polygons.foreach_set("material_index", index); fini.polygons.foreach_set("use_smooth", [True] * len(fini.polygons)); fini.update(); m.formes.append(ob); return ob


def oval(m, mat, c, r, n=22, k=14):
    def f(u, v): a, b = u * 2 * math.pi, (v - .5) * math.pi; return c[0] + r[0] * math.cos(b) * math.cos(a), c[1] + r[1] * math.sin(b), c[2] + r[2] * math.cos(b) * math.sin(a)
    return surface(m, mat, f, n, k, 0, True)


def piece(m, centre, dessine=None):
    k = len(m.formes)
    if dessine: dessine()
    else: m.boite("PelageNoir", centre, (.0004, .0004, .0004), 0)
    formes = m.formes[k:]; del m.formes[k:]; [o.data.transform(Matrix.Translation(-V(centre))) for o in formes]; m.rotors.append((centre, "x", formes))


def yeux(m, x, y, z, r, iris=None):
    for s in (-1, 1):
        if iris: oval(m, "Pelage" + iris, (s * x, y, z - r * .1), (r * 1.12, r * 1.2, r * .5))
        oval(m, "OeilAnimal", (s * x, y, z), (r, r * 1.12, r * .55)); oval(m, "OeilReflet", (s * x + r * .32, y + r * .42, z + r * .43), (r * .27, r * .27, r * .12), 12, 8); oval(m, "OeilReflet", (s * x - r * .3, y - r * .35, z + r * .46), (r * .12, r * .12, r * .06), 10, 6)


def bouche(m, y, z, l=.018, mat="Truffe"):
    for s in (-1, 1): m.tuyau(mat, [(0, y, z), (s * l * .5, y - l * .55, z - .002), (s * l, y - l * .3, z - .007)], .0018)


def oreille(m, genre, x, y, z, t, mat, dedans):
    for s in (-1, 1):
        if genre == "pointe":
            for e, q, d in ((mat, 1, 0), (dedans, .62, .006)):
                surface(m, "Pelage" + e, lambda u, v, s=s, q=q, d=d: (lambda a, k: (s * (x + v * t * .22) + math.cos(a) * t * .42 * q * k, y + v * t * (.72 + .28 * q) + .004, z + d + math.sin(a) * t * .17 * q * k + d * .6))(u * 2 * math.pi, (1 - v) ** .72), 20, 10, 0, True)
        elif genre == "longue":
            for e, q, d in ((mat, 1, 0), (dedans, .58, .05)):
                surface(m, "Pelage" + e, lambda u, v, s=s, q=q, d=d: (lambda a, k: (s * (x + v * v * t * .2) + math.cos(a) * t * .2 * q * k, y + t * (.55 - .55 * q) + v * t * 1.15 * q, z - v * t * .1 + d * t + math.sin(a) * t * .085 * q * k))(u * 2 * math.pi, math.sin(math.pi * (.12 + .88 * v)) ** .55), 24, 20, 0, True)
        elif genre == "ronde": oval(m, "Pelage" + mat, (s * x, y, z), (t * .5, t * .5, t * .22)); oval(m, "Pelage" + dedans, (s * x, y - t * .03, z + t * .13), (t * .32, t * .32, t * .12))
        elif genre == "tombante": peau(m, [((s * (x + t * .08), y, z), (t * .2, t * .16, t * .2)), ((s * (x + t * .24), y - t * .28, z + t * .02), (t * .13, t * .34, t * .22)), ((s * (x + t * .27), y - t * .55, z + t * .04), (t * .11, t * .22, t * .2))], mat, .008)


def queue(m, genre, y, z, t, mat, bout):
    c = {"fine": [((0, t * .12 * i + t * .05 * math.sin(i * .8), -t * .16 * i + t * .012 * i * i), max(.013, t * (.115 - .004 * i))) for i in range(9)],
         "touffue": [((0, t * .16 * i, -t * (.17 * i - .012 * i * i)), t * (.12 + .15 * math.sin(math.pi * min(1, (i + .6) / 8)))) for i in range(8)],
         "boucle": [((0, t * .42 * math.sin(a) + t * .1, -t * .3 + t * .3 * math.cos(a)), t * (.17 - .008 * i)) for i, a in enumerate([k * .42 - .3 for k in range(10)])],
         "pompon": [((0, t * .1, -t * .12), t * .3)], "tirebouchon": [((t * .13 * math.cos(i * .75), t * .13 * math.sin(i * .75) + t * .1, -t * .06 * i), t * .055) for i in range(14)]}[genre]
    n = len(c); limite = c[int(n * .66)][0]
    piece(m, (0, y, z), lambda: peau(m, [((p[0], p[1] + y, p[2] + z), r) for p, r in c], (lambda a, b, d: bout if (b - y > limite[1] and genre != "boucle") or (genre == "boucle" and d - z > -t * .12 and b - y > t * .2) else mat) if bout else mat, .0085))


def quatre(m, base="Roux", ventre="Blanc", corps=(.105, .1, .16), hauteur=.2, tete=(.135, .12, .115), patte=(.036, .15), museau=.055, truffe="Truffe", or_=("pointe", .11), dedans="Rose", q=("fine", .2), bout=None, chaussette=None, robe=None, masque=None, iris=None, oeil=.026, extra=None, extra_tete=None, joues=.0):
    """Quadrupède : grosse tête, corps rond, quatre pattes courtes."""
    w, h, l = corps; tw, th, tl = tete; r, ph = patte; ty = hauteur + h + th * .62; tz = l * .82
    dos = robe or (lambda x, y, z: ventre if y < hauteur - h * .38 or (z > l * .4 and (x / w / .62) ** 2 + ((y - hauteur) / h / .95) ** 2 < 1) else base)
    peau(m, [((0, hauteur, 0), (w, h, l)), ((0, hauteur + h * .1, l * .5), (w * .92, h * .95, l * .55)), ((0, hauteur + h * .04, -l * .55), (w * 1.02, h * 1.02, l * .52)), ((0, hauteur + h * .7, l * .72), (w * .66, h * .7, l * .36))], dos)
    if extra: extra(m)
    def face():
        cy, cz = ty, tz + tl * .25; peau(m, [((0, cy, cz), (tw, th, tl)), ((0, cy - th * .32, cz + tl * .12), (tw * (.9 + joues), th * .64, tl * .86)), ((0, cy - th * .34, cz + tl * .82), (museau * 1.1, museau * .78, museau))] + ([((s * tw * .62, cy - th * .38, cz + tl * .3), (tw * .45, th * .42, tl * .6)) for s in (-1, 1)] if joues else []), masque and (lambda x, y, z: masque(x / tw, (y - cy) / th, (z - cz) / tl)) or (lambda x, y, z: ventre if z > cz and (x / tw / .5) ** 2 + ((y - cy) / th + .42) ** 2 / .2 < 1 else base))
        yeux(m, tw * .47, cy + th * .1, cz + tl * .83, oeil, iris); zn = cz + tl * .82 + museau
        if truffe: oval(m, truffe, (0, cy - th * .22, zn - .008), (museau * .34, museau * .25, museau * .24)); bouche(m, cy - th * .22 - museau * .24, zn - .004, museau * .42)
        if or_: oreille(m, or_[0], tw * (.55 if or_[0] != "ronde" else .74), cy + th * (.66 if or_[0] != "tombante" else .6), cz - tl * .1, or_[1], base if not masque else masque(1, 1.2, 0), dedans)
        if extra_tete: extra_tete(m, cy, cz)
    piece(m, (0, ty - th * .5, tz - tl * .1), face)
    for z in (l * .58, -l * .62):
        for s in (-1, 1):
            c = (s * w * .62, ph, z); piece(m, c, lambda c=c: peau(m, [((c[0], ph * .95, c[2]), (r * 1.15, r * 1.3, r * 1.25)), ((c[0], ph * .55, c[2]), (r, ph * .45, r)), ((c[0], r * .72, c[2] + r * .28), (r * 1.12, r * .74, r * 1.4))], lambda x, y, z: (chaussette or base) if y < ph * .5 else robe(x * 1.4, hauteur, z) if robe else base, .008))
    if q: queue(m, q[0], hauteur + h * .45, -l * .92, q[1], base if not robe else robe(0, hauteur + h, -l), bout)
    else: piece(m, (0, hauteur, -l))


def taches(base, autre, graine, n=9, r=.05, zone=.16, bas=.1, haut=.3):
    g = random.Random(graine); pts = [((g.choice((-1, 1)) * g.uniform(.03, .11)), g.uniform(bas, haut), g.uniform(-zone, zone), r * g.uniform(.6, 1.2)) for _ in range(n)]
    return lambda x, y, z: autre if any((x - a) ** 2 + (y - b) ** 2 + (z - c) ** 2 < d * d for a, b, c, d in pts) else base


def rayures(base, autre, pas=.052, ventre=None, seuil=.13): return lambda x, y, z: ventre if ventre and y < seuil else autre if y > .19 and math.sin(z / pas * 2 * math.pi + abs(x) * 14) > .45 else base


def oiseau(m, base="Jaune", ventre=None, corps=(.1, .115, .105), hauteur=.17, tete=.1, bec=("Orange", .03, .02, .045), patte="Orange", aile="Jaune", queue_=("Jaune", .05), extra_tete=None, masque=None, oeil=.021, iris=None, bout_aile=None):
    w, h, l = corps; ty = hauteur + h * .8 + tete * .55
    peau(m, [((0, hauteur, 0), (w, h, l)), ((0, hauteur + h * .55, l * .18), (w * .74, h * .7, l * .72)), ((0, hauteur + h * .1, -l * .55), (w * .6, h * .5, l * .7), -20)], lambda x, y, z: ventre if ventre and z > l * .28 and abs(x) < w * .78 else base)
    def face():
        peau(m, [((0, ty, .02), (tete, tete * .95, tete * .95)), ((0, ty - tete * .3, .03), (tete * .92, tete * .7, tete * .86))], (lambda x, y, z: masque(x / tete, (y - ty) / tete, (z - .02) / tete)) if masque else base)
        yeux(m, tete * .5, ty + tete * .12, .02 + tete * .8, oeil, iris); n, a, b, c = bec
        for e, k in ((0, 1), (-b * .55, .72)): surface(m, "Pelage" + n, lambda u, v, e=e, k=k: (lambda t: (math.cos(t) * a * k * (1 - v) ** .6, ty - tete * .16 + e + math.sin(t) * b * .62 * k * (1 - v) ** .7 - b * .35 * v * v, .02 + tete * .86 + c * k * v))(u * 2 * math.pi), 18, 9, 0, True)
        if extra_tete: extra_tete(m, ty, .02)
    piece(m, (0, ty - tete * .7, .01), face)
    for k in range(2):
        for s in (-1, 1):
            if k: piece(m, (s * w * .4, hauteur, 0)); continue
            def pied(s=s):
                m.tuyau("Pelage" + patte, [(s * w * .42, hauteur - h * .7, 0), (s * w * .44, .012, .005)], .0085)
                for a in (-.55, 0, .55): m.tuyau("Pelage" + patte, [(s * w * .44, .012, .004), (s * w * .44 + math.sin(a) * .045, .009, .008 + math.cos(a) * .05)], .008)
            piece(m, (s * w * .42, hauteur - h * .6, 0), pied)
    piece(m, (0, hauteur + h * .1, -l * .9), lambda: [oval(m, "Pelage" + queue_[0], (x * queue_[1] * .5, hauteur + h * .22, -l - queue_[1] * .7), (queue_[1] * .34, .012, queue_[1])) for x in (-1, 0, 1)])
    for s in (-1, 1): piece(m, (s * w * .92, hauteur + h * .45, 0), lambda s=s: peau(m, [((s * (w * .98), hauteur + h * .15, -.005), (.021, h * .52, l * .62)), ((s * (w * 1.0), hauteur - h * .18, -l * .4), (.017, h * .34, l * .5), 25)], (lambda x, y, z: bout_aile if y < hauteur - h * .12 else aile) if bout_aile else aile, .0075))


def ailes(m, y, z, mat, t=.2):
    """Ailes de dragon ou de libellule : membrane tendue entre des doigts."""
    for s in (-1, 1):
        def aile(s=s):
            doigts = [(1.0, .75), (1.12, .22), (.8, -.28), (.32, -.42)]
            surface(m, "Pelage" + mat[1], lambda u, v: (lambda i, f: (lambda a, b: (s * t * v * (a[0] + (b[0] - a[0]) * f) * (1 - .16 * math.sin(f * math.pi) * v) + s * .04, y + t * v * (a[1] + (b[1] - a[1]) * f) * (1 - .16 * math.sin(f * math.pi) * v), z - .03 * v))(doigts[i], doigts[i + 1]))(min(2, int(u * 3)), u * 3 - min(2, int(u * 3))), 27, 8, .005)
            for a, b in doigts: m.tuyau("Pelage" + mat[0], [(s * .04, y, z), (s * (.04 + t * a * .55), y + t * b * .6 + .015, z - .015), (s * (.04 + t * a), y + t * b, z - .03)], .007)
        piece(m, (s * .04, y, z), aile)


# ---------- Particularités ----------

def moustaches(m, y, z): [m.tuyau("PelageBlanc", [(s * .05, y - .04 + k * .008, z + .115), (s * .1, y - .036 + k * .014, z + .11), (s * .15, y - .045 + k * .022, z + .09)], .0011) for s in (-1, 1) for k in (-1, 0, 1)]
def collier(mat, y=.29, z=.115, r=.082, grelot="Or"):
    def f(m): m.tuyau(mat, [(math.cos(a) * r, y - math.sin(a) * .024 - .005, z + math.sin(a) * r * .95) for a in [i * math.pi / 12 for i in range(25)]], .0085); oval(m, grelot, (0, y - .04, z + r + .006), (.017, .017, .015))
    return f
def corne(m, y, z): surface(m, "Or", lambda u, v: (lambda a: (math.cos(a) * .02 * (1 - v) * (1 + .12 * math.sin(v * 40 + a)), y + .1 + v * .13, z + .055 + v * .05 + math.sin(a) * .02 * (1 - v) * (1 + .12 * math.sin(v * 40 + a))))(u * 2 * math.pi), 24, 40, 0, True)
def criniere(m, y, z): [oval(m, "Pelage" + ("RoseVif", "Violet", "Turquoise", "Jaune")[i % 4], (.012 * (-1) ** i, y + .125 - i * .036, z - .035 - .075 * math.sin(i * .4) - i * .006), (.032, .036, .042)) for i in range(7)]
def laine(m):
    g = random.Random(3); [oval(m, "PelageBlanc", (.105 * math.cos(b) * math.cos(a) * 1.08, .215 + .095 * math.sin(b) * 1.1, .15 * math.cos(b) * math.sin(a) * 1.08), (.04, .04, .04), 14, 9) for a, b in [((i * 2.4) % 6.283, math.asin(max(-1, min(1, 1 - 1.75 * i / 74)))) for i in range(75)]]
def piquants(m):
    g = random.Random(7); fins = {"PelageCreme": bmesh.new(), "PelageBrun": bmesh.new()}
    for i in range(330):
        a, b = g.uniform(0, math.pi), g.uniform(-1.3, 1.35); n = Vector((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b) * .95 + .12, math.sin(b) - .1)).normalized()
        if n.z > .72 or n.y < -.05: continue
        c = Vector((n.x * .115, .155 + n.y * .105, -.02 + n.z * .15)); d = (n + Vector((g.uniform(-.2, .2), g.uniform(-.1, .2), -.35))).normalized(); d = V(d)
        bmesh.ops.create_cone(fins["PelageCreme" if i % 3 else "PelageBrun"], segments=7, radius1=.0042, radius2=.0004, depth=.064, matrix=Matrix.Translation(V(c) + d * .031) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
    for mat, bm in fins.items(): m._objet(bm, mat)
def groin(m, y, z): m.cyl("PelageRoseVif", (0, y - .032, z + .148), .036, .03, "z", 32, biseau=.008); [m.cyl("PelageBrunFonce", (s * .013, y - .032, z + .1635), .0065, .002, "z", 14) for s in (-1, 1)]
def carapace(m):
    surface(m, "PelageVert", lambda u, v: (lambda a, b: (math.cos(a) * math.sin(b) * .165, .12 + math.cos(b) * .125, math.sin(a) * math.sin(b) * .19 - .01))(u * 2 * math.pi, .001 + v * math.pi * .53), 48, 20, 0, True); m.anneau("PelageCreme", (0, .108, -.01), .13, .176, .02, "y", 48)
    for a, b in [(0, 0)] + [(i * math.pi / 3, .55) for i in range(6)] + [(i * math.pi / 6 + .26, 1.12) for i in range(12)]:
        n = Vector((math.cos(a) * math.sin(b) * .165, math.cos(b) * .125, math.sin(a) * math.sin(b) * .19)); o = Vector((n.x / .165 ** 2, n.y / .125 ** 2, n.z / .19 ** 2)).normalized(); q = o.to_track_quat("Z", "Y"); t = .046 if b < 1 else .034
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=t, radius2=t * .72, depth=.014, matrix=Matrix.Translation(V((n.x, .12 + n.y, n.z - .01))) @ V(o).to_track_quat("Z", "Y").to_matrix().to_4x4()); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.003, segments=2, affect="EDGES"); m._objet(bm, "PelageBrun" if b else "PelageBrunFonce")
def branchies(m, y, z): [m.tuyau("PelageRoseVif", [(s * .11, y + k * .035, z - .02), (s * .16, y + .025 + k * .05, z - .04), (s * .205, y + .035 + k * .075, z - .03)], .011) or [oval(m, "PelageRoseVif", (s * (.13 + i * .016), y + .012 + k * (.04 + i * .007) + .014, z - .03), (.006, .015, .006), 8, 6) for i in range(5)] for s in (-1, 1) for k in (-1, 0, 1)]
def cretes(m): [oval(m, "PelageOrange", (0, .33 - i * .013 if i < 3 else .315 - i * .014, .06 - i * .048), (.009, .03 - i * .002, .022), 12, 8) for i in range(6)]
def cornes(m, y, z): [m.tuyau("PelageCreme", [(s * .06, y + .085, z - .02), (s * .078, y + .13, z - .045), (s * .07, y + .165, z - .085)], .012) for s in (-1, 1)]
def aigrettes(m, y, z): [surface(m, "PelageBrun", lambda u, v, s=s: (lambda a: (s * (.058 + v * .03) + math.cos(a) * .024 * (1 - v), y + .07 + v * .06, z + math.sin(a) * .014 * (1 - v)))(u * 2 * math.pi), 14, 8, 0, True) for s in (-1, 1)]
def huppe(m, y, z): [oval(m, "Pelage" + c, (0, y + .1 + i * .007, z - .01 - i * .026), (.008, .04 - i * .004, .016), 12, 8) for i, c in enumerate(("Rouge", "Jaune", "Bleu"))]
def antenne(m, y, z): m.tuyau("Alu", [(0, y + .1, z), (0, y + .15, z - .01), (0, y + .185, z - .02)], .004); oval(m, "LedRose" if "LedRose" in C.MATERIAUX else "Corail", (0, y + .19, z - .021), (.016, .016, .016))


def grenouille(m):
    quatre(m, "Vert", "VertClair", (.12, .085, .13), .1, (.13, .085, .1), (.034, .07), .02, None, None, q=None, oeil=.001, chaussette="VertClair", extra_tete=lambda m, y, z: ([(oval(m, "PelageVert", (s * .072, y + .075, z + .035), (.043, .043, .04)), oval(m, "OeilAnimal", (s * .076, y + .08, z + .061), (.027, .03, .018)), oval(m, "OeilReflet", (s * .076 + .009, y + .093, z + .077), (.008, .008, .004), 10, 7)) for s in (-1, 1)], m.tuyau("PelageBrunFonce", [(-.085, y - .012, z + .075), (-.04, y - .036, z + .112), (0, y - .04, z + .118), (.04, y - .036, z + .112), (.085, y - .012, z + .075)], .0026), [oval(m, "PelageRose", (s * .088, y - .035, z + .072), (.017, .011, .008), 12, 8) for s in (-1, 1)]))


def robot(m):
    """Chien robot : coque blanche, visière lumineuse, articulations visibles."""
    m.boite("Blanc", (0, .235, 0), (.19, .13, .31), .04, 5); m.boite("NoirMetal", (0, .235, 0), (.196, .05, .22), .016, 4); [m.boite("Led", (s * .099, .235, 0), (.002, .01, .17), .001) for s in (-1, 1)]; [m.boite("Gris", (0, .3, -.07 + i * .028), (.09, .008, .012), .003) for i in range(5)]; m.cyl("Or", (0, .3, .1), .02, .01, "y", 24, biseau=.003)
    def tete(): m.boite("Blanc", (0, .385, .19), (.22, .16, .17), .05, 6); m.boite("Puce", (0, .39, .268), (.185, .1, .03), .014, 5); [m.boite("Led", (s * .045, .395, .284), (.034, .04, .003), .0014, 3) for s in (-1, 1)]; [m.boite("Led", (d * .012, .358, .2838), (.011, .005, .002), .0008) for d in (-1, 0, 1)]; [m.cyl("NoirMetal", (s * .115, .39, .185), .04, .026, "x", 32, biseau=.006) for s in (-1, 1)]; [m.boite("Blanc", (s * .1, .48, .18), (.03, .07, .05), .012, 4) for s in (-1, 1)]; antenne(m, .37, .16)
    piece(m, (0, .315, .13), tete)
    for z in (.1, -.1):
        for s in (-1, 1): piece(m, (s * .1, .2, z), lambda s=s, z=z: (m.cyl("NoirMetal", (s * .105, .2, z), .034, .04, "x", 28, biseau=.006), m.cyl("Corail", (s * .127, .2, z), .014, .006, "x", 20), m.boite("Blanc", (s * .108, .13, z), (.034, .11, .044), .012, 4), m.cyl("NoirMetal", (s * .108, .075, z), .018, .036, "x", 24, biseau=.004), m.boite("Gris", (s * .108, .045, z), (.026, .06, .03), .008, 3), m.boite("Caoutchouc", (s * .108, .014, z + .008), (.048, .028, .07), .012, 4)))
    piece(m, (0, .28, -.15), lambda: (m.tuyau("NoirMetal", [(0, .28, -.15), (0, .32, -.19), (0, .38, -.2)], .008), oval(m, "Corail", (0, .39, -.2), (.018, .018, .018))))


def abeille(m):
    """Drone abeille : il vole avec ses quatre petites hélices."""
    peau(m, [((0, .2, 0), (.1, .095, .14)), ((0, .2, -.09), (.075, .07, .09))], lambda x, y, z: "Noir" if math.sin((z + .015) * 62) > .2 and z < .06 else "Jaune"); m.cyl("Acier", (0, .19, -.19), .012, .05, "z", 16, r2=.001)
    piece(m, (0, .2, .1), lambda: (peau(m, [((0, .21, .16), (.095, .088, .08))], "Jaune"), yeux(m, .045, .222, .222, .024), bouche(m, .185, .236, .02), [(m.tuyau("PelageNoir", [(s * .035, .28, .16), (s * .055, .33, .18), (s * .07, .345, .2)], .004), oval(m, "PelageNoir", (s * .071, .347, .202), (.011, .011, .011))) for s in (-1, 1)]))
    for z in (.05, -.05):
        for s in (-1, 1): piece(m, (s * .05, .12, z), lambda s=s, z=z: m.tuyau("PelageNoir", [(s * .05, .125, z), (s * .066, .095, z), (s * .06, .07, z + .01)], .007))
    piece(m, (0, .2, -.2))
    for s in (-1, 1): piece(m, (s * .05, .28, 0), lambda s=s: (surface(m, "Translucide", lambda u, v: (lambda a: (s * (.05 + .13 * v + .05 * math.sin(math.pi * v) * abs(math.cos(a))), .285 + .05 * v, math.sin(a) * .06 * math.sin(math.pi * min(1, v * .85 + .1)) - .02 * v))(u * 2 * math.pi), 24, 10, .003, True)))


bandit = lambda b, c, n: (lambda x, y, z: n if .2 < abs(x) < .78 and -.12 < y < .34 and z > .3 else c if (y < -.02 and z > .3) or (abs(x) > .3 and y > .34 and z > .35 and y < .6) else b)
pandaT = lambda x, y, z: "Noir" if z > .35 and (abs(x) - .47) ** 2 / .055 + (y - .06) ** 2 / .1 < 1 or y > 1.1 else "Blanc"
OBJETS = {"animal-" + n: v for n, v in {
    "chat-roux": (quatre, F(base="Roux", robe=rayures("Roux", "Brun", ventre="Blanc"), bout="Blanc", chaussette="Blanc", iris="VertClair", extra=collier("PelageBleu"), extra_tete=moustaches)),
    "chat-noir": (quatre, F(base="Noir", ventre="Noir", iris="Jaune", extra=collier("PelageRouge"), extra_tete=moustaches)),
    "chien-shiba": (quatre, F(base="Orange", ventre="Blanc", or_=("pointe", .085), q=("boucle", .17), bout="Blanc", chaussette="Blanc", museau=.066, joues=.06, dedans="Creme", extra=collier("PelageRouge"))),
    "chien-dalmatien": (quatre, F(base="Blanc", robe=taches("Blanc", "Noir", 5, 22, .024), masque=lambda x, y, z: "Noir" if y > 1.1 or (x - .5) ** 2 + (y - .1) ** 2 < .1 and z > .2 or (x + .3) ** 2 + (y - .75) ** 2 < .03 else "Blanc", or_=("tombante", .15), museau=.068, patte=(.034, .18), hauteur=.23, extra=collier("PelageBleu", .32))),
    "lapin": (quatre, F(base="Blanc", ventre="Blanc", or_=("longue", .17), q=("pompon", .16), museau=.04, corps=(.105, .105, .13), hauteur=.17, patte=(.034, .11), truffe="PelageRoseVif", joues=.05)),
    "hamster": (quatre, F(base="Sable", ventre="Blanc", corps=(.12, .112, .125), hauteur=.14, tete=(.125, .11, .11), patte=(.026, .06), or_=("ronde", .07), q=("pompon", .06), museau=.038, joues=.2, truffe="PelageRoseVif", oeil=.024)),
    "renard": (quatre, F(base="Orange", ventre="Blanc", masque=lambda x, y, z: "Blanc" if z > .15 and y < .05 and abs(x) > .12 or z > .6 and y < -.2 else "Orange", or_=("pointe", .13), dedans="Noir", q=("touffue", .22), bout="Blanc", chaussette="Noir", museau=.058)),
    "loup": (quatre, F(base="Gris", ventre="Blanc", masque=lambda x, y, z: "Blanc" if z > .2 and y < .0 or z > .4 and abs(x) > .3 and .3 < y < .5 else "GrisFonce" if y > .55 and y < 1 else "Gris", or_=("pointe", .12), dedans="GrisFonce", q=("touffue", .2), bout="GrisFonce", museau=.07, iris="Jaune", patte=(.038, .17), hauteur=.22)),
    "panda": (quatre, F(base="Noir", robe=lambda x, y, z: "Noir" if z > .035 else "Blanc", masque=pandaT, chaussette="Noir", or_=("ronde", .085), dedans="Noir", q=("pompon", .12), corps=(.125, .12, .15), tete=(.15, .13, .12), patte=(.044, .12), hauteur=.19)),
    "panda-roux": (quatre, F(base="Rouge", ventre="BrunFonce", robe=lambda x, y, z: "BrunFonce" if y < .16 else "Roux", masque=lambda x, y, z: "Blanc" if (z > .35 and y < -.05) or (z > .4 and abs(x) > .25 and .32 < y < .62) or y > 1.1 else "Roux", dedans="BrunFonce", chaussette="BrunFonce", q=("touffue", .24), bout="BrunFonce", or_=("ronde", .085))),
    "koala": (quatre, F(base="Gris", ventre="Blanc", or_=("ronde", .13), dedans="Rose", q=("pompon", .07), museau=.036, truffe="Truffe", tete=(.14, .125, .115), hauteur=.16, patte=(.04, .1), extra_tete=lambda m, y, z: oval(m, "Truffe", (0, y - .012, z + .128), (.024, .036, .018)))),
    "ecureuil": (quatre, F(base="Roux", ventre="Blanc", corps=(.08, .085, .11), tete=(.11, .1, .1), hauteur=.16, patte=(.026, .1), or_=("pointe", .08), q=("touffue", .3), museau=.04, joues=.08)),
    "cochon": (quatre, F(base="Rose", ventre="Rose", corps=(.125, .115, .16), or_=("pointe", .075), dedans="RoseVif", q=("tirebouchon", .12), museau=.03, truffe=None, patte=(.036, .1), hauteur=.17, chaussette="RoseVif", extra_tete=groin)),
    "mouton": (quatre, F(base="Noir", ventre="Noir", tete=(.09, .1, .1), or_=("tombante", .1), q=("pompon", .1), bout="Blanc", museau=.045, truffe=None, corps=(.1, .09, .14), hauteur=.21, iris="Creme", extra=laine, extra_tete=lambda m, y, z: [oval(m, "PelageBlanc", (x * .042, y + .085 + .016 * (x == 0), z + .012 + k * .035), (.038, .036, .036), 14, 9) for x in (-1, 0, 1) for k in (-1, 0, 1)])),
    "vache": (quatre, F(base="Blanc", robe=taches("Blanc", "Noir", 11, 8, .062), masque=lambda x, y, z: "Rose" if z > .72 and y < -.05 else "Noir" if x > .28 or y > 1.1 else "Blanc", or_=("tombante", .11), q=("fine", .17), bout="Noir", museau=.075, chaussette="BrunFonce", patte=(.036, .15), corps=(.125, .115, .175), hauteur=.21, extra=collier("PelageRouge", .315, .13, .095), extra_tete=cornes)),
    "herisson": (quatre, F(base="Creme", ventre="Creme", corps=(.11, .1, .14), hauteur=.145, tete=(.095, .085, .1), patte=(.024, .055), or_=("ronde", .05), dedans="Brun", q=None, museau=.036, robe=lambda x, y, z: "Brun" if y > .12 and z < .09 else "Creme", extra=piquants, oeil=.021)),
    "tortue": (quatre, F(base="VertClair", ventre="VertClair", corps=(.12, .05, .15), hauteur=.1, tete=(.082, .078, .085), patte=(.036, .075), or_=None, q=("pompon", .05), museau=.03, truffe=None, extra=carapace, oeil=.021, extra_tete=lambda m, y, z: bouche(m, y - .03, z + .108, .02))),
    "grenouille": (grenouille, F()),
    "axolotl": (quatre, F(base="Rose", ventre="Rose", corps=(.09, .07, .16), hauteur=.105, tete=(.14, .092, .11), patte=(.022, .06), or_=None, q=("fine", .17), bout="RoseVif", museau=.02, truffe=None, oeil=.017, extra_tete=lambda m, y, z: (branchies(m, y, z), bouche(m, y - .025, z + .118, .03)))),
    "licorne": (quatre, F(base="Blanc", ventre="Blanc", tete=(.105, .115, .125), museau=.062, truffe=None, or_=("pointe", .085), q=("touffue", .2), bout="Violet", patte=(.034, .19), hauteur=.24, chaussette="Rose", masque=lambda x, y, z: "Rose" if z > .95 else "Blanc", extra_tete=lambda m, y, z: (corne(m, y, z), criniere(m, y, z), bouche(m, y - .05, z + .185, .02)))),
    "dragon": (quatre, F(base="Turquoise", ventre="Creme", or_=None, q=("fine", .22), bout="Orange", museau=.065, truffe=None, patte=(.036, .13), chaussette="Turquoise", iris="Jaune", extra=cretes, extra_tete=lambda m, y, z: (cornes(m, y, z), [oval(m, "Truffe", (s * .022, y - .018, z + .158), (.006, .005, .004), 10, 6) for s in (-1, 1)], bouche(m, y - .05, z + .155, .03)))),
    "canard": (oiseau, F(base="Blanc", aile="Blanc", queue_=("Blanc", .045), bec=("Orange", .036, .016, .06), masque=lambda x, y, z: "Vert" if y > -.62 else "Blanc")),
    "poussin": (oiseau, F(base="Jaune", aile="Jaune", corps=(.085, .085, .08), hauteur=.13, tete=.085, bec=("Orange", .018, .014, .028), queue_=("Jaune", .025), oeil=.019)),
    "pingouin": (oiseau, F(base="Noir", ventre="Blanc", aile="Noir", corps=(.105, .14, .1), hauteur=.175, tete=.1, bec=("Orange", .018, .014, .04), queue_=("Noir", .03), masque=lambda x, y, z: "Blanc" if z > .3 and (abs(x) - .36) ** 2 / .2 + (y + .06) ** 2 / .3 < 1 else "Noir", extra_tete=lambda m, y, z: (m.tuyau("PelageRouge", [(math.cos(a) * .088, y - .085, z - .01 + math.sin(a) * .085) for a in [i * math.pi / 12 for i in range(25)]], .017), m.boite("PelageRouge", (.05, y - .14, z + .085), (.036, .1, .014), .006, 3)))),
    "hibou": (oiseau, F(base="Brun", ventre="Creme", aile="BrunFonce", queue_=("BrunFonce", .05), tete=.112, bec=("Jaune", .014, .016, .024), oeil=.026, iris="Jaune", masque=lambda x, y, z: "Creme" if z > .3 and (abs(x) - .42) ** 2 + (y - .1) ** 2 < .17 else "Brun", extra_tete=aigrettes)),
    "perroquet": (oiseau, F(base="Rouge", ventre="Rouge", aile="Jaune", bout_aile="Bleu", queue_=("Bleu", .11), bec=("Noir", .026, .03, .034), patte="GrisFonce", masque=lambda x, y, z: "Blanc" if z > .2 and (abs(x) - .5) ** 2 + (y - .08) ** 2 < .14 else "Rouge", extra_tete=huppe)),
    "robot": (robot, F()), "abeille": (abeille, F()),
}.items()}


def dragon_aile(m, **k): quatre(m, **k); ailes(m, .3, -.01, ("Turquoise", "Orange"), .22)
OBJETS["animal-dragon"] = (dragon_aile, OBJETS["animal-dragon"][1])
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (0.55, 1.0, 0.28) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    noms = sys.argv[2:] or list(OBJETS)
    if sys.argv[1] == "modeles":
        for n in noms: C.exporter(n)
        C.ecrire_materiaux()
    else:
        if sys.argv[1] == "apercu": noms = sys.argv[3:] or list(OBJETS); C.PHOTOS = C.Path(sys.argv[2])
        else: C.PHOTOS = C.Path(__file__).resolve().parents[2] / "Assets/AIIndustry/UI/Images/Vetements"
        for n in noms: C.photo(n)
