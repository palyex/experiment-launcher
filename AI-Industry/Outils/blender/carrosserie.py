"""Outils pour dessiner une carrosserie : une coque en boucles horizontales, puis tout ce qui se pose ou se creuse dessus.

Une coque est une pile de boucles vues de dessus, du bas de caisse au capot. On projette ensuite sur elle, de face ou de côté,
les phares, la calandre et les jeux entre les portes : ils épousent la forme au lieu de flotter devant.
"""
import math
import bpy, bmesh
from bisect import bisect_left
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
import composants as C
from mobilier import surface

LEGER = False   # vrai pour les voitures garées : moins de facettes, même dessin

V = lambda p: Vector((p[0], p[2], p[1]))   # repère du jeu -> Blender
J = lambda p: (p[0], p[2], p[1])


def courbe(points, x):
    """Courbe lisse et sans rebond (Hermite monotone) qui passe par les points."""
    xs, ys = [p[0] for p in points], [p[1] for p in points]; n = len(xs)
    if x <= xs[0]: return ys[0]
    if x >= xs[-1]: return ys[-1]
    d = [(ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]) for i in range(n - 1)]
    t = [d[0]] + [0 if d[i - 1] * d[i] <= 0 else 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]) for i in range(1, n - 1)] + [d[-1]]
    i = max(k for k in range(n - 1) if xs[k] <= x); h = xs[i + 1] - xs[i]; s = (x - xs[i]) / h
    return ys[i] * (1 + 2 * s) * (1 - s) ** 2 + t[i] * h * s * (1 - s) ** 2 + ys[i + 1] * s * s * (3 - 2 * s) + t[i + 1] * h * s * s * (s - 1)


def cloche(x, c, l): return math.exp(-((x - c) / l) ** 2)


class Coque:
    """forme(cx, cz, v) -> point du jeu, où (cx, cz) est un point du carré arrondi de côté 2 et v la hauteur de 0 à 1 ; toit(s, cx, cz) ferme le dessus."""

    def __init__(self, forme, toit, e=0.3, n=220):
        self.forme, self.toit = forme, toit
        def brut(k):
            a = 2 * math.pi * k / 20000; c, s = math.cos(a), math.sin(a)
            return math.copysign(abs(c) ** e, c), math.copysign(abs(s) ** e, s)
        pts = [brut(k) for k in range(20001)]; ref = [forme(x, z, 0.5) for x, z in pts]; cumul = [0.0]
        for a, b in zip(ref, ref[1:]): cumul.append(cumul[-1] + math.dist(a, b))
        self._pts, self._cumul = pts, cumul
        self.boucle = [self.plan(i / n) for i in range(n)]

    def plan(self, u):
        """Point du contour, u étant la part du tour parcourue : 0 à droite, 0,25 devant, 0,5 à gauche, 0,75 derrière."""
        i = bisect_left(self._cumul, (u % 1) * self._cumul[-1]); return self._pts[min(i, len(self._pts) - 1)]

    def point(self, u, v): return self.forme(*self.plan(u), v)

    def normale(self, u, v, d=0.004):
        a, b = Vector(self.point(u + d, v)) - Vector(self.point(u - d, v)), Vector(self.point(u, min(1, v + 0.01))) - Vector(self.point(u, max(0, v - 0.01)))
        n = a.cross(b); p = Vector(self.point(u, v))
        if n.dot(Vector((p.x, 0, p.z))) < 0: n.negate()
        return n.normalized()

    def u_de(self, v, axe, valeur, zone):
        """Part du tour où la coordonnée « axe » atteint une valeur, dans une zone (u0, u1)."""
        return min((zone[0] + (zone[1] - zone[0]) * i / 600 for i in range(601)), key=lambda u: abs(self.point(u, v)[axe] - valeur))

    def maillage(self, us, vs, anneaux, garder=lambda u, v: True, fond=True):
        """Peau de la coque. « garder » retire des panneaux : les vitres."""
        bm = bmesh.new(); rangs = [[bm.verts.new(V(self.point(u, v))) for u in us] for v in vs]; n = len(us)
        plans = [self.plan(u) for u in us]
        for j in range(len(vs) - 1):
            for i in range(n):
                k = (i + 1) % n; milieu = (us[i] + (us[k] if k else 1 + us[0])) / 2
                if garder(milieu, (vs[j] + vs[j + 1]) / 2): bm.faces.new((rangs[j][i], rangs[j][k], rangs[j + 1][k], rangs[j + 1][i]))
        if anneaux:
            bas = rangs[-1]
            for a in range(1, anneaux):
                s = 1 - a / anneaux; haut = [bm.verts.new(V(self.toit(s, *p))) for p in plans]
                for i in range(n): k = (i + 1) % n; bm.faces.new((bas[i], bas[k], haut[k], haut[i]))
                bas = haut
            c = bm.verts.new(V(self.toit(0, 0, 0)))
            for i in range(n): bm.faces.new((bas[i], bas[(i + 1) % n], c))
        if fond: bm.faces.new(rangs[0][::-1])
        return bm


