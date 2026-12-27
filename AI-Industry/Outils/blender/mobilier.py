"""Objets de décor de la chambre et du bureau, fabriqués avec Blender. Même repère et mêmes matériaux que composants.py.

    python mobilier.py modeles [identifiant...]   -> Assets/AIIndustry/Art/Composants/deco-*.fbx et materiaux.json
    python mobilier.py apercu <dossier> [identifiant...]   -> une image de contrôle par objet
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector, noise
import composants as C

F = dict


# ---------- Formes ----------

def tourner(ob, centre, angle, axe):
    """Tourne un objet autour d'un point donné dans le repère du jeu ; l'axe est celui de Blender."""
    c = Matrix.Translation((centre[0], centre[2], centre[1])); ob.data.transform(c @ Matrix.Rotation(angle, 4, axe) @ c.inverted()); return ob


def surface(m, mat, f, nu, nv, epaisseur=0.0, ferme=False, vers=None):
    """Nappe f(u, v) -> (X, Y, Z) du jeu, u et v entre 0 et 1. Plusieurs nappes sont cousues bord à bord. « vers » : côté visible d'une nappe ouverte."""
    bm = bmesh.new()
    for h in f if isinstance(f, (list, tuple)) else [f]: _nappe(bm, h, nu, nv, ferme)
    if isinstance(f, (list, tuple)): bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    if epaisseur: bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=epaisseur)
    ob = m._objet(bm, mat)
    if vers and sum((p.normal * p.area for p in ob.data.polygons), Vector()).dot(Vector((vers[0], vers[2], vers[1]))) < 0: ob.data.flip_normals()
    return ob


def _nappe(bm, f, nu, nv, ferme):
    g = [[bm.verts.new((lambda p: (p[0], p[2], p[1]))(f(i / nu, j / nv))) for j in range(nv + 1)] for i in range(nu + (0 if ferme else 1))]
    for i in range(nu):
        for j in range(nv): bm.faces.new((g[i][j], g[(i + 1) % len(g)][j], g[(i + 1) % len(g)][j + 1], g[i][j + 1]))


def coussin(m, mat, c, l, h, p, plis=0.006, graine=1, rot=None):
    """Oreiller : gonflé au centre, pincé aux coins, froissé."""
    d = Vector((graine * 7.1, graine * 3.3, 0))
    def face(s):
        def f(u, v):
            x, z = u * 2 - 1, v * 2 - 1; b = max(0.0, (1 - x ** 4) * (1 - z ** 4)) ** 0.42; k = 1 - 0.07 * (1 - b)
            y = s * h / 2 * b + b * plis * noise.noise(Vector((x * 2.6, z * 2.6, s)) + d) * 2 + b * plis * 0.7 * math.sin(6 * math.atan2(z, x) + 5 * noise.noise(Vector((x, z, 3)) + d))
            q = Vector((x * l / 2 * (k - 0.05 * z * z), z * p / 2 * (k - 0.05 * x * x), y))
            if rot: q = rot @ q
            return c[0] + q.x, c[1] + q.z, c[2] + q.y
        return f
    surface(m, mat, (face(1), face(-1)), 44, 36)


def feuille(m, mat, base, cap, montee, L, l, tombe=0.5, fentes=0):
    """Feuille en cœur qui part de « base » vers l'angle « cap », monte puis retombe."""
    ca, sa = math.cos(cap), math.sin(cap)
    def f(u, v):
        s = v * 2 - 1; w = l / 2 * (math.sin(math.pi * min(1, u * 1.02) ** 0.62) ** 0.8 if 0 < u < 1 else 0)
        if fentes and abs(s) > 0.45: w *= 1 - 0.32 * (0.5 + 0.5 * math.cos(u * fentes * math.pi * 2))
        r = L * u; y = montee * r - tombe * r * r / L + abs(s) ** 1.5 * w * 0.35; q = s * w
        return base[0] + ca * r - sa * q, base[1] + y, base[2] + sa * r + ca * q
    surface(m, mat, f, 14, 6)


