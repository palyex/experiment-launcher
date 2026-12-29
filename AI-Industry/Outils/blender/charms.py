"""Les charms : de petits porte-clés que l'on accroche en haut du boîtier. L'origine est le mousqueton, la figurine pend vers -Y et regarde -Z.

    python charms.py modeles [identifiant...]  -> Assets/AIIndustry/Art/Composants/charm-*.fbx
    python charms.py photos <dossier> [identifiant...]
"""
import math, sys
import bpy, bmesh
from mathutils import Matrix, Vector
import composants as C

F, pi = dict, math.pi
C.MATERIAUX.update({"Vinyle" + n: (c, 0.0, 0.26, 0) for n, c in {
    "Jaune": (255, 206, 52), "Orange": (246, 126, 34), "Rose": (248, 146, 178), "Bleu": (52, 112, 226), "Ciel": (128, 200, 244), "Vert": (72, 176, 96), "Mousse": (142, 186, 84), "Blanc": (246, 245, 240), "Noir": (26, 27, 32),
    "Violet": (124, 86, 214), "Rouge": (216, 40, 44), "Brun": (120, 74, 46), "Biscuit": (226, 176, 112), "Gris": (128, 136, 150)}.items()})
C.MATERIAUX.update({"GemmeBleue": ((60, 170, 246), 0.25, 0.05, 0), "GemmeClaire": ((176, 226, 255), 0.25, 0.05, 0), "EcranCharm": ((18, 32, 44), 0.0, 0.08, 0)})
HAUT = -0.034   # sommet de la figurine, sous la chaînette


def boule(m, mat, c, r, rot=None, seg=36, coupe=None):
    """Ellipsoïde : r = (X, Y, Z) ou un seul rayon. « coupe » : ne garde que ce qui est au-dessus de cette hauteur relative."""
    r = (r, r, r) if not isinstance(r, tuple) else r; bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1)
    if coupe is not None: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, coupe), plane_no=(0, 0, -1), clear_outer=True); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.scale(bm, vec=(r[0], r[2], r[1]), verts=bm.verts)
    if rot: bmesh.ops.rotate(bm, matrix=rot, verts=bm.verts, cent=(0, 0, 0))
    bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return m._objet(bm, mat)


def tour(m, mat, c, profil, seg=40):
    """Solide de révolution autour de Y. profil : [(rayon, hauteur)] du haut vers le bas."""
    bm = bmesh.new(); t = [[bm.verts.new((c[0] + r * math.cos(a * 2 * pi / seg), c[2] + r * math.sin(a * 2 * pi / seg), c[1] + y)) for a in range(seg)] if r > 0 else [bm.verts.new((c[0], c[2], c[1] + y))] for r, y in profil]
    for p, q in zip(t, t[1:]):
        for a in range(seg):
            b = (a + 1) % seg
            bm.faces.new((p[a], p[b], q[b], q[a]) if len(p) > 1 and len(q) > 1 else (p[0], q[b], q[a]) if len(p) == 1 else (p[a], p[b], q[0]))
    for bout in (t[0], t[-1]):
        if len(bout) > 1: bm.faces.new(bout)
    return m._objet(bm, mat)


def tore(m, mat, c, R, r, axe="z", seg=48, n=14, etire=1.0):
    """Anneau rond. « etire » l'allonge en hauteur, pour un maillon."""
    bm = bmesh.new(); t = []
    for a in range(seg):
        u = a * 2 * pi / seg; t.append([])
        for b in range(n):
            w = b * 2 * pi / n; k = R + r * math.cos(w); x, y, z = k * math.cos(u), k * math.sin(u) + (etire - 1) * R * (1 if math.sin(u) > 0 else -1), r * math.sin(w)
            p = (x, y, z) if axe == "z" else (z, y, x) if axe == "x" else (x, z, y); t[-1].append(bm.verts.new((c[0] + p[0], c[2] + p[2], c[1] + p[1])))
    for a in range(seg):
        for b in range(n): bm.faces.new((t[a][b], t[(a + 1) % seg][b], t[(a + 1) % seg][(b + 1) % n], t[a][(b + 1) % n]))
    return m._objet(bm, mat)