class Pose:
    """Projection sur une coque : « z+ » de l'avant, « z- » de l'arrière, « x+ » et « x- » des côtés, « y » du dessus."""
    SENS = {"z+": (2, -1), "z-": (2, 1), "x+": (0, -1), "x-": (0, 1), "y": (1, -1)}

    def __init__(self, bm): bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update(); self.arbre = BVHTree.FromBMesh(bm)

    def sur(self, vue, a, b, e=0.0):
        """Point à la surface (décalé de e vers l'extérieur) et sa normale. (a, b) = (x, y) de face, (z, y) de côté, (x, z) du dessus."""
        axe, sens = self.SENS[vue]; loin = -sens * 6
        o = (a, b, loin) if axe == 2 else (loin, b, a) if axe == 0 else (a, loin, b); d = [0, 0, 0]; d[axe] = sens
        p, n, _, _ = self.arbre.ray_cast(V(o), V(d))
        if p is None: p, n, _, _ = self.arbre.find_nearest(V(o) + V(d) * 4.6)
        if n.dot(V(d)) > 0: n = -n
        return Vector(J(p + n * e)), Vector(J(n))

    def ligne(self, vue, points, e=0.0, pas=0.02):
        """Ligne brisée projetée, échantillonnée régulièrement."""
        r = []; pas = pas * 3 if LEGER else pas
        for (a, b), (c, d) in zip(points, points[1:]):
            n = max(1, int(math.dist((a, b), (c, d)) / pas)); r += [self.sur(vue, a + (c - a) * i / n, b + (d - b) * i / n, e)[0] for i in range(n)]
        return r + [self.sur(vue, *points[-1], e)[0]]

    def nappe(self, vue, coins, nu=24, nv=8):
        """Grille projetée dans un quadrilatère courbe ; coins : fonctions bas(u) et haut(u) -> (a, b)."""
        bas, haut = coins
        return [[self.sur(vue, *(Vector(bas(i / nu)).lerp(Vector(haut(i / nu)), j / nv))) for j in range(nv + 1)] for i in range(nu + 1)]


def arrondi(points, r=0.03, n=5):
    """Contour fermé dont les coins sont adoucis."""
    s = []
    for i, p in enumerate(points):
        p = Vector(p); a, b = Vector(points[i - 1]) - p, Vector(points[(i + 1) % len(points)]) - p; k = min(r, a.length * 0.45, b.length * 0.45); a, b = p + a.normalized() * k, p + b.normalized() * k
        s += [tuple(a.lerp(p, t).lerp(p.lerp(b, t), t)) for t in [j / n for j in range(n + 1)]]
    return s


