"""Le quartier, fabriqué avec Blender : maisons, toits, arbres, voitures et mobilier de rue. Même repère que composants.py.

    python exterieur.py modeles [identifiant...]   -> Assets/AIIndustry/Art/Composants/rue-*.fbx et materiaux.json
    python exterieur.py apercu <dossier> [identifiant...]   -> une image de contrôle par objet
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector, noise
import composants as C
from mobilier import surface

F = dict
V = lambda x, y, z: Vector((x, z, y))   # repère du jeu -> Blender


# ---------- Plantes ----------

def tige(m, mat, pts, r0, r1, seg=8):
    """Branche qui s'affine, suivant une suite de points du jeu."""
    bm = bmesh.new(); tours = []; n = len(pts) - 1
    for i, p in enumerate(pts):
        d = (pts[min(n, i + 1)] - pts[max(0, i - 1)]).normalized(); a = d.orthogonal().normalized() if not tours else (a - d * a.dot(d)).normalized(); b = d.cross(a); r = r0 + (r1 - r0) * i / n
        tours.append([bm.verts.new(p + (a * math.cos(k * 2 * math.pi / seg) + b * math.sin(k * 2 * math.pi / seg)) * r) for k in range(seg)])
    for i in range(n):
        for k in range(seg): bm.faces.new((tours[i][k], tours[i][(k + 1) % seg], tours[i + 1][(k + 1) % seg], tours[i + 1][k]))
    return m._objet(bm, mat)