def tissu(m, mat, largeur, longueur, centre, obstacles, epaisseur, images=70, n=64, raideur=6, borde=None):
    """Vraie simulation de tissu : la pièce tombe sur les obstacles et garde ses plis. « borde » : le bord -X, jusqu'à cette abscisse, est coincé contre le mur."""
    s = bpy.context.scene
    for ob in obstacles:
        if not ob.modifiers.get("Collision"): ob.modifiers.new("Collision", "COLLISION")
        ob.collision.thickness_outer = 0.006; ob.collision.cloth_friction = 22; ob.collision.damping = 0.8
    nx, ny = n, int(n * longueur / largeur); me = bpy.data.meshes.new("tissu"); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=0.5)
    for v in bm.verts:
        x, y = v.co.x * largeur, v.co.y * longueur; v.co = (centre[0] + x, centre[2] + y, centre[1] + 0.018 * noise.noise(Vector((x * 5, y * 5, longueur))) + 0.006 * noise.noise(Vector((x * 17, y * 17, 2))))
    bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new("tissu", me); bpy.context.collection.objects.link(ob)
    if borde is not None: ob.vertex_groups.new(name="Borde").add([v.index for v in me.vertices if v.co.x < borde], 1, "REPLACE")
    mod = ob.modifiers.new("Tissu", "CLOTH"); r = mod.settings; r.quality = 7; r.mass = 0.35; r.tension_stiffness = r.compression_stiffness = 14; r.shear_stiffness = 6; r.bending_stiffness = raideur; r.air_damping = 1.6
    if borde is not None: r.vertex_group_mass = "Borde"
    mod.collision_settings.use_self_collision = True; mod.collision_settings.self_distance_min = 0.006; mod.collision_settings.distance_min = 0.006; mod.point_cache.frame_end = images
    for i in range(1, images + 1): s.frame_set(i)
    fini = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(ob); s.frame_set(1)
    ob = bpy.data.objects.new("forme", fini); bpy.context.collection.objects.link(ob)
    mince = ob.modifiers.new("E", "SOLIDIFY"); mince.thickness = epaisseur; mince.offset = 1; rond = ob.modifiers.new("S", "SUBSURF"); rond.levels = 1; leger = ob.modifiers.new("L", "DECIMATE"); leger.ratio = 0.22   # les plis restent, pas les facettes inutiles
    bpy.context.view_layer.update(); lisse = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); ob.modifiers.clear(); ob.data = lisse
    lisse.materials.clear(); lisse.materials.append(C.materiau(mat)); lisse.polygons.foreach_set("use_smooth", [True] * len(lisse.polygons))
    while lisse.uv_layers: lisse.uv_layers.remove(lisse.uv_layers[0])
    C.projeter(lisse); m.formes.append(ob); return ob


# ---------- Objets ----------

def lit(m):
    """Lit de 1,04 m sur 2,04 m, tête vers +Z. Le mur touche le côté -X."""
    for s in (-1, 1): m.boite("Chene", (s * 0.505, 0.235, 0), (0.028, 0.15, 1.98), 0.004, 3)
    m.boite("Chene", (0, 0.235, -1.0), (1.04, 0.15, 0.028), 0.004, 3)
    for x in (-0.49, 0.49): m.boite("Chene", (x, 0.13, -0.985), (0.055, 0.26, 0.055), 0.006, 3); m.boite("Chene", (x, 0.44, 0.992), (0.055, 0.88, 0.05), 0.006, 3)
    m.boite("Chene", (0, 0.862, 0.992), (1.046, 0.05, 0.058), 0.01, 4); m.boite("Chene", (0, 0.5, 0.992), (0.95, 0.04, 0.03), 0.004)
    for i in range(11): m.boite("Chene", (-0.42 + i * 0.084, 0.675, 0.992), (0.045, 0.33, 0.016), 0.004, 3)
    for i in range(12): m.boite("BoisClair", (0, 0.29, -0.9 + i * 0.16), (0.98, 0.018, 0.075), 0.004)
    matelas = m.boite("ToileBlanche", (0, 0.41, -0.01), (0.985, 0.2, 1.93), 0.045, 6)
    for y in (0.33, 0.49): m.tuyau("ToileEcrue", [(0.493, y, -0.93), (0.494, y, 0), (0.493, y, 0.92)], 0.004)
    # tiroir de rangement tiré d'un doigt, sous le lit
    m.boite("Chene", (0.5, 0.085, -0.2), (0.022, 0.13, 0.82), 0.004, 3); m.boite("Cuir", (0.514, 0.1, -0.2), (0.004, 0.022, 0.11), 0.0015)
    mur = m.boite("Puce", (-0.56, 0.6, 0), (0.04, 1.6, 2.2), 0); sol = m.boite("Puce", (0.2, -0.02, 0), (3, 0.04, 3), 0); cadre = m.boite("Puce", (0, 0.24, 0), (1.045, 0.16, 2.03), 0.01)
    for o in (mur, sol, cadre): m.formes.remove(o)
    drap = tissu(m, "ToileBlanche", 1.14, 0.44, (0.06, 0.525, 0.42), [matelas, mur, cadre, sol], 0.008, 45, 60, 1, -0.44)
    couette = tissu(m, "ToileRouille", 1.32, 1.42, (0.155, 0.535, -0.33), [matelas, mur, cadre, sol], 0.036, 70, 72, 14, -0.44)
    revers = tissu(m, "ToileEcrue", 1.30, 0.30, (0.15, 0.59, 0.36), [matelas, mur, cadre, sol, couette], 0.026, 50, 72, 10, -0.44)
    tissu(m, "ToileMarine", 1.40, 0.50, (0.2, 0.60, -0.62), [matelas, mur, cadre, sol, couette], 0.007, 60, 84, 1.2, -0.44)
    for o in (mur, sol, cadre): bpy.data.objects.remove(o)
    for o in m.formes: o.modifiers.clear()
    coussin(m, "ToileBlanche", (-0.02, 0.60, 0.73), 0.70, 0.17, 0.44, 0.012, 1, Matrix.Rotation(0.42, 3, "X"))
    coussin(m, "ToileMoutarde", (0.16, 0.645, 0.52), 0.40, 0.13, 0.40, 0.009, 2, Matrix.Rotation(0.22, 3, "Z") @ Matrix.Rotation(0.95, 3, "X"))