def chaine(m, metal="Alu"):
    """Mousqueton, maillons et piton de la figurine."""
    tore(m, metal, (0, -0.0035, 0), 0.0050, 0.00095, etire=1.12); m.boite(metal, (0.0050, -0.0035, 0), (0.0022, 0.0042, 0.0024), 0.0006, 2); m.cyl(metal, (0.0066, -0.0035, 0), 0.0009, 0.0016, "x", 12)
    for i in range(5): tore(m, metal, (0, -0.0118 - i * 0.0043, 0), 0.0019, 0.00058, "x" if i % 2 == 0 else "z", 28, 10, 1.32)
    tore(m, metal, (0, HAUT + 0.0008, 0), 0.0022, 0.0007, "x", 28, 10)


def yeux(m, y, z, ecart, r=0.0019, mat="VinyleNoir", joues=None):
    for s in (-1, 1):
        boule(m, mat, (s * ecart, y, z), (r, r * 1.25, r * 0.6), seg=20); boule(m, "VinyleBlanc", (s * ecart - r * 0.32, y + r * 0.5, z - r * 0.5), r * 0.32, seg=12)
        if joues: boule(m, joues, (s * ecart * 1.75, y - r * 1.7, z + r * 0.7), (r * 1.0, r * 0.62, r * 0.4), seg=16)


def sourire(m, y, z, l=0.0022, mat="VinyleNoir"): m.tuyau(mat, [(-l, y, z + 0.0002), (0, y - l * 0.62, z), (l, y, z + 0.0002)], 0.00042)


def canard(m):
    chaine(m, "Or"); t, b = HAUT - 0.0125, HAUT - 0.033
    boule(m, "VinyleJaune", (0, b, 0.001), (0.0165, 0.0130, 0.0175)); boule(m, "VinyleJaune", (0, t, -0.002), 0.0122); boule(m, "VinyleJaune", (0, b + 0.0065, 0.0180), (0.0070, 0.0040, 0.0070), Matrix.Rotation(0.6, 3, "X"))
    for s in (-1, 1): boule(m, "VinyleJaune", (s * 0.0150, b + 0.001, 0.003), (0.0042, 0.0072, 0.0105), Matrix.Rotation(-0.25, 3, "X"))
    boule(m, "VinyleOrange", (0, t - 0.0025, -0.0142), (0.0062, 0.0017, 0.0054)); boule(m, "VinyleOrange", (0, t - 0.0050, -0.0130), (0.0050, 0.0014, 0.0042)); yeux(m, t + 0.0022, -0.0126, 0.0058, 0.0019)


def fusee(m):
    chaine(m); y = HAUT
    tour(m, "VinyleRouge", (0, y, 0), [(0, 0), (0.0022, -0.0024), (0.0050, -0.0072), (0.0074, -0.0135)]); tour(m, "VinyleBlanc", (0, y, 0), [(0.0074, -0.0135), (0.0092, -0.0205), (0.0096, -0.0270), (0.0086, -0.0345), (0.0068, -0.0390)])
    m.anneau("Alu", (0, y - 0.0136, 0), 0.0070, 0.0080, 0.0010, "y", 40); tour(m, "NoirMetal", (0, y - 0.0390, 0), [(0.0050, 0), (0.0064, -0.0034)]); tour(m, "LedAmbre", (0, y - 0.0422, 0), [(0.0052, 0), (0.0040, -0.0040), (0, -0.0100)], 24)
    tore(m, "Alu", (0, y - 0.0210, -0.0090), 0.0036, 0.0008); boule(m, "GemmeBleue", (0, y - 0.0210, -0.0088), (0.0034, 0.0034, 0.0012))
    for k in range(3):
        a = pi / 2 + k * 2 * pi / 3; o = len(m.formes); m.decoupe("VinyleRouge", [(0.0080, y - 0.0275), (0.0160, y - 0.0375), (0.0160, y - 0.0455), (0.0070, y - 0.0385)], "z", -0.0011, 0.0011)
        for f in m.formes[o:]: f.data.transform(Matrix.Rotation(a + pi / 6, 4, "Z"))