def cartes(m, mat, liste):
    """Rameaux plats découpés. Chacun : (pied, haut, côté, éclairage, ombre 0-1, souplesse 0-1) en vecteurs Blender.
    La normale est celle du volume entier, pour une lumière douce ; la couleur porte l'ombre et la prise au vent."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); col = bm.loops.layers.float_color.new("Color"); normales = []
    for pied, haut, cote, n, ombre, souple in liste:
        f = bm.faces.new([bm.verts.new(p) for p in (pied - cote / 2, pied + cote / 2, pied + cote / 2 + haut, pied - cote / 2 + haut)])
        for l, (u, v) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = (u, v); l[col] = (ombre, souple * (0.35 + 0.65 * v), 0, 1); normales.append(n.normalized())
    me = bpy.data.meshes.new("cartes"); bm.to_mesh(me); bm.free(); me.materials.append(C.materiau(mat)); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set(normales)
    ob = bpy.data.objects.new("cartes", me); bpy.context.collection.objects.link(ob); m.formes.append(ob); return ob


def hasard(g): return Vector((g.gauss(0, 1), g.gauss(0, 1), g.gauss(0, 1))).normalized()


def arbre(m, hauteur=6.5, tronc=1.9, largeur=2.4, graine=1, feuille="PlanteRameau", elance=1.0, rameaux=430):
    g = random.Random(graine); bouts = []
    centre = Vector((0, 0, tronc + (hauteur - tronc) * 0.48)); demi = Vector((largeur, largeur, (hauteur - tronc) * 0.62)); dehors = lambda p: sum(((a - b) / c) ** 2 for a, b, c in zip(p, centre, demi)) > 0.8
    def pousse(p, d, l, r, niveau):
        pts = [p]
        for i in range(5):
            d = (d + hasard(g) * 0.16 + Vector((0, 0, 0.07 if niveau else 0.02))).normalized(); q = pts[-1] + d * l / 5
            if niveau and i > 1 and dehors(q): break
            pts.append(q)
        tige(m, "Ecorce", pts, r, r * 0.5, 9 if niveau < 2 else 5); bouts.extend((q, niveau) for q in pts[2:] if niveau)
        if niveau == 3: return
        for k in range((5, 4, 3)[niveau]):
            a = g.uniform(0, 1) + k * 2.4; s = Vector((math.cos(a), math.sin(a), 0)); q = pts[-1 - g.choice((0, 1, 2) if niveau else (0, 1))]; pousse(q, (d * (0.75 if niveau else 0.9) + s * g.uniform(0.6, 1.05) / elance).normalized(), l * (g.uniform(0.62, 0.86) if niveau else g.uniform(0.62, 0.8) * (hauteur - tronc) / tronc * 0.62), r * 0.46, niveau + 1)
    pousse(Vector((0, 0, -0.15)), Vector((0, 0, 1)), tronc, 0.055 * hauteur ** 0.75, 0)
    for k in range(5): a = k * 1.26 + 0.3; tige(m, "Ecorce", [Vector((math.cos(a) * 0.06, math.sin(a) * 0.06, 0.34)), Vector((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.05)), Vector((math.cos(a) * 0.42, math.sin(a) * 0.42, -0.06))], 0.09, 0.03, 7)   # racines
    liste = []
    for i in range(rameaux):
        if i % 3 and bouts: p = g.choice(bouts)[0] + hasard(g) * 0.35
        else: p = centre + Vector([a * b for a, b in zip(hasard(g) * g.uniform(0.62, 0.95), demi)])
        q = Vector([(a - b) / c for a, b, c in zip(p, centre, demi)]); d = q.length
        if d > 1: q /= d; p = centre + Vector([a * b for a, b in zip(q, demi)]); d = 1
        sort = (q * 0.9 + hasard(g) * 0.55 + Vector((0, 0, 0.25))).normalized(); t = g.uniform(0.75, 1.15) * (0.42 + largeur * 0.16); cote = sort.cross(hasard(g)).normalized() * t
        liste.append((p - sort * t * 0.35, sort * t, cote, q + Vector((0, 0, 0.35)), 0.42 + 0.58 * min(1, d ** 2 * 0.8 + 0.2 * (q.z + 1) / 2), 0.5 + 0.5 * d))
    cartes(m, feuille, liste)


def sapin(m, hauteur=9.0, largeur=2.1, graine=1, couronnes=21):
    """Conifère : tronc droit, couronnes de branches qui retombent, plus courtes vers la cime."""
    g = random.Random(graine); liste = []; tige(m, "Ecorce", [Vector((g.uniform(-0.05, 0.05), g.uniform(-0.05, 0.05), hauteur * i / 6 - 0.2)) for i in range(7)], 0.02 * hauteur + 0.03, 0.015, 9)
    for c in range(couronnes):
        u = c / (couronnes - 1); z = hauteur * (0.13 + 0.82 * u ** 0.92); r = largeur * (1 - u) ** 0.8 * g.uniform(0.88, 1.1) + 0.5; n = max(4, round(9 * (1 - u) + 3))
        for k in range(n):
            a = k * 2 * math.pi / n + c * 1.3 + g.uniform(-0.2, 0.2); d = Vector((math.cos(a), math.sin(a), 0)); pente = -0.42 + 0.75 * u + g.uniform(-0.1, 0.1); haut = (d + Vector((0, 0, pente))).normalized() * r
            cote = Vector((-d.y, d.x, g.uniform(-0.25, 0.25))).normalized() * r * 0.86; pied = Vector((0, 0, z + g.uniform(-0.1, 0.1)))
            liste.append((pied, haut, cote, d * 0.9 + Vector((0, 0, 0.7)), 0.5 + 0.5 * u, 0.25 + 0.5 * u))
            if k % 2 == 0: liste.append((Vector((0, 0, z - 0.25)) + d * 0.16, Vector((0, 0, 0.95)) + d * 0.12, Vector((-d.y, d.x, 0)) * 0.75, d + Vector((0, 0, 0.3)), 0.4 + 0.4 * u, 0.15))   # rameaux qui cachent le tronc
            if r > 0.7: q = haut.cross(cote).normalized() * r * 0.5; liste.append((pied + haut * 0.12, haut * 0.86, q, d + Vector((0, 0, 0.4)), 0.42 + 0.5 * u, 0.3))
    for k in range(3): a = k * 2.1; liste.append((Vector((0, 0, hauteur * 0.9)), Vector((0, 0, hauteur * 0.12)), Vector((math.cos(a), math.sin(a), 0)) * hauteur * 0.07, Vector((0, 0, 1)), 1, 0.8))
    cartes(m, "PlanteSapin", liste)


def rocher(m, t=1.6, graine=1):
    """Bloc de pierre fendu, à demi enterré."""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1); g = random.Random(graine); plans = [(hasard(g), g.uniform(0.55, 0.85)) for _ in range(11)]; o = Vector((graine * 7.3, 0, 0))
    for v in bm.verts:
        p = v.co.normalized()
        for n, d in plans:
            e = p.dot(n) - d
            if e > 0: p -= n * e * 0.92
        p *= 1 + 0.12 * noise.fractal(p * 2.2 + o, 0.8, 2.1, 4); v.co = Vector((p.x * t * 0.62, p.y * t * 0.5, p.z * t * 0.46 + t * 0.12))
    m._objet(bm, "Rocher")


def tunnel(m, l=9.6, h=3.3, prof=5.0, mur_l=20.0, mur_h=8.6):
    """Entrée de tunnel, ouverture vers -Z : voûte de pierre, murs en aile, intérieur éclairé. La route passe en x = 0."""
    n = 28; arc = [(-l / 2, 0.0)] + [(-l / 2 * math.cos(math.pi * i / n), h - 0.4 + (l / 2 * 0.72) * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(l / 2, 0.0)]
    bm = bmesh.new()   # façade : bande entre l'arc et le bord du mur
    def bord(x, y): a = math.atan2(y - 1, x); k = min(mur_l / 2 / max(1e-6, abs(math.cos(a))), (mur_h - 1) / max(1e-6, math.sin(a)) if math.sin(a) > 0.01 else 1e9); return (math.cos(a) * k, max(0.0, 1 + math.sin(a) * k))
    dehors = [(-mur_l / 2, 0.0)] + [bord(x, y) for x, y in arc[1:-1]] + [(mur_l / 2, 0.0)]
    for (a, b), (c, d) in zip(zip(arc, dehors), zip(arc[1:], dehors[1:])):
        bm.faces.new([bm.verts.new(V(x, y, 0)) for x, y in (a, c, d, b)])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); m._objet(bm, "Soubassement", lisse=False)
    surface(m, "BardageSombre", lambda u, v: (lambda i: (*arc[i], prof * v))(round(u * (len(arc) - 1))), len(arc) - 1, 6, 0.12)   # épaisse : on la voit de dedans comme de dehors
    for (x0, y0), (x1, y1) in zip(arc, arc[1:]):   # claveaux
        a = math.atan2(y1 - y0, x1 - x0); lg = math.hypot(x1 - x0, y1 - y0); k = max(1, round(lg / 0.6))
        for i in range(k):
            t = (i + 0.5) / k; c = V(x0 + (x1 - x0) * t - math.sin(a) * 0.24, y0 + (y1 - y0) * t + math.cos(a) * 0.24, -0.06); b = bmesh.new(); bmesh.ops.create_cube(b, size=1, matrix=Matrix.Translation(c) @ Matrix.Rotation(-a, 4, "Y") @ Matrix.Diagonal((lg / k * 0.985, 0.36, 0.5, 1))); bmesh.ops.bevel(b, geom=b.edges[:], offset=0.025, segments=1, affect="EDGES"); m._objet(b, "Rocher", lisse=False)
    m.boite("Rocher", (0, mur_h + 0.15, 0), (mur_l + 0.5, 0.36, 0.8), 0.04)
    for s in (-1, 1):
        m.boite("Rocher", (s * (mur_l / 2 - 0.4), mur_h / 2, -0.1), (0.9, mur_h, 0.7), 0.05); dalle(m, "Soubassement", (s * mur_l / 2, mur_h, 0), (s * mur_l / 2, 0, 0), (s * (mur_l / 2 + 5), 0, -5.5), (s * (mur_l / 2 + 5), 2.2, -5.5), 0.5)
        for i in range(3): m.boite("LampeSodium" if "LampeSodium" in C.MATERIAUX else "Lanterne", (s * (l / 2 - 0.35), h - 0.35, 0.8 + i * 1.7), (0.16, 0.14, 0.9), 0.03)
    # Au fond, le tunnel semble continuer : lampes et arceaux peints de plus en plus petits vers le point de fuite.
    m.boite("Puce", (0, 2.9, prof), (l + 0.4, 7.8, 0.1), 0)
    for i in range(7):
        k = 0.8 * 0.74 ** i; oeil = 1.7; q = [(x * k, max(0.02, oeil + (y - oeil) * k), prof - 0.07) for x, y in arc]; m.tuyau("Gris" if i < 3 else "Noir", q, 0.05 * k)
        for s in (-1, 1): m.boite("LampeSodium" if "LampeSodium" in C.MATERIAUX else "Lanterne", (s * (l / 2 - 0.35) * k, oeil + (h - 0.35 - oeil) * k, prof - 0.08), (0.34 * k, 0.15 * k, 0.02), 0)
    m.boite("Bleu", (0, 7.35, -0.1), (3.6, 0.7, 0.08), 0.03); m.texte("Etiquette", "TUNNEL", (0, 7.35, -0.145), 0.42)


def buisson(m, l=1.1, h=0.9, graine=1, feuille="PlanteHaie", rameaux=110, fleurs=0):
    g = random.Random(graine); liste = []
    for i in range(rameaux):
        q = hasard(g); q.z = abs(q.z); q *= g.uniform(0.6, 0.95); p = Vector((q.x * l / 2, q.y * l / 2, q.z * h * 0.8)); s = (q + hasard(g) * 0.5 + Vector((0, 0, 0.5))).normalized(); t = g.uniform(0.3, 0.5) * min(1.2, l)
        liste.append((p - s * t * 0.4, s * t, s.cross(hasard(g)).normalized() * t, q + Vector((0, 0, 0.4)), 0.45 + 0.55 * min(1, q.z + 0.25), 0.4))
    cartes(m, feuille, liste)
    for i in range(6): a = i * 1.05; tige(m, "Ecorce", [Vector((0, 0, -0.05)), Vector((math.cos(a) * l * 0.12, math.sin(a) * l * 0.12, h * 0.3)), Vector((math.cos(a) * l * 0.3, math.sin(a) * l * 0.3, h * 0.6))], 0.018, 0.006, 5)


def haie(m, l=2.0, h=1.15, p=0.6, graine=1, rameaux=420):
    """Tronçon de haie taillée, le long de X. Un volume sombre derrière les feuilles empêche de voir au travers."""
    g = random.Random(graine); m.boite("HaieFond", (0, h * 0.46, 0), (l, h * 0.84, p * 0.56), 0.03); liste = []; faces = ((Vector((0, -1, 0)), h * l), (Vector((0, 1, 0)), h * l), (Vector((0, 0, 1)), p * l * 1.5))
    for i in range(rameaux):
        n = g.choices([f[0] for f in faces], [f[1] for f in faces])[0]; x = g.uniform(-l / 2, l / 2)
        if n.z: c = Vector((x, g.uniform(-p / 2, p / 2), h - 0.05))
        else: c = Vector((x, n.y * (p / 2 - 0.05), g.uniform(0.06, h - 0.06)))
        s = (Vector((0, 0, 0.6)) + n * 0.5 + hasard(g) * 0.6).normalized(); t = g.uniform(0.3, 0.46); cote = (s.cross(n) + hasard(g) * 0.3).normalized() * t; ombre = 0.4 + 0.6 * min(1, c.z / h * 1.1)
        liste.append((c + n * 0.03 - s * t * 0.45, s * t, cote, n + Vector((0, 0, 0.45)) + hasard(g) * 0.2, ombre, 0.12))
    cartes(m, "PlanteHaie", liste)


def touffes(m, cote=2.0, n=70, h=0.16, graine=1, feuille="PlanteHerbe"):
    """Carré de brins d'herbe à poser sur le gazon."""
    g = random.Random(graine); liste = []
    for i in range(n):
        a = g.uniform(0, 6.28); t = h * g.uniform(0.6, 1.3); p = Vector((g.uniform(-0.5, 0.5) * cote, g.uniform(-0.5, 0.5) * cote, -0.012)); d = Vector((math.cos(a), math.sin(a), 0))
        liste.append((p, Vector((g.uniform(-0.2, 0.2) * t, g.uniform(-0.2, 0.2) * t, t)), d * t * 1.7, Vector((0, 0, 1)), 0.9, 0.7))
    cartes(m, feuille, liste)