TITRES = (("RÉSEAUX", "ToileMarine"), ("ALGÈBRE", "ToileEcrue"), ("LE SILICIUM", "Corail"), ("PIXELS", "Violet"), ("ALGORITHMES", "Vert"), ("CIRCUITS 2", "NoirMetal"), ("ROBOTS", "ToileMoutarde"), ("L'ATOME", "Blanc"),
          ("PROBABILITÉS", "ToileRouille"), ("LOGIQUE", "Bleu"), ("SOUDER", "Menthe"), ("L'ESPACE", "Nuit"), ("MACHINES", "Beige"), ("OPTIQUE", "Rose"), ("C ET C++", "Gris"))


def livre(m, x, titre, mat, e, h, p, penche=0.0):
    avant = len(m.formes); z = -0.005; clair = mat in ("ToileEcrue", "Blanc", "ToileMoutarde", "Menthe", "Beige", "Rose")
    m.boite(mat, (x, h / 2, z - p / 2 + 0.002), (e, h, 0.004), 0.0018, 3)                                          # dos
    for s in (-1, 1): m.boite(mat, (x + s * (e / 2 - 0.0012), h / 2, z), (0.0024, h, p), 0.0008)                      # plats
    m.boite("Papier", (x, h / 2, z + 0.002), (e - 0.005, h - 0.007, p - 0.008), 0.0006)
    for y in (0.1, 0.9): m.boite("Or" if not clair else "Puce", (x, h * y, z - p / 2 - 0.0001), (e * 0.92, 0.0016, 0.0005), 0)
    t = m.texte("Puce" if clair else "Etiquette", titre, (x, h * 0.54, z - p / 2 - 0.0002), min(e * 0.5, h * 1.05 / len(titre)), relief=0.0001); tourner(t, (x, h * 0.54, z - p / 2), math.pi / 2, "Y")
    m.boite("Puce" if clair else "Etiquette", (x, h * 0.17, z - p / 2 - 0.0002), (e * 0.4, e * 0.4, 0.0003), 0.0001)
    if penche:
        for o in m.formes[avant:]: tourner(o, (x + e / 2, 0, 0), penche, "Y")


def livres(m, n=11, graine=3):
    g = random.Random(graine); x = 0.0
    for i in range(n):
        titre, mat = TITRES[(i * 4 + graine) % len(TITRES)]; e = g.uniform(0.019, 0.038); livre(m, x + e / 2, titre, mat, e, g.uniform(0.17, 0.235), g.uniform(0.125, 0.15)); x += e + 0.0012
    livre(m, x + 0.049, TITRES[(n * 4 + graine) % 15][0], TITRES[(n * 4 + graine) % 15][1], 0.024, 0.2, 0.14, -0.2)


def pile(m):
    y = 0.0
    for i, (l, p, mat, a) in enumerate(((0.2, 0.15, "ToileMarine", 0.05), (0.18, 0.135, "ToileMoutarde", -0.12), (0.165, 0.12, "Corail", 0.2))):
        e = 0.024 - i * 0.003; avant = len(m.formes)
        for s in (0, 1): m.boite(mat, (0, y + 0.0014 + s * (e - 0.0028), 0), (l, 0.0028, p), 0.001)
        m.boite("Papier", (0.003, y + e / 2, 0), (l - 0.008, e - 0.005, p - 0.007), 0.0008); m.boite(mat, (-l / 2 + 0.0015, y + e / 2, 0), (0.003, e, p), 0.001)
        for o in m.formes[avant:]: tourner(o, (0, 0, 0), a, "Z")
        y += e


def casque(m):
    """Casque audio posé sur son support en bois."""
    m.cyl("Chene", (0, 0.008, 0), 0.062, 0.016, "y", 48, biseau=0.003); m.cyl("Chene", (0, 0.125, 0), 0.008, 0.225, "y", 24); m.boite("Chene", (0, 0.24, 0), (0.05, 0.018, 0.04), 0.008, 4)
    arc = [(0.084 * math.cos(a), 0.165 + 0.092 * math.sin(a), 0) for a in [math.pi * (k / 8 * 1.16 - 0.08) for k in range(9)]]
    m.tuyau("NoirMetal", arc, 0.0055); m.tuyau("Caoutchouc", [(x * 0.96, y - 0.004, 0) for x, y, _ in arc[2:7]], 0.0098)
    for s in (-1, 1):
        m.cyl("NoirMetal", (s * 0.086, 0.135, 0), 0.036, 0.022, "x", 48, biseau=0.005); m.anneau("Corail", (s * 0.0985, 0.135, 0), 0.022, 0.0245, 0.0016, "x", 48); m.cyl("Laque", (s * 0.098, 0.135, 0), 0.022, 0.001, "x", 48)
        m.anneau("Cuir", (s * 0.066, 0.135, 0), 0.018, 0.037, 0.02, "x", 48); m.boite("Alu", (s * 0.087, 0.172, 0), (0.005, 0.03, 0.013), 0.002)
    m.tuyau("CableNoir", [(-0.086, 0.099, 0), (-0.088, 0.05, -0.02), (-0.05, 0.004, -0.06), (0.02, 0.004, -0.075), (0.07, 0.004, -0.05)], 0.0016)