def tube(m, mat, pts, r, ferme=False, seg=8, aplati=1.0):
    """Tube qui suit des points du jeu, sans tordre."""
    if LEGER: seg = max(4, seg // 2)
    pts = [V(p) for p in pts]; pts = [p for i, p in enumerate(pts) if i == 0 or (p - pts[i - 1]).length > 1e-5]; n = len(pts)
    if ferme and (pts[0] - pts[-1]).length < 1e-4: pts.pop(); n -= 1
    bm = bmesh.new(); haut = None; tours = []
    for i, p in enumerate(pts):
        t = ((pts[(i + 1) % n] if ferme or i < n - 1 else p) - (pts[i - 1] if ferme or i else p)).normalized()
        if haut is None: haut = t.orthogonal().normalized()
        haut = (haut - t * haut.dot(t)).normalized(); cote = t.cross(haut)
        tours.append([bm.verts.new(p + (haut * math.cos(a) + cote * math.sin(a) * aplati) * r) for a in [2 * math.pi * k / seg for k in range(seg)]])
    for i in range(n if ferme else n - 1):
        a, b = tours[i], tours[(i + 1) % n]
        if ferme and i == n - 1: d = min(range(seg), key=lambda k: (b[k].co - a[0].co).length); b = b[d:] + b[:d]
        for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if not ferme: bm.faces.new(tours[0][::-1]); bm.faces.new(tours[-1])
    return m._objet(bm, mat)


def plaque(m, mat, grille, e, epais=0.0):
    """Peau posée à une distance e de la surface, à partir de Pose.nappe."""
    bm = bmesh.new(); g = [[bm.verts.new(V(p + n * e)) for p, n in rang] for rang in grille]
    for a, b in zip(g, g[1:]):
        for j in range(len(a) - 1): bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    milieu = grille[len(grille) // 2][len(grille[0]) // 2][1]
    if epais: bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=epais)
    ob = m._objet(bm, mat)
    if not epais and sum((f.normal * f.area for f in ob.data.polygons), Vector()).dot(V(milieu)) < 0: ob.data.flip_normals()
    return ob


def creuser(cible, outils, melees=False):
    """Retire des volumes d'une carrosserie. L'intérieur garde la matière de l'outil. « melees » : des outils se chevauchent."""
    # Un seul calcul pour tous les trous : on réunit d'abord les outils.
    bm = bmesh.new(); mats = []
    for q in outils:
        k = len(bm.faces); bm.from_mesh(q.data); bm.faces.ensure_lookup_table(); n = q.data.materials[0]
        if n not in mats: mats.append(n)
        for f in bm.faces[k:]: f.material_index = mats.index(n)
        bpy.data.objects.remove(q, do_unlink=True)
    me = bpy.data.meshes.new("trous"); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); [me.materials.append(n) for n in mats]; o = bpy.data.objects.new("trous", me); bpy.context.collection.objects.link(o)
    x = cible.modifiers.new("trou", "BOOLEAN"); x.object = o; x.operation = "DIFFERENCE"; x.solver = "EXACT"; x.material_mode = "TRANSFER"; x.use_self = melees
    bpy.context.view_layer.objects.active = cible; bpy.ops.object.modifier_apply(modifier="trou"); bpy.data.objects.remove(o, do_unlink=True)
    me = cible.data; me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(32))


def poche(m, mat, grille, profondeur, dehors=0.03):
    """Volume à creuser sous une nappe projetée : le logement d'un phare ou d'une calandre."""
    n = len(grille); k = len(grille[0]); bm = bmesh.new(); axe = sum((b for r in grille for _, b in r), Vector()).normalized()
    av = [[bm.verts.new(V(p + axe * dehors)) for p, _ in r] for r in grille]; ar = [[bm.verts.new(V(p - axe * profondeur)) for p, _ in r] for r in grille]
    for i in range(n - 1):
        for j in range(k - 1): bm.faces.new((av[i][j], av[i + 1][j], av[i + 1][j + 1], av[i][j + 1])); bm.faces.new((ar[i][j], ar[i][j + 1], ar[i + 1][j + 1], ar[i + 1][j]))
    bord = [(i, 0) for i in range(n)] + [(n - 1, j) for j in range(1, k)] + [(i, k - 1) for i in range(n - 2, -1, -1)] + [(0, j) for j in range(k - 2, 0, -1)]
    for (a, b), (c, d) in zip(bord, bord[1:] + bord[:1]): bm.faces.new((av[a][b], ar[a][b], ar[c][d], av[c][d]))
    formes = []; return m._objet(bm, mat, formes)