# ---------- Maisons ----------

def dalle(m, mat, a, b, c, d, e):
    """Plaque épaisse portée par quatre points du jeu (dessus), épaisseur vers le bas."""
    bm = bmesh.new(); h = [bm.verts.new(V(*p)) for p in (a, b, c, d)]; n = (h[1].co - h[0].co).cross(h[3].co - h[0].co).normalized(); n = -n if n.z > 0 else n
    q = [bm.verts.new(v.co + n * e) for v in h]; bm.faces.new(h); bm.faces.new(q[::-1])
    for i in range(4): bm.faces.new((h[i], q[i], q[(i + 1) % 4], h[(i + 1) % 4]))
    return m._objet(bm, mat, lisse=False)


def mur(m, mat, c, l, h, trous=(), axe="z", sens=-1, e=0.2):
    """Mur percé. c : milieu du pied, sur la face extérieure. trous : (centre u, bas, largeur, hauteur)."""
    pos, dim = m._face(axe, sens); us = sorted({-l / 2, l / 2, *[t[0] - t[2] / 2 for t in trous], *[t[0] + t[2] / 2 for t in trous]}); vs = sorted({0, h, *[t[1] for t in trous], *[t[1] + t[3] for t in trous]})
    for u0, u1 in zip(us, us[1:]):
        bas = None
        for v0, v1 in zip(vs, vs[1:]):
            vide = any(abs((u0 + u1) / 2 - t[0]) < t[2] / 2 and t[1] < (v0 + v1) / 2 < t[1] + t[3] for t in trous)
            if not vide and bas is None: bas = v0
            if bas is not None and (vide or v1 == h): fin = v0 if vide else v1; m.boite(mat, pos(c, (u0 + u1) / 2, (bas + fin) / 2, -e / 2), dim(u1 - u0, fin - bas, e), 0); bas = None


def fenetre(m, c, l, h, axe="z", sens=-1, volets=None, soir=False, croix=True, bois="Huisserie", appui=True, rideau=True, verre=None):
    """c : milieu de la fenêtre, sur la face extérieure du mur."""
    pos, dim = m._face(axe, sens); f = -0.11; b = 0.055
    m.boite(verre or ("VitreSoir" if soir else "Vitre"), pos(c, 0, 0, f - 0.012), dim(l, h, 0.012), 0)
    for s in (-1, 1): m.boite(bois, pos(c, s * (l - b) / 2, 0, f), dim(b, h, 0.06), 0.006); m.boite(bois, pos(c, 0, s * (h - b) / 2, f), dim(l, b, 0.06), 0.006)
    m.boite(bois, pos(c, 0, 0, f + 0.004), dim(0.07, h, 0.06), 0.006)
    if croix: [m.boite(bois, pos(c, 0, y, f), dim(l, 0.026, 0.03), 0.004) for y in (-h / 6, h / 6)]
    if appui: m.boite("Soubassement", pos(c, 0, -h / 2 - 0.03, 0.02), dim(l + 0.16, 0.06, 0.24), 0.01)
    if volets:
        for s in (-1, 1):
            w = l / 2; x = s * (l / 2 + w / 2 + 0.02); m.boite(volets, pos(c, x, 0, 0.022), dim(w, h + 0.04, 0.032), 0.004)
            for y in (-h * 0.36, 0, h * 0.36): m.boite(volets, pos(c, x, y, 0.044), dim(w - 0.02, 0.075, 0.02), 0.004)
            for i in range(1, 5): m.boite("Puce", pos(c, x - w / 2 + w * i / 5, 0, 0.0385), dim(0.005, h, 0.001), 0)
            for y in (-h * 0.36, h * 0.36): m.boite("Fonte", pos(c, s * (l / 2 + 0.06), y, 0.056), dim(0.16, 0.022, 0.008), 0.002)


def porte(m, c, l=0.95, h=2.12, axe="z", sens=-1, mat="PorteBois", vitree=True):
    pos, dim = m._face(axe, sens); f = -0.1; m.boite(mat, pos(c, 0, h / 2, f), dim(l, h, 0.06), 0.004)
    for s in (-1, 1): m.boite("Huisserie", pos(c, s * (l / 2 + 0.03), h / 2, f + 0.03), dim(0.07, h + 0.1, 0.1), 0.008)
    m.boite("Huisserie", pos(c, 0, h + 0.03, f + 0.03), dim(l + 0.13, 0.07, 0.1), 0.008); m.boite("Soubassement", pos(c, 0, 0.01, 0.12), dim(l + 0.5, 0.1, 0.5), 0.015)
    for y, k in ((h * 0.24, 0.62), (h * 0.52, 0.32)): m.boite(mat, pos(c, 0, y, f + 0.034), dim(l * 0.7, k, 0.02), 0.012)
    if vitree: m.boite("VitreSoir", pos(c, 0, h * 0.8, f + 0.032), dim(l * 0.6, 0.42, 0.01), 0.002); [m.boite(mat, pos(c, x, h * 0.8, f + 0.04), dim(0.024, 0.42, 0.012), 0.002) for x in (-l * 0.1, l * 0.1)]
    m.cyl("Alu", pos(c, l * 0.4, h * 0.47, f + 0.06), 0.024, 0.02, axe, 20); m.boite("Alu", pos(c, l * 0.34, h * 0.47, f + 0.085), dim(0.12, 0.02, 0.018), 0.005)


def applique(m, c, axe="z", sens=-1):
    pos, dim = m._face(axe, sens); m.boite("Fonte", pos(c, 0, 0, 0.02), dim(0.09, 0.16, 0.03), 0.008); m.boite("Fonte", pos(c, 0, 0.09, 0.09), dim(0.13, 0.02, 0.13), 0.006); m.cyl("Lanterne", pos(c, 0, 0.0, 0.09), 0.042, 0.15, "y", 16); m.boite("Fonte", pos(c, 0, -0.085, 0.09), dim(0.1, 0.015, 0.1), 0.004)
    for a in (-1, 1): [m.boite("Fonte", pos(c, a * 0.05, 0, 0.09 + b * 0.05), dim(0.008, 0.17, 0.008), 0) for b in (-1, 1)]