def robot(m):
    """Vieux robot de fer-blanc."""
    for s in (-1, 1):
        m.boite("Corail", (s * 0.018, 0.009, -0.004), (0.026, 0.018, 0.04), 0.005, 3); m.cyl("Alu", (s * 0.018, 0.03, 0), 0.009, 0.03, "y", 20)
        m.tuyau("Alu", [(s * 0.036, 0.088, 0), (s * 0.055, 0.084, -0.002), (s * 0.058, 0.06, -0.01), (s * 0.056, 0.05, -0.022)], 0.0055); m.cyl("Corail", (s * 0.056, 0.047, -0.027), 0.009, 0.012, "z", 20, biseau=0.002)
    m.boite("Bleu", (0, 0.073, 0), (0.066, 0.062, 0.044), 0.007, 4); m.boite("Alu", (0, 0.078, -0.0225), (0.044, 0.034, 0.003), 0.003, 3); m.cyl("Alu", (0, 0.108, 0), 0.011, 0.01, "y", 20)
    for i, c in enumerate(("Corail", "ToileMoutarde", "Vert")): m.cyl(c, (-0.013 + i * 0.013, 0.071, -0.0245), 0.0042, 0.003, "z", 20, biseau=0.0008)
    m.boite("Puce", (0, 0.086, -0.0242), (0.032, 0.008, 0.001), 0.0005); m.boite("Alu", (0, 0.132, 0), (0.054, 0.04, 0.042), 0.008, 4)
    for s in (-1, 1): m.cyl("Laque", (s * 0.012, 0.135, -0.0215), 0.0085, 0.003, "z", 24); m.cyl("LedAmbre", (s * 0.012, 0.135, -0.0235), 0.0045, 0.0014, "z", 20); m.cyl("Corail", (s * 0.03, 0.132, 0), 0.009, 0.008, "x", 20, biseau=0.0015)
    for i in range(5): m.boite("Puce", (-0.01 + i * 0.005, 0.1195, -0.0212), (0.0022, 0.005, 0.001), 0)
    m.cyl("Alu", (0, 0.162, 0), 0.0018, 0.022, "y", 10); m.cyl("Corail", (0, 0.175, 0), 0.006, 0.011, "y", 20, biseau=0.0035)


def pothos(m, tiges=9, longueur=0.55, graine=5):
    """Plante retombante dans son pot de grès : les tiges passent devant (-Z)."""
    g = random.Random(graine)
    surface(m, "Ceramique", lambda u, v: (lambda r, a: (r * math.cos(a), 0.13 * v, r * math.sin(a)))(0.05 + 0.028 * math.sin(v * 2.2), u * 2 * math.pi), 48, 12, 0.004, True); m.cyl("Ceramique", (0, 0.003, 0), 0.05, 0.006, "y", 48); m.cyl("Terre", (0, 0.118, 0), 0.07, 0.006, "y", 32)
    for y in (0.04, 0.052): m.anneau("ToileEcrue", (0, y, 0), 0.05 + 0.028 * math.sin(y / 0.13 * 2.2), 0.0535 + 0.028 * math.sin(y / 0.13 * 2.2), 0.003, "y", 48)
    for i in range(tiges):
        a = -math.pi / 2 + (i / (tiges - 1) - 0.5) * 4.6 + g.uniform(-0.1, 0.1); L = longueur * g.uniform(0.3, 1) * (1 if math.sin(a) < 0.2 else 0.25); ca, sa = math.cos(a), math.sin(a)
        pts = [(0.03 * ca, 0.12, 0.03 * sa), (0.075 * ca, 0.17, 0.075 * sa), (0.115 * ca, 0.12, 0.115 * sa)]; k = 0.12
        while k > 0.12 - L: k -= 0.07; pts.append((0.12 * ca + g.uniform(-0.02, 0.02), k, 0.12 * sa + g.uniform(-0.012, 0.012)))
        m.tuyau("FeuilleClaire", pts, 0.0017)
        for j, p in enumerate(pts[1:]):
            for _ in range(2 if j < 2 else 1): t = g.uniform(0.045, 0.075) * (1 - 0.3 * j / len(pts)); feuille(m, g.choice(("Feuille", "Feuille", "FeuilleClaire")), p, a + g.uniform(-1.3, 1.3), g.uniform(0.1, 0.7), t, t * 0.8, g.uniform(0.6, 1.3))
    for _ in range(14): t = g.uniform(0.05, 0.08); feuille(m, g.choice(("Feuille", "FeuilleClaire")), (g.uniform(-0.03, 0.03), 0.13 + g.uniform(0, 0.05), g.uniform(-0.03, 0.03)), g.uniform(0, 6.28), g.uniform(0.3, 1.1), t, t * 0.8, 0.7)