def manette(m):
    chaine(m); y = HAUT - 0.0140
    m.boite("VinyleNoir", (0, y + 0.001, 0), (0.0330, 0.0170, 0.0090), 0.0042, 5)
    for s in (-1, 1): boule(m, "VinyleNoir", (s * 0.0150, y - 0.0050, 0), (0.0074, 0.0125, 0.0054), Matrix.Rotation(s * 0.32, 3, "Y")); m.boite("VinyleGris", (s * 0.0100, y + 0.0092, 0.0008), (0.0090, 0.0022, 0.0058), 0.0009, 3)
    for s, x, h in ((-1, -0.0062, -0.0042), (1, 0.0062, -0.0042)): m.cyl("VinyleGris", (x, y + h, -0.0052), 0.0032, 0.0018, "z", 28, biseau=0.0005); m.cyl("VinyleNoir", (x, y + h, -0.0068), 0.0024, 0.0018, "z", 28, biseau=0.0006)
    for l, h in ((0.0066, 0.0022), (0.0022, 0.0066)): m.boite("VinyleGris", (-0.0112, y + 0.0036, -0.0050), (l, h, 0.0016), 0.0005)
    for dx, dy, mat in ((0, 0.0027, "LedVerte"), (0.0027, 0, "LedRouge"), (0, -0.0027, "LedCyan"), (-0.0027, 0, "LedAmbre")): m.cyl(mat, (0.0112 + dx, y + 0.0036 + dy, -0.0050), 0.00125, 0.0016, "z", 20, biseau=0.0004)
    m.boite("LedViolette", (0, y + 0.0048, -0.0046), (0.0060, 0.0010, 0.0006), 0.0002)


def chat(m):
    chaine(m, "Or"); y = HAUT - 0.0170
    boule(m, "VinyleNoir", (0, y, 0), (0.0172, 0.0148, 0.0128))
    for s in (-1, 1):
        o = len(m.formes); tour(m, "VinyleNoir", (0, 0, 0), [(0, 0.0125), (0.0020, 0.0095), (0.0070, -0.002)], 4); tour(m, "VinyleRose", (0, 0, -0.0016), [(0, 0.0098), (0.0050, -0.001)], 4)
        for f in m.formes[o:]: f.data.transform(Matrix.Translation((s * 0.0102, 0, y + 0.0098)) @ Matrix.Rotation(s * 0.30, 4, "Y") @ Matrix.Rotation(pi / 4, 4, "Z"))
        boule(m, "LedVerte", (s * 0.0064, y + 0.0010, -0.0112), (0.0031, 0.0034, 0.0014)); boule(m, "VinyleNoir", (s * 0.0064, y + 0.0010, -0.0124), (0.0009, 0.0028, 0.0006), seg=16)
        for h in (-1, 1): m.tuyau("VinyleBlanc", [(s * 0.0070, y - 0.0045 + h * 0.0008, -0.0112), (s * 0.0165, y - 0.0045 + h * 0.0024, -0.0115)], 0.00022)
    boule(m, "VinyleRose", (0, y - 0.0036, -0.0128), (0.0015, 0.0011, 0.0008), seg=16)
    for s in (-1, 1): m.tuyau("VinyleGris", [(0, y - 0.0048, -0.0128), (s * 0.0014, y - 0.0066, -0.0124), (s * 0.0032, y - 0.0056, -0.0120)], 0.00030)