def toit(m, mat, x0, x1, z0, z1, y, pente, debord=0.42, pignon=None, sens="x", gouttiere=True, faitage=None, pignons=(True, True)):
    """Toit à deux pentes. Le faîtage suit X (« x ») ou Z (« z »). y : haut des murs ; pignon : matière des triangles."""
    ech = (lambda a, b, c: (a, b, c)) if sens == "x" else (lambda a, b, c: (c, b, a))   # a : le long du faîtage, c : en travers
    a0, a1, c0, c1 = (x0, x1, z0, z1) if sens == "x" else (z0, z1, x0, x1); cm = (c0 + c1) / 2; demi = (c1 - c0) / 2; t = math.tan(math.radians(pente)); haut = y + demi * t; bord = y - debord * t; e = 0.09
    for s, c in ((-1, c0), (1, c1)):
        dalle(m, mat, ech(a0 - debord * 0.7, bord + e, c + s * debord), ech(a1 + debord * 0.7, bord + e, c + s * debord), ech(a1 + debord * 0.7, haut + e, cm), ech(a0 - debord * 0.7, haut + e, cm), 0.07)
        dalle(m, "Huisserie", ech(a0 - debord * 0.68, bord + 0.02, c + s * (debord - 0.02)), ech(a1 + debord * 0.68, bord + 0.02, c + s * (debord - 0.02)), ech(a1 + debord * 0.68, haut + 0.02, cm), ech(a0 - debord * 0.68, haut + 0.02, cm), 0.05)
        if gouttiere:
            q = ech((a0 + a1) / 2, bord + 0.03, c + s * (debord + 0.05)); L = a1 - a0 + debord * 1.4; bm = bmesh.new(); k = 9
            pr = [(math.cos(math.pi * i / k) * 0.065, -math.sin(math.pi * i / k) * 0.065) for i in range(k + 1)]; g = [[bm.verts.new(V(*ech((a0 + a1) / 2 + w * L / 2, bord + 0.05 + v, c + s * (debord + 0.05) + u))) for u, v in pr] for w in (-1, 1)]
            for i in range(k): bm.faces.new((g[0][i], g[0][i + 1], g[1][i + 1], g[1][i]))
            bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.008); m._objet(bm, "Zinc"); b = a1 - 0.08
            m.tuyau("Zinc", [ech(b, bord, c + s * (debord + 0.05)), ech(b, bord - 0.18, c + s * (debord * 0.6)), ech(b, bord - 0.36, c + s * 0.06), ech(b, bord - 0.6, c + s * 0.055), ech(b, 0.05, c + s * 0.055)], 0.036)
    n = int((a1 - a0 + debord * 1.4) / 0.34)
    for i in range(n): m.cyl(faitage or mat, ech(a0 - debord * 0.7 + (i + 0.5) * (a1 - a0 + debord * 1.4) / n, haut + e - 0.015, cm), 0.1 + 0.006 * (i % 2), 0.36, "x" if sens == "x" else "z", 14)
    if pignon:
        for a, k, ok in ((a0, 1, pignons[0]), (a1, -1, pignons[1])):
            if not ok: continue
            bm = bmesh.new(); v = [[bm.verts.new(V(*ech(a + k * d, yy, cc))) for yy, cc in ((y - 0.01, c0), (haut, cm), (y - 0.01, c1))] for d in (0, 0.2)]; bm.faces.new(v[0]); bm.faces.new(v[1][::-1])
            for i in range(3): bm.faces.new((v[0][i], v[0][(i + 1) % 3], v[1][(i + 1) % 3], v[1][i]))
            m._objet(bm, pignon, lisse=False)
    return haut


def cheminee(m, x, z, y0, y1, mat="Brique"):
    m.boite(mat, (x, (y0 + y1) / 2, z), (0.62, y1 - y0, 0.46), 0); m.boite("Soubassement", (x, y1 + 0.03, z), (0.74, 0.08, 0.58), 0.015)
    for d in (-0.14, 0.14): m.cyl("Terre", (x + d, y1 + 0.2, z), 0.085, 0.28, "y", 20, r2=0.07); m.anneau("Tuile", (x + d, y1 + 0.32, z), 0.06, 0.09, 0.04, "y", 20)


def lucarne(m, c, mat, couverture, l=1.3, h=1.15, p=1.9, soir=False):
    """Lucarne qui sort du toit. c : pied de sa façade, tournée vers -Z."""
    mur(m, mat, c, l, h, ((0, 0.16, l - 0.46, h - 0.32),), e=0.16); fenetre(m, (c[0], c[1] + h / 2, c[2]), l - 0.46, h - 0.32, soir=soir, appui=False)
    for s in (-1, 1): m.boite(mat, (c[0] + s * (l / 2 - 0.08), c[1] + h / 2, c[2] + p / 2 + 0.08), (0.16, h - 0.002, p - 0.16), 0)
    toit(m, couverture, c[0] - l / 2, c[0] + l / 2, c[2], c[2] + p, c[1] + h, 38, 0.16, mat, "z", False, pignons=(True, False))


def maison(m, l=8.6, p=7.2, etages=1, murs="EnduitCreme", couverture="Tuile", volets="VoletBleu", graine=1, garage=False, pente=38):
    """Maison complète, façade vers -Z, centrée. Certaines fenêtres s'allument le soir."""
    pose = m.boite; m.boite = lambda mat, c, d, biseau=0, *a, **k: pose(mat, c, d, 0)   # on ne la voit jamais de près : arêtes vives, dix fois plus léger
    g = random.Random(graine); h = 2.75 * etages + 0.35; x0, x1, z0, z1 = -l / 2, l / 2, -p / 2, p / 2; xs = [-l * 0.31, 0, l * 0.31]; xp = xs[g.choice((0, 1))] if not garage else xs[0]; ouvre = []
    for e in range(etages):
        for x in xs:
            if e == 0 and x == xp: continue
            if e == 0 and garage and x == xs[2]: continue
            ouvre.append((x, 1.05 + 2.75 * e, 1.15 if not (garage and x == 0 and e == 0) else 0.8, 1.3))
    trous = ouvre + [(xp, 0.12, 0.95, 2.12)] + ([(l * 0.27, 0.0, 2.7, 2.25)] if garage else [])
    mur(m, murs, (0, 0, z0), l, h, trous)
    for x, y, w, k in ouvre: fenetre(m, (x, y + k / 2, z0), w, k, volets=volets, soir=g.random() < 0.55)
    porte(m, (xp, 0.12, z0)); applique(m, (xp + 0.78, 2.0, z0)); m.boite("Zinc", (xp, 2.5, z0 - 0.42), (1.5, 0.05, 0.86), 0.01); [m.tuyau("Fonte", [(xp + s * 0.62, 2.48, z0 - 0.75), (xp + s * 0.62, 2.2, z0 - 0.3), (xp + s * 0.62, 2.1, z0)], 0.014) for s in (-1, 1)]
    if garage:
        for i in range(7): m.boite("Huisserie", (l * 0.27, 0.16 + i * 0.32, z0 + 0.1), (2.7, 0.31, 0.05), 0.012)
    dos = [(x, 1.05 + 2.75 * e, 1.15, 1.3) for e in range(etages) for x in (-l * 0.25, l * 0.25)]; mur(m, murs, (0, 0, z1), l, h, dos, sens=1)
    for x, y, w, k in dos: fenetre(m, (x, y + k / 2, z1), w, k, sens=1, volets=volets, soir=g.random() < 0.5)
    for s, x in ((-1, x0), (1, x1)):
        cote = [(g.choice((-1, 1)) * p * 0.18, 1.05 + 2.75 * e, 1.0, 1.25) for e in range(etages)]; mur(m, murs, (x, 0, 0), p - 0.4, h, cote, "x", s)
        for u, y, w, k in cote: fenetre(m, (x, y + k / 2, u), w, k, "x", s, soir=g.random() < 0.5)
    for a, b, d in ((0, z0 - 0.02, (l + 0.08, 0.42, 0.06)), (0, z1 + 0.02, (l + 0.08, 0.42, 0.06))):
        if b < 0:   # soubassement interrompu devant les portes
            coupe = sorted([(xp - 0.6, xp + 0.6)] + ([(l * 0.27 - 1.35, l * 0.27 + 1.35)] if garage else [])); u = x0 - 0.04
            for q, r in coupe + [(x1 + 0.04, 0)]: m.boite("Soubassement", ((u + q) / 2, 0.1, b), (q - u, 0.42, 0.06), 0.01) if q - u > 0.05 else None; u = r
        else: m.boite("Soubassement", (a, 0.1, b), d, 0.01)
    for s in (-1, 1): m.boite("Soubassement", (s * (l / 2 + 0.02), 0.1, 0), (0.06, 0.42, p + 0.06), 0.01)
    haut = toit(m, couverture, x0, x1, z0, z1, h, pente, pignon=murs); t = math.tan(math.radians(pente)); cheminee(m, x1 - 1.3, 0.7, haut - 1.2, haut + 0.75)
    if etages == 1 or g.random() < 0.6:
        for x in ((-l * 0.22, l * 0.2) if etages == 1 else (0,)): lucarne(m, (x, h + 0.35 * t, z0 + 0.35 + 0.02), murs, couverture, soir=g.random() < 0.6)
    q = (x0 + 1.2, haut + 0.02, 0); m.tuyau("Zinc", [(q[0], q[1] - 0.2, 0), (q[0], q[1] + 0.8, 0), (q[0], q[1] + 1.5, 0)], 0.018); [m.tuyau("Zinc", [(q[0] - 0.5 + i * 0.2, q[1] + 1.4, -0.35 + i * 0.03), (q[0] - 0.5 + i * 0.2, q[1] + 1.4, 0), (q[0] - 0.5 + i * 0.2, q[1] + 1.4, 0.35 - i * 0.03)], 0.007) for i in range(6)]; m.tuyau("Zinc", [(q[0] - 0.55, q[1] + 1.4, 0), (q[0], q[1] + 1.4, 0), (q[0] + 0.55, q[1] + 1.4, 0)], 0.01)