def guitare(m):
    """Guitare folk pendue au mur, dos en Z = 0. L'origine est au crochet."""
    def contour(t):
        a = t * 2 * math.pi; y = math.cos(a); r = 0.158 + 0.038 * -y - 0.052 * math.exp(-((y - 0.12) / 0.33) ** 2)
        return r * math.sin(a) / max(0.62, abs(math.sin(a)) ** 0.35) * 0.98, -0.77 + 0.235 * y
    n = 72
    def flanc(u, v): x, y = contour(u); return x, y, -0.012 - 0.088 * v
    surface(m, "Bois", flanc, n, 2, 0.002, True)
    for z, mat in ((-0.012, "Bois"), (-0.1, "BoisClair")): surface(m, mat, lambda u, v, z=z: (contour(u)[0] * v, -0.77 + (contour(u)[1] + 0.77) * v, z - 0.003 * (1 - v ** 4) * (1 if z < -0.05 else -1)), n, 8, 0, True, (0, 0, -1 if z < -0.05 else 1))
    for z in (-0.013, -0.1005): m.tuyau("ToileEcrue", [(*contour(i / 36), z) for i in range(37)], 0.0026)
    y0 = -0.70; m.cyl("Puce", (0, y0, -0.1036), 0.047, 0.0006, "z", 48); m.anneau("ToileEcrue", (0, y0, -0.1038), 0.049, 0.0515, 0.0008, "z", 64); m.anneau("Bois", (0, y0, -0.1038), 0.0525, 0.0575, 0.0008, "z", 64)
    m.boite("Bois", (0, -0.36, -0.097), (0.052, 0.5, 0.02), 0.007, 4); m.boite("Noir", (0, -0.40, -0.1095), (0.05, 0.56, 0.006), 0.0015)
    for i in range(17): y = -0.115 - 0.56 * (1 - 0.944 ** (i + 1)) * 1.35; m.boite("Alu", (0, y, -0.1129), (0.049, 0.0014, 0.0014), 0)
    for y in (-0.21, -0.28, -0.345, -0.42): m.cyl("Etiquette", (0, y, -0.1126), 0.003, 0.0004, "z", 16)
    m.boite("Bois", (0, -0.045, -0.092), (0.07, 0.15, 0.014), 0.005, 3); m.boite("Etiquette", (0, -0.117, -0.1125), (0.05, 0.005, 0.006), 0.001); m.boite("Noir", (0, -0.875, -0.107), (0.13, 0.024, 0.008), 0.003, 3); m.boite("Etiquette", (0, -0.871, -0.1125), (0.074, 0.003, 0.005), 0.0006)
    for i in range(6): x = (i - 2.5) / 2.5; m.tuyau("Alu" if i > 2 else "Bronze", [(x * 0.021, -0.02 - abs(x) * 0.05, -0.1), (x * 0.02, -0.117, -0.1155), (x * 0.026, -0.871, -0.1155), (x * 0.026, -0.878, -0.111)], 0.0005 + 0.00025 * (5 - i) / 5)
    for i in range(3):
        for s in (-1, 1): m.cyl("Alu", (s * 0.022, -0.012 - i * 0.034, -0.101), 0.0035, 0.008, "z", 14); m.cyl("Alu", (s * 0.041, -0.012 - i * 0.034, -0.092), 0.0022, 0.016, "x", 10); m.boite("Etiquette", (s * 0.053, -0.012 - i * 0.034, -0.092), (0.012, 0.014, 0.006), 0.003, 3)
    m.boite("Chene", (0, -0.03, -0.01), (0.09, 0.14, 0.02), 0.006, 3)
    for s in (-1, 1): m.tuyau("Caoutchouc", [(s * 0.012, -0.095, -0.015), (s * 0.03, -0.1, -0.05), (s * 0.034, -0.098, -0.1), (s * 0.03, -0.085, -0.118)], 0.0058)


def planche(m):
    """Skateboard accroché au mur, dessous visible ; long de 80 cm selon Y."""
    def f(u, v):
        y = (u - 0.5) * 0.8; x = v * 2 - 1; bout = max(0.0, abs(y) - 0.3) / 0.1; return x * 0.102 * math.sqrt(max(0.0, 1 - bout ** 2.4 * 0.98)), y, -0.075 + 0.05 * max(0.0, abs(y) - 0.25) ** 1.3 * 9 + 0.006 * (1 - x * x)
    surface(m, "Nuit", f, 60, 10, 0.011)
    g = random.Random(2)
    for i in range(7): y = -0.23 + i * 0.075; ob = m.boite(("Corail", "ToileMoutarde", "Menthe")[i % 3], (0, y, -0.0765), (0.17 - 0.014 * abs(i - 3), 0.016, 0.0016), 0.0004); tourner(ob, (0, y, 0), 0.42, "Y")
    for s in (-1, 1):
        y = s * 0.215; m.boite("Alu", (0, y, -0.083), (0.055, 0.08, 0.008), 0.003, 3); m.boite("Alu", (0, y, -0.103), (0.03, 0.036, 0.034), 0.008, 3); m.cyl("Alu", (0, y, -0.118), 0.0075, 0.15, "x", 20); m.cyl("Corail", (0, y - s * 0.012, -0.096), 0.011, 0.014, "z", 24)
        for t in (-1, 1): m.cyl("Etiquette", (t * 0.088, y, -0.118), 0.026, 0.032, "x", 40, biseau=0.005); m.cyl("Alu", (t * 0.1045, y, -0.118), 0.011, 0.002, "x", 24); m.cyl("Corail", (t * 0.1055, y, -0.118), 0.004, 0.002, "x", 12)
        for a in (-1, 1): m.tuyau("NoirMetal", [(a * 0.07, s * 0.12, 0), (a * 0.09, s * 0.12, -0.03), (a * 0.108, s * 0.12, -0.07), (a * 0.104, s * 0.12, -0.092)], 0.004)