def champignon(m):
    chaine(m); y = HAUT - 0.0190
    boule(m, "VinyleRouge", (0, y, 0), (0.0185, 0.0185, 0.0185), coupe=0.0); tour(m, "VinyleBlanc", (0, y, 0), [(0.0180, 0.0002), (0.0165, -0.0016), (0.0090, -0.0022)]); tour(m, "VinyleBlanc", (0, y, 0), [(0.0086, -0.001), (0.0092, -0.0090), (0.0112, -0.0160), (0.0104, -0.0195), (0.0060, -0.0210)])
    for a, h, r in ((-pi / 2, 0.55, 0.0048), (-pi / 2 + 1.05, 0.28, 0.0034), (-pi / 2 - 1.05, 0.28, 0.0034), (-pi / 2 + 2.2, 0.5, 0.0046), (-pi / 2 - 2.2, 0.5, 0.0044), (pi / 2, 0.2, 0.0036), (-pi / 2 + 0.6, 0.9, 0.0030), (-pi / 2 - 0.5, 0.92, 0.0026)):
        d = Vector((math.cos(a) * math.cos(h * 1.3), math.sin(a) * math.cos(h * 1.3), math.sin(h * 1.3))); q = Vector((0, 0, 1)).rotation_difference(d).to_matrix(); boule(m, "VinyleBlanc", (d.x * 0.0181, y + d.z * 0.0181, d.y * 0.0181), (r, 0.0010, r), q, 24)
    yeux(m, y - 0.0085, -0.0096, 0.0038, 0.0014, joues="VinyleRose"); sourire(m, y - 0.0115, -0.0104, 0.0015)


def robot(m):
    chaine(m); y = HAUT - 0.0130
    m.boite("VinyleCiel", (0, y, 0), (0.0270, 0.0210, 0.0200), 0.0050, 5); m.boite("EcranCharm", (0, y, -0.0096), (0.0205, 0.0140, 0.0022), 0.0030, 4); m.cyl("Alu", (0, y + 0.0116, 0), 0.0014, 0.0040, "y", 16)
    for s in (-1, 1): m.boite("LedCyan", (s * 0.0048, y + 0.0014, -0.0108), (0.0030, 0.0046, 0.0006), 0.0002); m.cyl("VinyleGris", (s * 0.0144, y, 0), 0.0046, 0.0030, "x", 28, biseau=0.0008); m.cyl("LedCyan", (s * 0.0160, y, 0), 0.0022, 0.0008, "x", 24)
    m.boite("LedCyan", (0, y - 0.0040, -0.0108), (0.0060, 0.0010, 0.0006), 0.0002); m.boite("VinyleCiel", (0, y - 0.0172, 0.0006), (0.0180, 0.0125, 0.0130), 0.0036, 4); m.cyl("LedAmbre", (0, y - 0.0165, -0.0062), 0.0022, 0.0010, "z", 24)
    for s in (-1, 1): boule(m, "VinyleGris", (s * 0.0112, y - 0.0165, 0), (0.0026, 0.0056, 0.0030)); boule(m, "VinyleGris", (s * 0.0046, y - 0.0246, -0.001), (0.0036, 0.0024, 0.0050))


def donut(m):
    chaine(m, "Or"); y = HAUT - 0.0175; tore(m, "VinyleBiscuit", (0, y, 0.0010), 0.0112, 0.0064, n=24); tore(m, "VinyleRose", (0, y, -0.0008), 0.0112, 0.0060, n=24)
    import random; g = random.Random(4); T = ("VinyleBleu", "VinyleJaune", "VinyleBlanc", "VinyleVert", "VinyleViolet")
    for i in range(34):
        a, b = i * 2.399, g.uniform(-0.95, 0.95); k = 0.0112 + 0.0061 * math.sin(b); o = m.cyl(T[i % 5], (0, 0, 0), 0.00055, 0.0026, "x", 8, biseau=0.0002)
        o.data.transform(Matrix.Translation((k * math.cos(a), -0.0008 - 0.0061 * math.cos(b), y + k * math.sin(a))) @ Matrix.Rotation(g.uniform(0, pi), 4, "Y"))


def planete(m):
    chaine(m, "Or"); y = HAUT - 0.0175; boule(m, "VinyleViolet", (0, y, 0), 0.0135, seg=48)
    for h, e in ((0.0052, 0.0010), (-0.0010, 0.0016), (-0.0068, 0.0009)): r = math.sqrt(0.0135 ** 2 - h * h) + 0.00012; tour(m, "VinyleRose", (0, y + h, 0), [(r - 0.0006, e), (r, e * 0.6), (r + 0.0002, 0), (r, -e * 0.6), (r - 0.0006, -e)], 56)
    q = Matrix.Rotation(-0.42, 4, "X") @ Matrix.Rotation(0.30, 4, "Y")
    for r1, r2, mat in ((0.0165, 0.0196, "Or"), (0.0202, 0.0222, "VinyleBiscuit")): o = m.anneau(mat, (0, 0, 0), r1, r2, 0.0008, "y", 72); o.data.transform(Matrix.Translation((0, 0, y)) @ q)