# Toits et ailes des locaux du joueur, dans le repère de leur bâtiment : façade au point z = -2.06, sol à 0.

def chez_soi(m):
    """Le reste de la maison autour de la chambre : une aile à gauche, l'étage sous le toit et la cheminée."""
    h = 2.78; murs = "EnduitCreme"; x0, x1, z0, z1 = -6.4, -2.42, -1.55, 2.12
    trous = ((-1.0, 1.0, 0.9, 1.3), (0.98, 1.0, 0.9, 1.3)); c = ((x0 + x1) / 2, -0.1, z0); mur(m, murs, c, x1 - x0, h + 0.1, trous)
    for u, y, w, k in trous: fenetre(m, (c[0] + u, c[1] + y + k / 2, z0), w, k, volets="VoletBleu", soir=True)
    mur(m, murs, (c[0], -0.1, z1), x1 - x0, h + 0.1, ((0, 1.0, 1.4, 1.3),), sens=1); fenetre(m, (c[0], 1.55, z1), 1.4, 1.3, sens=1, volets="VoletBleu"); mur(m, murs, (x0, -0.1, (z0 + z1) / 2), z1 - z0 - 0.4, h + 0.1, ((0, 1.0, 1.0, 1.25),), "x", -1); fenetre(m, (x0, 1.525, (z0 + z1) / 2), 1.0, 1.25, "x", -1, soir=True)
    m.boite("Soubassement", (c[0], 0.05, z0 - 0.02), (x1 - x0, 0.36, 0.06), 0.01); m.boite("Soubassement", (x0 - 0.02, 0.05, (z0 + z1) / 2), (0.06, 0.36, z1 - z0 + 0.06), 0.01)
    haut = toit(m, "Tuile", x0, 2.42, -2.11, 2.12, h, 40, 0.42, murs); t = math.tan(math.radians(40)); cheminee(m, -4.9, 0.75, haut - 1.1, haut + 0.7)
    lucarne(m, (-0.2, h + 0.38 * t, -1.72), murs, "Tuile", 1.4, 1.1, 1.6, True); lucarne(m, (-4.4, h + 0.38 * t, -1.72), murs, "Tuile", 1.4, 1.1, 1.6)
    m.boite(murs, (-4.41, h - 0.09, -1.83), (3.98, 0.18, 0.56), 0)   # sous-face de l'avancée


def toit_garage(m):
    haut = toit(m, "Ardoise", -3.72, 3.72, -2.12, 4.32, 3.02, 30, 0.35, "Brique", "z", faitage="Zinc"); m.boite("Huisserie", (0, 3.02, -2.13), (7.5, 0.16, 0.05), 0.01)
    m.anneau("Huisserie", (0, 4.0, -2.14), 0.34, 0.43, 0.08, "z", 40); m.cyl("VitreSoir", (0, 4.0, -2.13), 0.35, 0.03, "z", 40); [m.boite("Huisserie", (0, 4.0, -2.15), d, 0.004) for d in ((0.68, 0.035, 0.03), (0.035, 0.68, 0.03))]


def toit_entrepot(m):
    haut = toit(m, "BardageGris", -5.74, 5.74, -2.12, 7.32, 4.42, 12, 0.3, "BardageGris", "z", faitage="Zinc"); t = math.tan(math.radians(12))
    for s in (-1, 1):
        for z in (0.2, 2.6, 5.0): x = s * 3.0; y = 4.42 + (5.74 - 3.0) * t + 0.12; dalle(m, "Vitre", (x - 0.55, y + s * 0.55 * t + 0.02, z - 0.85), (x + 0.55, y - s * 0.55 * t + 0.02, z - 0.85), (x + 0.55, y - s * 0.55 * t + 0.02, z + 0.85), (x - 0.55, y + s * 0.55 * t + 0.02, z + 0.85), 0.05)
    for z in (1.4, 3.8): m.cyl("Zinc", (0, haut + 0.2, z), 0.3, 0.45, "y", 24); m.cyl("Zinc", (0, haut + 0.5, z), 0.42, 0.12, "y", 24, r2=0.12)


def toit_centre(m):
    """Toit plat technique : acrotère, graviers, groupes froids, conduits, enseigne lumineuse."""
    l, z0, z1, y = 6.54, -2.12, 8.32, 3.9; zm = (z0 + z1) / 2; p = z1 - z0; m.boite("Graviers", (0, y - 0.02, zm), (2 * l, 0.1, p), 0)
    for s in (-1, 1): m.boite("BardageSombre", (s * l, y + 0.26, zm), (0.14, 0.62, p + 0.14), 0.01); m.boite("Zinc", (s * l, y + 0.59, zm), (0.22, 0.04, p + 0.2), 0.008); m.boite("BardageSombre", (0, y + 0.26, zm + s * p / 2), (2 * l + 0.14, 0.62, 0.14), 0.01); m.boite("Zinc", (0, y + 0.59, zm + s * p / 2), (2 * l + 0.2, 0.04, 0.22), 0.008)
    for x in (-3.6, 0, 3.6):
        z = 4.6; m.boite("EnduitBlanc", (x, y + 0.72, z), (2.2, 1.1, 1.5), 0.03); [m.boite("Fonte", (x - 0.95 + i * 0.1, y + 0.7, z - 0.76), (0.03, 0.85, 0.02), 0) for i in range(20)]
        for d in (-0.52, 0.52):
            m.anneau("Fonte", (x + d, y + 1.32, z), 0.38, 0.44, 0.12, "y", 40); m.cyl("Puce", (x + d, y + 1.28, z), 0.39, 0.02, "y", 40); [m.boite("Fonte", (x + d, y + 1.37, z), (0.02, 0.01, 0.8), 0, rot=Matrix.Rotation(a * math.pi / 6, 3, "Z")) if False else m.anneau("Fonte", (x + d, y + 1.375, z), 0.06 * a, 0.06 * a + 0.008, 0.008, "y", 32) for a in range(1, 7)]
        m.boite("Zinc", (x, y + 0.42, z + 1.7), (0.5, 0.42, 1.9), 0.01)
    m.boite("Zinc", (0, y + 0.42, z + 2.7), (8.4, 0.44, 0.5), 0.01)
    m.boite("BardageSombre", (0, y + 0.32, z0 - 0.12), (4.4, 0.62, 0.1), 0.02); m.texte("LedBlanche", "CENTRE DE DONNÉES", (0, y + 0.31, z0 - 0.19), 0.34, relief=0.02)