def guirlande(m):
    """Guirlande de photos et d'ampoules sur 1,1 m, tenue par de petites pinces."""
    g = random.Random(8); L = 0.55; f = lambda x: -0.1 * (1 - (x / L) ** 2); m.tuyau("CableNoir", [(x, f(x), -0.008) for x in [(-1 + i / 6) * L for i in range(13)]], 0.0012)
    for s in (-1, 1): m.cyl("Alu", (s * L, 0, -0.005), 0.004, 0.01, "z", 16)
    for i in range(14): x = -L + (i + 0.5) * 2 * L / 14; m.cyl("Noir", (x, f(x) - 0.004, -0.008), 0.003, 0.009, "y", 12); m.cyl("LedAmbre", (x, f(x) - 0.014, -0.008), 0.0052, 0.013, "y", 14, r2=0.003, biseau=0.0015)
    scenes = (("Bleu", "Vert"), ("Corail", "ToileMarine"), ("ToileMoutarde", "Nuit"), ("Menthe", "Beige"), ("Violet", "Rose"))
    for i, (ciel, sol) in enumerate(scenes):
        x = -0.4 + i * 0.2; y = f(x) - 0.062; a = g.uniform(-0.09, 0.09); avant = len(m.formes)
        m.boite("Papier", (x, y, -0.0075), (0.084, 0.1, 0.0008), 0.0002); m.boite(ciel, (x, y + 0.008, -0.0081), (0.072, 0.07, 0.0004), 0)
        m.boite(sol, (x, y - 0.014, -0.0084), (0.072, 0.026, 0.0004), 0); m.cyl("Etiquette", (x + 0.018, y + 0.026, -0.0084), 0.008, 0.0004, "z", 24); m.lignes("Gris", (x, y - 0.039, -0.0081), 0.04, 1, 0.003, h=0.0012, graine=i)
        for k in range(3): o = m.boite(sol, (x - 0.02 + k * 0.02, y - 0.002 + 0.004 * (k % 2), -0.0086), (0.02, 0.02, 0.0004), 0); tourner(o, (x - 0.02 + k * 0.02, y - 0.002, 0), math.pi / 4, "Y")
        m.boite("BoisClair", (x, y + 0.054, -0.0095), (0.006, 0.026, 0.006), 0.0015)
        for o in m.formes[avant:]: tourner(o, (x, y + 0.055, 0), a, "Y")


def outils(m):
    """Panneau perforé avec les outils du monteur de PC, au mur au-dessus de l'établi."""
    l, h = 0.66, 0.52; m.boite("Chene", (0, 0, -0.018), (l, h, 0.012), 0.003, 3)
    for s in (-1, 1): m.boite("NoirMetal", (s * (l / 2 - 0.05), 0, -0.006), (0.03, h * 0.8, 0.012), 0.001)
    for i in range(20):
        for j in range(15): m.cyl("Puce", (-0.304 + i * 0.032, -0.224 + j * 0.032, -0.0241), 0.0032, 0.0006, "z", 10)
    z = -0.038
    for i, c in enumerate(("Corail", "Bleu", "ToileMoutarde", "Vert", "Noir")):   # tournevis
        x = -0.272 + i * 0.048; k = 1 - i * 0.09; m.tuyau("Alu", [(x - 0.012, 0.16, -0.024), (x - 0.012, 0.16, z - 0.012)], 0.0018); m.tuyau("Alu", [(x + 0.012, 0.16, -0.024), (x + 0.012, 0.16, z - 0.012)], 0.0018)
        m.cyl(c, (x, 0.165 + 0.045 * k, z), 0.0125, 0.09 * k, "y", 8, biseau=0.004); m.cyl("Noir", (x, 0.162, z), 0.0095, 0.012, "y", 24); m.cyl("Alu", (x, 0.155 - 0.06 * k, z), 0.003, 0.12 * k, "y", 16); m.cyl("Acier", (x, 0.155 - 0.125 * k, z), 0.003, 0.012, "y", 6, r2=0.0012)
    for s in (-1, 1):   # pince coupante
        m.tuyau("Corail", [(0.06 + s * 0.002, 0.13, z), (0.06 + s * 0.022, 0.09, z), (0.06 + s * 0.026, 0.05, z), (0.06 + s * 0.018, 0.0, z)], 0.0068); m.tuyau("Acier", [(0.06 - s * 0.004, 0.128, z), (0.06 + s * 0.011, 0.16, z), (0.06 + s * 0.003, 0.188, z)], 0.005)
    m.cyl("Acier", (0.06, 0.135, z), 0.0095, 0.012, "z", 28, biseau=0.0015); m.cyl("Alu", (0.06, 0.08, -0.03), 0.0025, 0.03, "z", 12)
    for i, (c, r) in enumerate((("CableBleu", 0.048), ("CableCorail", 0.04))):   # rouleaux de câble
        x = 0.16 + i * 0.112; m.cyl("Alu", (x, 0.155 + r * 0.7, -0.036), 0.004, 0.04, "z", 14)
        for k in range(5): a = k * 1.3; m.anneau(c, (x + 0.002 * math.cos(a), 0.15 + 0.002 * math.sin(a), -0.029 - k * 0.0048), r - 0.006, r - 0.001, 0.0045, "z", 56)
        m.boite("Etiquette", (x, 0.15 - r + 0.004, -0.04), (0.012, 0.016, 0.03), 0.002)
    m.boite("Chene", (0.02, -0.13, -0.062), (0.58, 0.012, 0.085), 0.003, 3); [m.boite("NoirMetal", (x, -0.148, -0.05), (0.012, 0.03, 0.05), 0.002) for x in (-0.22, 0.26)]
    for i, c in enumerate(("Or", "Alu", "Cuivre", "NoirMetal")):   # bocaux de vis
        x = -0.215 + i * 0.066; m.cyl("Verre", (x, -0.093, -0.064), 0.025, 0.058, "y", 32, biseau=0.004); m.cyl("Alu", (x, -0.058, -0.064), 0.0258, 0.014, "y", 32, biseau=0.002); g = random.Random(i)
        for _ in range(26): a, r = g.uniform(0, 6.28), g.uniform(0, 0.016); m.cyl(c, (x + r * math.cos(a), -0.118 + g.uniform(0, 0.024), -0.064 + r * math.sin(a)), 0.0032, 0.007, g.choice("xyz"), 8)
    m.boite("Bleu", (0.13, -0.096, -0.062), (0.11, 0.056, 0.062), 0.004, 3); m.boite("Etiquette", (0.13, -0.096, -0.0936), (0.07, 0.03, 0.0008), 0.002); m.texte("Puce", "VIS M3", (0.13, -0.097, -0.0941), 0.013); m.cyl("Etiquette", (0.25, -0.106, -0.064), 0.026, 0.036, "y", 40, biseau=0.002); m.cyl("Corail", (0.25, -0.106, -0.064), 0.0175, 0.0366, "y", 32)
    m.texte("NoirMetal", "ATELIER", (-0.2, -0.215, -0.0243), 0.022)