def eclair(m):
    chaine(m, "NoirMetal"); y = HAUT; pts = [(0.0040, 0.0), (0.0122, 0.0), (0.0056, -0.0165), (0.0132, -0.0165), (-0.0080, -0.0440), (-0.0014, -0.0225), (-0.0100, -0.0225)]
    m.decoupe("VinyleNoir", [(x * 1.16 - 0.0004 - 0.004, y - 0.0215 + (h + 0.0215) * 1.09 + 0.0008) for x, h in pts], "z", -0.0018, 0.0034); m.decoupe("LedAmbre", [(x - 0.004, y + h) for x, h in pts], "z", -0.0032, -0.0010)


def diamant(m):
    chaine(m, "Or"); y = HAUT - 0.0010; n = 8
    p = tour(m, "GemmeClaire", (0, y, 0), [(0.0092, 0), (0.0172, -0.0085)], n); p.data.polygons.foreach_set("use_smooth", [False] * len(p.data.polygons)); o = tour(m, "GemmeBleue", (0, y, 0), [(0.0172, -0.0085), (0.0100, -0.0215), (0, -0.0350)], n); o.data.polygons.foreach_set("use_smooth", [False] * len(o.data.polygons))
    m.anneau("Or", (0, y - 0.0086, 0), 0.0162, 0.0176, 0.0013, "y", n)


def puce(m):
    chaine(m, "Or"); y = HAUT - 0.0170; m.boite("VinyleNoir", (0, y, 0), (0.0260, 0.0260, 0.0070), 0.0016, 3); m.boite("Or", (0, y, -0.0036), (0.0170, 0.0170, 0.0010), 0.0009)
    for i in range(5):
        for s in (-1, 1): k = -0.0092 + i * 0.0046; m.boite("Or", (s * 0.0148, y + k, 0), (0.0040, 0.0018, 0.0012), 0.0003); m.boite("Or", (k, y + s * 0.0148, 0), (0.0018, 0.0040, 0.0012), 0.0003)
    m.texte("VinyleNoir", "IA", (0, y, -0.0042), 0.0115, "-z", 0.0003)


def flocon(m):
    chaine(m); y = HAUT - 0.0185; boule(m, "GemmeClaire", (0, y, 0), (0.0040, 0.0040, 0.0026))
    for k in range(6):
        o = len(m.formes); m.boite("Glace", (0, 0.0095, 0), (0.0026, 0.0180, 0.0030), 0.0009)
        for h, l in ((0.0088, 0.0074), (0.0138, 0.0050)):
            for s in (-1, 1): m.boite("Glace", (0, l / 2, 0), (0.0020, l, 0.0024), 0.0007); m.formes[-1].data.transform(Matrix.Translation((0, 0, h)) @ Matrix.Rotation(s * pi / 3.2, 4, "Y"))
        for f in m.formes[o:]: f.data.transform(Matrix.Translation((0, 0, y)) @ Matrix.Rotation(k * pi / 3, 4, "Y"))


def tortue(m):
    chaine(m, "Or"); y = HAUT - 0.0205; boule(m, "VinyleMousse", (0, y, 0.0002), (0.0150, 0.0168, 0.0052)); boule(m, "VinyleVert", (0, y, -0.0006), (0.0138, 0.0156, 0.0094)); boule(m, "VinyleMousse", (0, y + 0.0190, -0.0014), (0.0068, 0.0074, 0.0062)); yeux(m, y + 0.0206, -0.0064, 0.0034, 0.0013)
    for x, h in [(0, 0)] + [(0.0082 * math.cos(k * pi / 3 + pi / 6), 0.0092 * math.sin(k * pi / 3 + pi / 6)) for k in range(6)]:
        z = -0.0006 - 0.0094 * math.sqrt(max(0, 1 - (x / 0.0138) ** 2 - (h / 0.0156) ** 2)); d = Vector((x / 0.0138 ** 2, (z + 0.0006) / 0.0094 ** 2, h / 0.0156 ** 2)).normalized(); o = m.cyl("VinyleMousse", (0, 0, 0), 0.0034 if x or h else 0.0042, 0.0012, "y", 6, biseau=0.0003); o.data.transform(Matrix.Translation((x, z, y + h)) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4())
    for s in (-1, 1): boule(m, "VinyleMousse", (s * 0.0162, y + 0.0092, 0.0004), (0.0034, 0.0084, 0.0024), Matrix.Rotation(s * 0.95, 3, "Y")); boule(m, "VinyleMousse", (s * 0.0124, y - 0.0128, 0.0004), (0.0030, 0.0062, 0.0022), Matrix.Rotation(-s * 0.7, 3, "Y"))