# ---------- Véhicules ----------

def interp(cles, x):
    for (a, u), (b, v) in zip(cles, cles[1:]):
        if x <= b: k = (x - a) / (b - a); k = k * k * (3 - 2 * k); return u + (v - u) * k
    return cles[-1][1]


def roue(m, centre, r=0.32, l=0.21, dehors=1, rotor=True, jante="Alu"):
    """Pneu et jante à cinq branches. Tourne autour de X."""
    n = len(m.formes); x = dehors * l * 0.36
    prof = [(r * 0.62, -l * 0.46), (r * 0.9, -l / 2), (r * 0.985, -l * 0.42), (r, -l * 0.28), (r, l * 0.28), (r * 0.985, l * 0.42), (r * 0.9, l / 2), (r * 0.62, l * 0.46)]
    surface(m, "Pneu", lambda u, v: (lambda k: (k[1], k[0] * math.cos(u * 6.28318), k[0] * math.sin(u * 6.28318)))(prof[round(v * 7)]), 44, 7, 0, True)
    for d in (-0.06, 0, 0.06): m.anneau("Puce", (d, 0, 0), r * 0.99, r * 1.002, 0.008, "x", 44)
    m.anneau(jante, (x, 0, 0), r * 0.56, r * 0.66, 0.05, "x", 44); m.cyl("Puce", (x - dehors * 0.05, 0, 0), r * 0.62, 0.02, "x", 36); m.cyl(jante, (x + dehors * 0.004, 0, 0), r * 0.16, 0.05, "x", 24, biseau=0.008)
    for i in range(5):
        for d in (-0.16, 0.16): a = i * 2 * math.pi / 5 + d; b = i * 2 * math.pi / 5 + d * 0.45; m.tuyau(jante, [(x, math.cos(b) * r * 0.14, math.sin(b) * r * 0.14), (x + dehors * 0.006, math.cos(a) * r * 0.36, math.sin(a) * r * 0.36), (x, math.cos(a) * r * 0.6, math.sin(a) * r * 0.6)], 0.014)
    formes = m.formes[n:]; del m.formes[n:]
    if rotor: m.rotors.append((centre, "x", formes))
    else: [(o.data.transform(Matrix.Translation(V(*centre))), m.formes.append(o)) for o in formes]


def carrosserie(m, mat, L, l, y0, dessus, largeur, essieux, r, n=72, k=20):
    """Volume bas de la voiture : profils superposés le long de Z, puis passages de roue découpés."""
    bm = bmesh.new(); tours = []
    for i in range(n + 1):
        t = i / n; z = (t - 0.5) * L; h = interp(dessus, t); w = l / 2 * interp(largeur, t); bas = y0 + 0.05 * (max(0, 1 - t / 0.08) + max(0, 1 - (1 - t) / 0.08)); anneau = []
        for j in range(k + 1):
            v = j / k; a = math.pi * v; s = -math.cos(a)   # de gauche à droite par le dessus
            x = w * math.copysign(abs(s) ** 0.32, s); y = bas + (h - bas) * (math.sin(a) ** 0.42); e = 1 - 0.05 * max(0, (y - bas) / (h - bas) - 0.62) / 0.38; pli = 0.012 * math.exp(-((y - (bas + (h - bas) * 0.62)) / 0.035) ** 2); anneau.append(bm.verts.new(V(x * e + math.copysign(pli, s) * (abs(s) > 0.6), y, z)))
        tours.append(anneau)
    for a, b in zip(tours, tours[1:]):
        for j in range(k): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
        bm.faces.new((a[k], a[0], b[0], b[k]))
    bm.faces.new(tours[0][::-1]); bm.faces.new(tours[-1]); ob = m._objet(bm, mat)
    for z in essieux:
        for s in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=r + 0.055, depth=0.5, location=V(s * l / 2, r, z), rotation=(0, math.pi / 2, 0)); outil = bpy.context.object; outil.data.materials.append(C.materiau("Puce")); mod = ob.modifiers.new("b", "BOOLEAN"); mod.object = outil; mod.solver = "EXACT"; mod.operation = "DIFFERENCE"
            bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier="b"); bpy.data.objects.remove(outil)
            q = r + 0.055; m.tuyau("Noir", [(s * (l / 2 - 0.012), r + math.sin(a) * q, z + math.cos(a) * q) for a in [math.radians(-8 + 196 * i / 10) for i in range(11)]], 0.016)   # contour d'aile
    ob.data.set_sharp_from_angle(angle=math.radians(32)); return ob


def bouts(m, L, l, yp, yf, plaque, calandre=0.8, feu=(0.13, 0.26), recul=0.1, phare="Phare"):
    """Phares, calandre, feux, pare-chocs et plaques."""
    for s in (-1, 1):
        def oeil(mat, z, w, h, p, xo): surface(m, mat, lambda u, v: (lambda a, b: (s * (l * xo) + w / 2 * math.copysign(abs(math.cos(b) * math.cos(a)) ** 0.6, math.cos(a)), z[1] + h / 2 * math.copysign(abs(math.sin(b)) ** 0.7, math.sin(b)), z[0] + p * math.copysign(abs(math.cos(b) * math.sin(a)) ** 0.8, math.sin(a))))(u * 6.28318, (v - 0.5) * math.pi), 28, 14, 0, True)
        oeil("Noir", (-L / 2 + recul + 0.09, yp), 0.36, 0.15, 0.1, 0.29); oeil(phare, (-L / 2 + recul + 0.085, yp), 0.33, 0.12, 0.105, 0.29); oeil("FeuRouge", (L / 2 - 0.075, yf), feu[0] * 2, feu[1], 0.085, 0.38)
    m.boite("Noir", (0, yp - 0.05, -L / 2 + 0.012), (l * calandre * 0.55, 0.12, 0.06), 0.02, 3); [m.boite("Alu", (0, yp - 0.08 + i * 0.03, -L / 2 - 0.02), (l * calandre * 0.5, 0.008, 0.01), 0.002) for i in range(3)]; m.boite("Noir", (0, 0.39, -L / 2 + 0.035), (l * 0.62, 0.12, 0.08), 0.025, 3); m.boite("Noir", (0, 0.4, L / 2 - 0.02), (l * 0.76, 0.14, 0.06), 0.03, 3)
    for z, k in ((-L / 2 - 0.004, "-z"), (L / 2 + 0.004, None)):
        y = 0.5 if z < 0 else 0.55; m.boite("Etiquette", (0, y, z), (0.5, 0.11, 0.016), 0.004); m.boite("PanneauBleu", (-0.235, y, z), (0.032, 0.108, 0.0175), 0.001)
        if k: m.texte("Puce", plaque, (0.015, y, z - 0.009), 0.085)
        else: o = m.texte("Puce", plaque, (0.015, y, -z - 0.009), 0.085); o.data.transform(Matrix.Rotation(math.pi, 4, "Z"))


def circule(m, peinture):
    from citadine import circule as c   # le dessin de la citadine des joueurs, allégé
    c(m, peinture)