def enceinte(m):
    m.boite("Bois", (0, 0.098, 0), (0.112, 0.19, 0.13), 0.006, 4); m.boite("Noir", (0, 0.098, -0.066), (0.1, 0.178, 0.004), 0.003, 3); [m.cyl("Caoutchouc", (x, 0.002, z), 0.008, 0.005, "y", 16) for x in (-0.04, 0.04) for z in (-0.045, 0.045)]
    m.anneau("NoirMetal", (0, 0.068, -0.069), 0.036, 0.042, 0.005, "z", 56); m.anneau("Caoutchouc", (0, 0.068, -0.0695), 0.028, 0.036, 0.006, "z", 56); m.cyl("Gris", (0, 0.068, -0.067), 0.028, 0.004, "z", 48, r2=0.02); m.cyl("ToileMoutarde", (0, 0.068, -0.07), 0.0125, 0.007, "z", 32, biseau=0.003)
    m.anneau("NoirMetal", (0, 0.142, -0.069), 0.0175, 0.022, 0.004, "z", 40); m.cyl("ToileMoutarde", (0, 0.142, -0.069), 0.0165, 0.006, "z", 32, biseau=0.0028); m.boite("Alu", (0, 0.018, -0.0685), (0.024, 0.005, 0.001), 0.0003)


def tasse(m):
    prof = [(0.0, 0.0), (0.034, 0.0), (0.0385, 0.005), (0.04, 0.03), (0.04, 0.088), (0.0385, 0.09), (0.0365, 0.088), (0.0362, 0.03), (0.033, 0.008), (0.0, 0.007)]
    surface(m, "Ceramique", lambda u, v: (lambda k: (lambda r, y, a: (r * math.cos(a), y, r * math.sin(a)))(*prof[k], u * 2 * math.pi))(round(v * (len(prof) - 1))), 48, len(prof) - 1, 0, True)
    m.tuyau("Ceramique", [(0.038, 0.072, 0), (0.062, 0.07, 0), (0.066, 0.045, 0), (0.056, 0.024, 0), (0.038, 0.02, 0)], 0.0052); m.cyl("Cafe", (0, 0.073, 0), 0.036, 0.001, "y", 40); m.texte("Corail", "IA", (0, 0.046, -0.0402), 0.026, relief=0.0008)
    m.cyl("Cuir", (0, -0.0005, 0), 0.05, 0.003, "y", 48, biseau=0.0008)


def crayons(m):
    m.anneau("NoirMetal", (0, 0.048, 0), 0.033, 0.036, 0.094, "y", 40); m.cyl("NoirMetal", (0, 0.002, 0), 0.036, 0.003, "y", 40); g = random.Random(6)
    for i, c in enumerate(("ToileMoutarde", "Corail", "Bleu", "Vert", "Etiquette", "Violet")):
        a = i * 1.05; h = g.uniform(0.13, 0.17); b, t = (0.012 * math.cos(a + 2.5), 0.006, 0.012 * math.sin(a + 2.5)), (0.03 * math.cos(a), h, 0.03 * math.sin(a)); f = lambda k: tuple(b[q] + (t[q] - b[q]) * k for q in range(3))
        m.tuyau(c, [f(0), f(0.5), f(0.93)], 0.0036); m.tuyau("BoisClair", [f(0.93), f(0.96), f(0.985)], 0.0024); m.tuyau("Puce", [f(0.985), f(0.99), f(1.0)], 0.0011)