def fantome(m):
    chaine(m); y = HAUT - 0.0155; k = 40; bm = bmesh.new(); t = []
    for i in range(19):
        v = i / 18; ligne = []
        for a in range(k):
            u = a * 2 * pi / k; r = 0.0140 * math.sin(min(v * 2.4, 1) * pi / 2) + max(0, v - 0.42) * 0.0052; h = 0.0140 * math.cos(min(v * 2.4, 1) * pi / 2) - max(0, v - 0.4167) * 0.040
            if v > 0.75: r += (v - 0.75) * 0.0050 * math.cos(u * 7); h += (v - 0.75) * 0.0090 * math.cos(u * 7)
            ligne.append(bm.verts.new((r * math.cos(u), r * math.sin(u) * 0.86, y + h)))
        t.append(ligne)
    for p, q in zip(t, t[1:]):
        for a in range(k): bm.faces.new((p[a], p[(a + 1) % k], q[(a + 1) % k], q[a]))
    bm.faces.new(t[-1]); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); m._objet(bm, "VinyleBlanc"); yeux(m, y + 0.0020, -0.0118, 0.0050, 0.0022, joues="VinyleRose"); boule(m, "VinyleNoir", (0, y - 0.0040, -0.0124), (0.0016, 0.0022, 0.0008), seg=20)
    for s in (-1, 1): boule(m, "VinyleBlanc", (s * 0.0148, y - 0.0080, -0.002), (0.0050, 0.0028, 0.0032), Matrix.Rotation(-s * 0.5, 3, "Y"))


def ananas(m):
    chaine(m, "Or"); y = HAUT - 0.0265; boule(m, "VinyleJaune", (0, y, 0), (0.0122, 0.0158, 0.0122))
    for i in range(9):
        b = -1.15 + i * 0.29
        for a in range(10):
            u = (a + 0.5 * (i % 2)) * pi / 5; d = Vector((math.cos(u) * math.cos(b), math.sin(u) * math.cos(b), math.sin(b))); o = m.cyl("VinyleOrange", (0, 0, 0), 0.0025 * max(0.45, math.cos(b)), 0.0018, "y", 4, r2=0.0005); o.data.transform(Matrix.Translation((d.x * 0.0123, d.y * 0.0123, y + d.z * 0.0158)) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4())
    for etage, n, l, inc in ((0, 7, 0.0092, 0.95), (1, 6, 0.0110, 0.55), (2, 4, 0.0105, 0.2)):
        for a in range(n): o = boule(m, "VinyleVert", (0, 0, 0), (0.0021, l / 2, 0.0009), seg=16); o.data.transform(Matrix.Translation((0, 0, y + 0.0142)) @ Matrix.Rotation((a + etage * 0.4) * 2 * pi / n, 4, "Z") @ Matrix.Rotation(inc, 4, "X") @ Matrix.Translation((0, 0, l / 2)))


CHARMS = {"charm-" + n: (f, F()) for n, f in F(canard=canard, champignon=champignon, donut=donut, fantome=fantome, chat=chat, manette=manette, fusee=fusee, robot=robot, puce=puce, planete=planete, eclair=eclair, diamant=diamant, flocon=flocon, tortue=tortue, ananas=ananas).items()}
C.COMPOSANTS.update(CHARMS); C.VUES.update({f: (0.42, -1.0, 0.16) for f, _ in CHARMS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or CHARMS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or CHARMS: C.photo(n)