def fourgon(m, peinture="AutoBlanche", bande="AutoOrange", nom="LIVRAISON", graine=1):
    """Fourgon de service, avant vers +Z comme l'attend le jeu. Ses roues tournent."""
    L, l = 4.95, 1.92; avant = len(m.formes)
    carrosserie(m, peinture, L, l, 0.3, ((0, 0.66), (0.05, 0.84), (0.17, 1.06), (0.24, 1.1), (1, 1.1)), ((0, 0.78), (0.07, 0.95), (0.2, 1), (1, 0.985)), (-1.55, 1.45), 0.33)
    def caisse(u, v):   # de la baie de pare-brise jusqu'aux portes arrière
        a = math.pi * v; s = -math.cos(a); z = -1.62 + u * (L / 2 + 1.6 - 0.02); y1 = 1.08 + (z + 1.62) * 1.17 if z < -0.86 else 1.97 + 0.21 * (1 - max(0, 1 - (z + 0.86) / 0.55) ** 2); x = (l / 2 - 0.012) * math.copysign(abs(s) ** 0.22, s); y = 1.0 + (y1 - 1.0) * math.sin(a) ** 0.3; return x * (1 - 0.07 * max(0, (y - 1.05) / 1.1)), y, z
    surface(m, peinture, caisse, 60, 30, 0, False); m.boite(peinture, (0, 1.24, L / 2 - 0.045), (l * 0.89, 1.72, 0.07), 0.1, 5)
    pare = lambda u, v: (lambda y: ((u * 2 - 1) * (0.8 - 0.09 * v), y, -1.62 + (y - 1.08) / 1.17 - 0.03 + 0.075 * (u * 2 - 1) ** 6))(1.14 + 0.8 * v); surface(m, "Vitre", pare, 14, 8, 0, False, (0, 0, -1))
    for s in (-1, 1):
        x = s * (l / 2 + 0.002); dalle(m, "Vitre", (x, 1.14, -1.36), (x, 1.14, -0.34), (x * 0.955, 1.78, -0.34), (x * 0.955, 1.78, -0.84), 0.02) ; m.boite("Puce", (x, 0.95, -0.28), (0.012, 1.2, 0.007), 0); m.boite("Puce", (x, 0.95, -1.12), (0.012, 0.6, 0.007), 0); m.boite("Puce", (x * 0.985, 1.2, 0.74), (0.03, 1.5, 0.007), 0); m.boite("Noir", (x, 0.92, -0.42), (0.03, 0.035, 0.16), 0.01, 3); m.boite("Noir", (x, 0.98, -0.12), (0.03, 0.035, 0.16), 0.01, 3)
        m.boite(bande, (x * 0.999, 0.86, 0.95), (0.016, 0.16, 2.45), 0.002); m.boite("Noir", (x, 0.42, 0), (0.05, 0.13, 1.9), 0.02, 3); m.boite("Noir", (s * (l / 2 + 0.13), 1.24, -1.18), (0.2, 0.26, 0.09), 0.04, 4); m.tuyau("Noir", [(s * l / 2, 1.14, -1.2), (s * (l / 2 + 0.1), 1.16, -1.18)], 0.02)
        for z in (-1.55, 1.45): roue(m, (s * (l / 2 - 0.12), 0.33, -z), 0.33, 0.22, s)
    bouts(m, L, l, 0.78, 1.0, "VY-%d08-IA" % graine, 0.95, (0.07, 0.42), 0.1, "PhareFourgon"); m.boite("Puce", (0, 1.2, L / 2 - 0.016), (0.008, 1.7, 0.006), 0); [m.boite("Noir", (s * 0.08, 1.05, L / 2), (0.03, 0.2, 0.03), 0.008) for s in (-1, 1)]; [m.boite("Vitre", (s * 0.42, 1.66, L / 2 - 0.018), (0.62, 0.52, 0.01), 0.004) for s in (-1, 1)]
    for s in (1, -1):
        o = m.texte(bande if bande != "AutoJaune" else "AutoJaune", nom, (0.93 * s, 1.5, 1.6), 0.21, "x", 0.006); 
        if s < 0: c = V(0.93 * s, 1.5, 1.6); o.data.transform(Matrix.Translation(c) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Translation(-c))
    demi = Matrix.Rotation(math.pi, 4, "Z")   # construit avant vers -Z, retourné
    for o in m.formes[avant:]: o.data.transform(demi)


# ---------- Rue ----------

def lampadaire(m):
    m.cyl("Fonte", (0, 0.06, 0), 0.15, 0.14, "y", 32, biseau=0.02); m.cyl("MatPublic", (0, 0.5, 0), 0.085, 0.9, "y", 28, r2=0.075, biseau=0.01); m.cyl("MatPublic", (0, 2.6, 0), 0.062, 3.5, "y", 28, r2=0.045); m.anneau("MatPublic", (0, 0.96, 0), 0.05, 0.095, 0.05, "y", 28); m.boite("Fonte", (0, 0.55, -0.078), (0.1, 0.34, 0.03), 0.01)
    m.tuyau("MatPublic", [(0, 4.3, 0), (0, 4.75, -0.06), (0, 4.98, -0.45), (0, 5.0, -0.85)], 0.032); m.boite("MatPublic", (0, 5.0, -1.1), (0.26, 0.07, 0.62), 0.03, 4); m.boite("Lanterne", (0, 4.962, -1.12), (0.19, 0.012, 0.46), 0.004)


def banc(m):
    for i in range(5): m.boite("Chene", (0, 0.45 + (0.004 if i in (0, 4) else 0), -0.2 + i * 0.1), (1.7, 0.035, 0.085), 0.008, 3)
    for i in range(3): m.boite("Chene", (0, 0.6 + i * 0.12, 0.255 + i * 0.03), (1.7, 0.09, 0.03), 0.008, 3)
    for x in (-0.68, 0.68): m.tuyau("Fonte", [(x, 0, -0.24), (x, 0.24, -0.2), (x, 0.42, -0.22)], 0.022); m.tuyau("Fonte", [(x, 0, 0.3), (x, 0.4, 0.22), (x, 0.62, 0.285), (x, 0.9, 0.35)], 0.022); m.tuyau("Fonte", [(x, 0.42, -0.24), (x, 0.425, 0), (x, 0.42, 0.24)], 0.02); m.tuyau("Fonte", [(x, 0.42, -0.22), (x, 0.66, -0.24), (x, 0.68, 0), (x, 0.66, 0.29)], 0.018)


def corbeille(m):
    m.cyl("Fonte", (0, 0.03, 0), 0.2, 0.05, "y", 32, biseau=0.01); [m.tuyau("MatPublic", [(math.cos(a) * 0.17, 0.05, math.sin(a) * 0.17), (math.cos(a) * 0.23, 0.4, math.sin(a) * 0.23), (math.cos(a) * 0.24, 0.78, math.sin(a) * 0.24)], 0.011) for a in [i * math.pi / 14 for i in range(28)]]
    m.cyl("Puce", (0, 0.4, 0), 0.165, 0.68, "y", 28, r2=0.205); m.anneau("MatPublic", (0, 0.79, 0), 0.2, 0.26, 0.035, "y", 40); m.anneau("MatPublic", (0, 0.36, 0), 0.215, 0.24, 0.03, "y", 40)


def boite_lettres(m):
    m.boite("Chene", (0, 0.55, 0), (0.09, 1.1, 0.09), 0.01); m.boite("VoletBleu", (0, 1.22, 0), (0.24, 0.28, 0.42), 0.03, 4); m.boite("Puce", (0, 1.29, -0.211), (0.17, 0.02, 0.004), 0.002); m.boite("VoletBleu", (0, 1.31, -0.222), (0.19, 0.035, 0.02), 0.006); m.cyl("Alu", (0, 1.16, -0.213), 0.014, 0.012, "z", 20); m.boite("Corail", (0.13, 1.32, 0.06), (0.012, 0.16, 0.03), 0.003); m.boite("Corail", (0.13, 1.38, 0.03), (0.012, 0.05, 0.09), 0.003)
    m.texte("Etiquette", "1", (0, 1.21, -0.2125), 0.09)