def notes(m):
    """Trois petits mots collés au bord de l'écran."""
    for i, (x, y, c, a, t) in enumerate(((0, 0, "ToileMoutarde", 0.06, "GPU !"), (0.005, -0.066, "Rose", -0.05, "PÂTE"), (-0.004, -0.13, "Menthe", 0.03, "v2 ?"))):
        avant = len(m.formes); surface(m, c, lambda u, v: (x + (u - 0.5) * 0.056, y + (v - 0.5) * 0.056, -0.0008 - 0.006 * (1 - v) ** 3), 6, 8, vers=(0, 0, -1)); m.texte("Puce", t, (x, y + 0.006, -0.0022), 0.0135, relief=0.0001)
        for o in m.formes[avant:]: tourner(o, (x, y, 0), a, "Y")


def sac(m):
    """Sac à dos posé contre un mur."""
    def corps(l, h, p, c, mat, e=2.6, gr=1):
        def f(u, v):
            a, b = u * 2 * math.pi, (v - 0.5) * math.pi; sg = lambda t, k: math.copysign(abs(t) ** (2 / k), t); k = 1 + 0.03 * noise.noise(Vector((math.cos(a) * 2, math.sin(a) * 2, v * 4 + gr)))
            return c[0] + l / 2 * sg(math.cos(b), e) * sg(math.cos(a), e) * k, c[1] + h / 2 * sg(math.sin(b), e), c[2] + p / 2 * sg(math.cos(b), e) * sg(math.sin(a), e) * k * (1 + 0.12 * (0.5 - v))
        surface(m, mat, f, 56, 28, 0, True)
    corps(0.30, 0.44, 0.19, (0, 0.22, -0.11), "ToileMarine"); corps(0.24, 0.2, 0.08, (0, 0.145, -0.2), "ToileMarine", 3, 5); m.boite("Cuir", (0, 0.035, -0.115), (0.285, 0.06, 0.18), 0.02, 4)
    m.tuyau("Or", [(-0.143, 0.24, -0.15), (-0.125, 0.37, -0.165), (0, 0.418, -0.158), (0.125, 0.37, -0.165), (0.143, 0.24, -0.15)], 0.0024); m.boite("Cuir", (0.13, 0.27, -0.168), (0.008, 0.034, 0.003), 0.001); m.boite("Cuir", (0, 0.3, -0.206), (0.07, 0.045, 0.003), 0.004, 3); m.texte("Or", "VOLT", (0, 0.3, -0.2082), 0.016, relief=0.0003)
    m.tuyau("Or", [(-0.09, 0.215, -0.226), (0, 0.222, -0.236), (0.09, 0.215, -0.226)], 0.002); m.tuyau("Cuir", [(-0.03, 0.425, -0.09), (-0.026, 0.47, -0.088), (0.026, 0.47, -0.088), (0.03, 0.425, -0.09)], 0.006)


def carton(m):
    """Carton de souvenirs, ouvert."""
    l, h, p = 0.4, 0.22, 0.3; e = 0.004
    for s in (-1, 1): m.boite("Carton", (s * l / 2, h / 2, 0), (e, h, p), 0.001); m.boite("Carton", (0, h / 2, s * p / 2), (l, h, e), 0.001); o = m.boite("Carton", (s * (l / 2 + 0.055), h, 0), (0.11, e, p), 0.001); tourner(o, (s * l / 2, h, 0), s * 0.55, "Y"); o = m.boite("Carton", (0, h, s * (p / 2 + 0.05)), (l, e, 0.1), 0.001); tourner(o, (0, h, s * p / 2), -s * 0.8, "X")
    m.boite("Carton", (0, 0.003, 0), (l, e, p), 0); m.texte("Puce", "SOUVENIRS", (0, h * 0.26, -p / 2 - 0.0022), 0.04); m.boite("Beige", (0.05, h - 0.02, 0.02), (0.18, 0.09, 0.14), 0.01, 3); m.boite("Gris", (0.05, h + 0.026, 0.02), (0.1, 0.006, 0.03), 0.002); coussin(m, "ToileGrise", (-0.09, h - 0.02, 0), 0.2, 0.12, 0.22, 0.01, 4)


OBJETS = {
    "deco-lit": (lit, F()), "deco-livres": (livres, F()), "deco-pile": (pile, F()), "deco-casque": (casque, F()), "deco-robot": (robot, F()),
    "deco-pothos": (pothos, F()), "deco-plante": (pothos, F(tiges=6, longueur=0.16, graine=9)), "deco-guitare": (guitare, F()), "deco-planche": (planche, F()), "deco-guirlande": (guirlande, F()), "deco-outils": (outils, F()),
    "deco-enceinte": (enceinte, F()), "deco-tasse": (tasse, F()), "deco-crayons": (crayons, F()), "deco-notes": (notes, F()), "deco-sac": (sac, F()), "deco-carton": (carton, F()),
}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (0.45, -1.0, 0.38) for f, _ in OBJETS.values()}); C.VUES[lit] = (0.9, -1.0, 0.75)

if __name__ == "__main__":
    action = sys.argv[1]
    if action == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