def bord_nappe(grille, e=0.0):
    """Contour d'une nappe, pour y poser un joint ou une lame de lumière."""
    n = len(grille); k = len(grille[0]); q = [grille[i][0] for i in range(n)] + [grille[-1][j] for j in range(1, k)] + [grille[i][-1] for i in range(n - 2, -1, -1)] + [grille[0][j] for j in range(k - 2, 0, -1)]
    return [p + b * e for p, b in q]


def tourne_x(m, mat, prof, seg=64):
    """Pièce de révolution autour de X : prof = [(x, rayon), ...]."""
    return surface(m, mat, lambda u, v: (lambda p: (p[0], p[1] * math.cos(u * 2 * math.pi), p[1] * math.sin(u * 2 * math.pi)))(prof[min(len(prof) - 1, round(v * (len(prof) - 1)))]), seg, len(prof) - 1, 0, True)


def roue(m, centre, r, l, dehors, style="route", jante="JanteVehicule", rayon=0.68, simple=False):
    """Roue complète : pneu sculpté, jante à rayons, écrous, disque percé. Tourne autour de X.

    style : « route » (cinq rayons doubles), « tole » (camion, ajours), « crampons » (quad)."""
    n = len(m.formes); d = dehors; rj = r * rayon; h = r - rj
    # Pneu : flancs bombés, quatre rainures, blocs d'épaule
    prof = [(-l * .40, rj * .98), (-l * .47, rj + h * .18), (-l * .52, rj + h * .5), (-l * .49, rj + h * .82), (-l * .43, r * .982), (-l * .36, r)]
    if style != "crampons":
        for x in (-.27, -.09, .09, .27): prof += [(l * (x - .025), r), (l * (x - .02), r - .008), (l * (x + .02), r - .008), (l * (x + .025), r)]
    prof += [(-x, y) for x, y in prof[:6]][::-1]; tourne_x(m, "Pneu", prof, 32 if simple else 60)
    if style == "crampons":
        for i in range(20):
            a = i * 2 * math.pi / 20
            for s in (-1, 1):
                q = a + (0.08 if s > 0 else -0.08); bloc(m, "Pneu", (s * l * .3, r + .004, 0), (l * .34, .026, .05), q, s * 0.35); bloc(m, "Pneu", (s * l * .49, r - .022, 0), (l * .1, .04, .04), q)
            bloc(m, "Pneu", (0, r + .004, 0), (l * .2, .026, .035), a + math.pi / 20)
    elif not simple:
        for i in range(56):
            for s in (-1, 1): bloc(m, "Pneu", (s * l * .43, r - .0045, 0), (l * .14, .009, .021 * r / .33), i * 2 * math.pi / 56 + (0 if s > 0 else math.pi / 56), s * 0.2)
    for k in () if simple else (.42, .62): m.anneau("Pneu", (d * l * .513, 0, 0), rj + h * k, rj + h * k + .003, .004, "x", 48)
    # Voile et tonneau de la jante
    tourne_x(m, "NoirMetal", [(-l * .42, rj * .99), (-l * .2, rj * .9), (d * l * .1, rj * .9)] if d > 0 else [(l * .42, rj * .99), (l * .2, rj * .9), (d * l * .1, rj * .9)], 56)
    f = d * l * .43   # face extérieure
    tourne_x(m, jante, [(f - d * .035, rj * .9), (f - d * .006, rj * .93), (f, rj * .97), (f + d * .004, rj * 1.0), (f - d * .004, rj * 1.03), (f - d * .03, rj * 1.0)], 72)
    tourne_x(m, "Acier", [(d * l * .02, r * .16), (d * l * .02, rj * .8), (d * l * .02 - d * .014, rj * .8), (d * l * .02 - d * .014, r * .16)], 56); m.cyl("Fonte", (d * l * .03, 0, 0), rj * .36, .03, "x", 40, biseau=.004)
    for i in range(0 if simple else 30): a = i * 2 * math.pi / 30; q = rj * (.5 + .1 * (i % 3)); m.cyl("Puce", (d * (l * .02 + .0006), math.cos(a) * q, math.sin(a) * q), .0045, .002, "x", 8)
    if style == "tole":
        tourne_x(m, jante, [(f - d * .02, rj * .92), (f - d * .035, rj * .78), (f - d * .01, rj * .62), (f + d * .004, rj * .46), (f - d * .012, rj * .34), (f - d * .012, 0.001)], 64)
        for i in range(10): a = i * math.pi / 5; m.cyl("Puce", (f - d * .021, math.cos(a) * rj * .7, math.sin(a) * rj * .7), rj * .085, .03, "x", 20)
        ecrous, re = 8, rj * .27; m.cyl(jante, (f + d * .01, 0, 0), rj * .17, .07, "x", 32, biseau=.01)
    else:
        nb = 5 if style == "route" else 6
        for i in range(nb):
            for s in ((-1, 1) if style == "route" else (0,)):
                a0, a1 = i * 2 * math.pi / nb + s * .15, i * 2 * math.pi / nb + s * .27; larg = .017 if s else .03
                rayon_jante(m, jante, a0, a1, rj * .16, rj * .955, larg * r / .33, f - d * .022, f - d * .006, d)
        tourne_x(m, jante, [(f - d * .03, rj * .3), (f - d * .016, rj * .27), (f - d * .013, rj * .15), (f - d * .013, .001)], 48); ecrous, re = 5, rj * .2
        m.cyl("Noir", (f - d * .008, 0, 0), rj * .105, .014, "x", 40, biseau=.003); m.anneau("Alu", (f - d * .001, 0, 0), rj * .062, rj * .078, .003, "x", 32)
    for i in range(ecrous):
        a = (i + .5) * 2 * math.pi / ecrous; m.cyl("Acier", (f - d * .008, math.cos(a) * re, math.sin(a) * re), .0085 * r / .33, .02, "x", 6, biseau=.0015)
    m.cyl("Caoutchouc", (f - d * .004, math.cos(.31) * rj * .86, math.sin(.31) * rj * .86), .004, .03, "x", 10)
    formes = m.formes[n:]; del m.formes[n:]; m.rotors.append((centre, "x", formes))