def cloture(m, l=2.0):
    """Travée de barrière en bois blanc, le long de X."""
    for x in (-l / 2, l / 2): m.boite("PlanchesBlanches", (x, 0.52, 0), (0.09, 1.08, 0.09), 0.01); m.boite("PlanchesBlanches", (x, 1.08, 0), (0.12, 0.04, 0.12), 0.012)
    for y in (0.3, 0.76): m.boite("PlanchesBlanches", (0, y, 0.025), (l, 0.08, 0.035), 0.006)
    for i in range(12): x = -l / 2 + (i + 0.5) * l / 12; m.boite("PlanchesBlanches", (x, 0.5, -0.008), (0.085, 0.9, 0.022), 0.005); m.cyl("PlanchesBlanches", (x, 0.95, -0.008), 0.0423, 0.0205, "z", 14)


def plaque_egout(m):
    m.cyl("Fonte", (0, 0.004, 0), 0.32, 0.012, "y", 56); m.anneau("Fonte", (0, 0.006, 0), 0.33, 0.39, 0.014, "y", 56); [m.boite("Fonte", (-0.24 + i * 0.08, 0.011, -0.24 + j * 0.08), (0.045, 0.006, 0.045), 0.002, 1) for i in range(7) for j in range(7) if (i - 3) ** 2 + (j - 3) ** 2 < 13]


def avaloir(m):
    m.boite("Puce", (0, 0.002, 0), (0.56, 0.004, 0.36), 0); m.boite("Fonte", (0, 0.006, -0.17), (0.6, 0.012, 0.04), 0.002); m.boite("Fonte", (0, 0.006, 0.17), (0.6, 0.012, 0.04), 0.002); [m.boite("Fonte", (-0.28 + i * 0.056, 0.006, 0), (0.026, 0.012, 0.34), 0.002) for i in range(11)]


def panneau(m, texte="RUE DES PUCES"):
    m.tuyau("MatPublic", [(0, -0.05, 0), (0, 1.2, 0), (0, 2.5, 0)], 0.03); m.cyl("MatPublic", (0, 2.52, 0), 0.036, 0.04, "y", 20, biseau=0.01); m.boite("PanneauBleu", (0, 2.3, -0.04), (0.9, 0.26, 0.02), 0.012, 3); m.texte("Etiquette", texte, (0, 2.3, -0.0512), 0.088)
    for s in (-1, 1): m.boite("Etiquette", (0, 2.3 + s * 0.112, -0.0505), (0.86, 0.008, 0.001), 0)


def poteau(m):
    """Poteau électrique en bois, avec ses isolateurs."""
    m.cyl("Ecorce", (0, 3.7, 0), 0.13, 7.6, "y", 18, r2=0.09); m.boite("Planches", (0, 6.9, 0), (0.1, 0.12, 1.9), 0.01); [m.tuyau("Fonte", [(0, 6.4, s * 0.02), (0, 6.6, s * 0.3), (0, 6.86, s * 0.6)], 0.014) for s in (-1, 1)]
    for z in (-0.85, -0.3, 0.3, 0.85): m.cyl("Fonte", (0, 7.0, z), 0.012, 0.12, "y", 12); [m.cyl("Ceramique", (0, 7.08 + i * 0.035, z), 0.045 - i * 0.006, 0.028, "y", 20, biseau=0.008) for i in range(3)]
    m.cyl("Zinc", (0.27, 5.7, 0), 0.19, 0.6, "y", 32, biseau=0.03); m.boite("Fonte", (0.11, 5.7, 0), (0.12, 0.3, 0.1), 0.01)


OBJETS = {
    "rue-arbre-1": (arbre, F(graine=2)), "rue-arbre-2": (arbre, F(hauteur=7.8, tronc=2.3, largeur=2.7, graine=5, rameaux=520)), "rue-arbre-3": (arbre, F(hauteur=5.2, tronc=1.6, largeur=1.9, graine=9, feuille="PlanteClaire", rameaux=330)), "rue-arbre-4": (arbre, F(hauteur=8.2, tronc=1.5, largeur=1.35, graine=12, elance=2.4, rameaux=420)),
    "rue-sapin-1": (sapin, F()), "rue-sapin-2": (sapin, F(hauteur=11.5, largeur=2.4, graine=5, couronnes=25)), "rue-sapin-3": (sapin, F(hauteur=6.4, largeur=1.7, graine=9, couronnes=16)), "rue-rocher-1": (rocher, F()), "rue-rocher-2": (rocher, F(t=2.6, graine=4)), "rue-tunnel": (tunnel, F()),
    "rue-buisson-1": (buisson, F()), "rue-buisson-2": (buisson, F(l=0.8, h=0.65, graine=4, feuille="PlanteClaire", rameaux=70)), "rue-haie": (haie, F()), "rue-haie-haute": (haie, F(h=1.75, p=0.8, graine=4, rameaux=560)), "rue-herbe": (touffes, F()), "rue-herbe-haute": (touffes, F(cote=1.2, n=26, h=0.34, graine=5)), "rue-fleurs": (touffes, F(cote=1.4, n=34, h=0.36, graine=3, feuille="PlanteFleurs")),
    "rue-maison-1": (maison, F(etages=2, garage=True)), "rue-maison-2": (maison, F(l=9.4, murs="BriqueClaire", couverture="Ardoise", volets=None, graine=4, pente=42)), "rue-maison-3": (maison, F(l=7.6, p=7.6, etages=2, murs="EnduitSable", volets="VoletVert", graine=7)), "rue-maison-4": (maison, F(l=8.2, etages=2, murs="Brique", couverture="Ardoise", volets="Huisserie", graine=11, pente=36)), "rue-maison-5": (maison, F(l=9.0, murs="EnduitBlanc", volets="VoletRouge", graine=15, garage=True)), "rue-maison-6": (maison, F(l=8.0, etages=2, murs="EnduitRose", volets="VoletVert", graine=21)),
    "rue-chez-soi": (chez_soi, F()), "rue-toit-garage": (toit_garage, F()), "rue-toit-entrepot": (toit_entrepot, F()), "rue-toit-centre": (toit_centre, F()),
    "rue-voiture": (circule, F(peinture="AutoBleue")), "rue-fourgon": (fourgon, F()), "rue-fourgon-electricien": (fourgon, F(peinture="AutoBleue", bande="AutoJaune", nom="VOLT & FILS", graine=3)), "rue-fourgon-menuisier": (fourgon, F(peinture="AutoVerte", bande="AutoCreme", nom="ÉMILE BOIS", graine=5)),
    "rue-lampadaire": (lampadaire, F()), "rue-banc": (banc, F()), "rue-corbeille": (corbeille, F()), "rue-boite-lettres": (boite_lettres, F()), "rue-cloture": (cloture, F()), "rue-plaque": (plaque_egout, F()), "rue-avaloir": (avaloir, F()), "rue-panneau": (panneau, F()), "rue-poteau": (poteau, F()),
}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (0.55, -1.0, 0.32) for f, _ in OBJETS.values()}); C.VUES[fourgon] = (0.7, 1.0, 0.3); C.VUES[toit_centre] = C.VUES[toit_entrepot] = (0.5, -1, 0.6)

if __name__ == "__main__":
    action = sys.argv[1]
    if action == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