def bloc(m, mat, c, t, angle, lacet=0.0):
    """Petit pavé sans biseau, tourné autour de X puis placé : la sculpture d'un pneu."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(t[0], t[2], t[1]), verts=bm.verts); bmesh.ops.rotate(bm, matrix=Matrix.Rotation(lacet, 3, "Z"), verts=bm.verts); bmesh.ops.translate(bm, vec=V(c), verts=bm.verts)
    bmesh.ops.rotate(bm, matrix=Matrix.Rotation(angle, 3, "X"), verts=bm.verts, cent=(0, 0, 0)); return m._objet(bm, mat, None, False)


def rayon_jante(m, mat, a0, a1, r0, r1, larg, x0, x1, d, n=7):
    """Rayon de jante galbé, large au centre et au bord, à section en trapèze."""
    bm = bmesh.new(); tours = []
    for i in range(n + 1):
        t = i / n; a, q, x = a0 + (a1 - a0) * t, r0 + (r1 - r0) * t, x0 + (x1 - x0) * t - d * .012 * math.sin(t * math.pi); k = larg * (1.15 - .5 * math.sin(t * math.pi)); rad, tan = Vector((0, math.cos(a), math.sin(a))), Vector((0, -math.sin(a), math.cos(a)))
        tours.append([bm.verts.new(V(rad * q + tan * (s * k * g) + Vector((x + d * p, 0, 0)))) for s, g, p in ((-1, 1, -.028), (-1, .95, -.004), (-1, .55, .003), (1, .55, .003), (1, .95, -.004), (1, 1, -.028))])
    for a, b in zip(tours, tours[1:]):
        for j in range(6): bm.faces.new((a[j], a[(j + 1) % 6], b[(j + 1) % 6], b[j]))
    bm.faces.new(tours[0][::-1]); bm.faces.new(tours[-1]); return m._objet(bm, mat)
