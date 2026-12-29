"""Le décor des îles, fabriqué avec Blender : palmiers, toits de chaume, bungalows, pontons, phare, ferry et plage.

    python tropiques.py modeles [identifiant...]       -> Assets/AIIndustry/Art/Composants/rue-*.fbx et materiaux.json
    python tropiques.py apercu <dossier> [identifiant...]
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector, noise
import composants as C
import bateaux as B
from bateaux import surface
from exterieur import V, applique, dalle, fenetre, hasard, mur, porte, tige

F = dict
C.MATERIAUX.update({"PlantePalme": ((226, 236, 214), 0, .6, 0), "PlantePalmeSeche": ((236, 226, 206), 0, .8, 0), "PlanteBananier": ((226, 236, 214), 0, .5, 0), "PlanteHibiscus": ((226, 234, 220), 0, .6, 0), "PlanteOyat": ((232, 230, 214), 0, .8, 0),
                    "EcorcePalmier": ((236, 228, 216), 0, .92, 0), "Chaume": ((255, 255, 255), 0, .95, 0), "ChaumeSombre": ((150, 128, 100), 0, .95, 0), "Bambou": ((232, 206, 160), 0, .7, 0), "PierreCorail": ((255, 255, 255), 0, .92, 0), "BoisPonton": ((206, 192, 172), 0, .88, 0),
                    "BoisFlotte": ((188, 176, 158), 0, .9, 0), "BoisIroko": ((150, 98, 62), 0, .6, 0), "EnduitCorail": ((238, 178, 150), 0, .92, 0), "EnduitLagon": ((150, 208, 206), 0, .92, 0), "EnduitCitron": ((246, 224, 158), 0, .92, 0), "VoletTurquoise": ((32, 140, 150), 0, .5, 0),
                    "ToileRayee": ((240, 236, 226), 0, .92, 0), "ToileCorail": ((236, 96, 76), 0, .92, 0), "ToileTurquoise": ((40, 168, 176), 0, .92, 0), "ToileJaune": ((248, 196, 64), 0, .92, 0), "Coco": ((104, 74, 46), 0, .9, 0), "CocoVerte": ((122, 150, 62), 0, .7, 0),
                    "PhareRouge": ((196, 40, 38), 0, .5, 0), "PhareBlanc": ((240, 238, 232), 0, .6, 0), "CoqueFerry": ((238, 240, 240), 0, .35, 0), "CoqueFerryBleue": ((26, 86, 140), 0, .35, 0), "Rouille": ((120, 74, 48), 0, .9, 0)})
C.IMAGES.update({"PlantePalme": ("Plante_Palme.png", 0), "PlantePalmeSeche": ("Plante_PalmeSeche.png", 0), "PlanteBananier": ("Plante_Bananier.png", 0), "PlanteHibiscus": ("Plante_Hibiscus.png", 0), "PlanteOyat": ("Plante_Oyat.png", 0),
                 "EcorcePalmier": ("Ext_EcorcePalmier.jpg", 1.2), "Chaume": ("Ext_Chaume.jpg", .55), "ChaumeSombre": ("Ext_Chaume.jpg", .55), "Bambou": ("Ext_Bambou.jpg", .8), "PierreCorail": ("Ext_Corail.jpg", .6), "BoisPonton": ("Ext_Planches.jpg", .8), "BoisFlotte": ("Ext_Planches.jpg", .8),
                 "BoisIroko": ("Ext_Planches.jpg", 1.0), "PhareBlanc": ("Ext_Enduit.jpg", .3), "PhareRouge": ("Ext_Enduit.jpg", .3), **{n: ("Ext_Enduit.jpg", .4) for n in ("EnduitCorail", "EnduitLagon", "EnduitCitron")}})


# ---------- Plantes ----------

def feuilles(m, mat, liste, rangs=8):
    """Grandes feuilles courbes, pliées sur leur nervure. Chacune : (pied, azimut, montée, longueur, largeur, retombée, torsion, ombre)."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); col = bm.loops.layers.float_color.new("Color"); normales = []
    for pied, az, monte, long, large, chute, tors, ombre in liste:
        p = Vector(pied); a = monte; plat = Vector((math.cos(az), math.sin(az), 0)); cote = Vector((-plat.y, plat.x, 0)); rang = []
        for i in range(rangs + 1):
            t = i / rangs; d = plat * math.cos(a) + Vector((0, 0, 1)) * math.sin(a); n = cote.cross(d) * -1; n = n if n.z > 0 or abs(a) > 1.5 else -n; q = tors * t; c2 = cote * math.cos(q) + n * math.sin(q); n2 = n * math.cos(q) - cote * math.sin(q); pli = large * .16 * (1 - .3 * t)
            rang.append(([bm.verts.new(p + c2 * s * large / 2 - n2 * (pli if s else 0)) for s in (-1, 0, 1)], n2 + Vector((0, 0, .5)), t)); p = p + d * long / rangs; a -= chute * (.35 + 1.3 * t) / rangs
        for (r0, n0, t0), (r1, n1, t1) in zip(rang, rang[1:]):
            for k in (0, 1):
                f = bm.faces.new((r0[k], r0[k + 1], r1[k + 1], r1[k]))
                for l, (u, t, n) in zip(f.loops, ((k / 2, t0, n0), (k / 2 + .5, t0, n0), (k / 2 + .5, t1, n1), (k / 2, t1, n1))): l[uv].uv = (u, t); l[col] = (ombre * (.6 + .4 * t), .12 + .75 * t * t, 0, 1); normales.append(n.normalized())
    me = bpy.data.meshes.new("feuilles"); bm.to_mesh(me); bm.free(); me.materials.append(C.materiau(mat)); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set(normales)
    ob = bpy.data.objects.new("feuilles", me); bpy.context.collection.objects.link(ob); m.formes.append(ob); return ob


def palmier(m, h=7.5, penche=2.2, graine=1, palmes=27, long=3.9, r=.18):
    """Cocotier : tronc annelé qui se penche puis se redresse, couronne de palmes, palmes sèches et noix."""
    g = random.Random(graine); az = 0.0; nb = 34; pts = []
    for i in range(nb + 1): t = i / nb; pts.append(Vector((penche * (1 - (1 - t) ** 1.9) * .92 + .1 * math.sin(t * 5 + graine), .12 * math.sin(t * 4 + graine), -.3 + (h + .3) * t)))
    bm = bmesh.new(); tours = []; seg = 14
    for i, p in enumerate(pts):
        d = (pts[min(nb, i + 1)] - pts[max(0, i - 1)]).normalized(); a = d.orthogonal().normalized() if not tours else (a - d * a.dot(d)).normalized(); b = d.cross(a); t = i / nb
        for k, e in ((0, 1.0), (.62, 1.07), (.8, .95)):   # anneaux laissés par les anciennes palmes
            if i == nb and k: break
            q = p.lerp(pts[min(nb, i + 1)], k); w = r * e * (1.75 - .95 * min(1, t * 6) + .1 * (1 - t)) * (1 - .22 * t); tours.append([bm.verts.new(q + (a * math.cos(j * 2 * math.pi / seg) + b * math.sin(j * 2 * math.pi / seg)) * w) for j in range(seg)])
    for t0, t1 in zip(tours, tours[1:]):
        for j in range(seg): bm.faces.new((t0[j], t0[(j + 1) % seg], t1[(j + 1) % seg], t1[j]))
    m._objet(bm, "EcorcePalmier"); cime = pts[-1]; liste = []
    for i in range(palmes):
        t = i / palmes; e = 1.25 - 1.45 * t; liste.append((cime + Vector((0, 0, .1 * (1 - t))), i * 2.39996 + g.uniform(-.15, .15), e + g.uniform(-.1, .1), long * g.uniform(.86, 1.06) * (.72 + .28 * min(1, t * 3)), long * .4, 1.05 + .75 * t + g.uniform(-.1, .2), g.uniform(-.35, .35), .62 + .38 * (1 - t)))
    feuilles(m, "PlantePalme", liste, 9)
    feuilles(m, "PlantePalmeSeche", [(cime - Vector((0, 0, .12)), i * 2.1 + g.random(), -.75 - g.random() * .3, long * g.uniform(.5, .7), long * .22, .8, g.uniform(-.5, .5), .7) for i in range(4)], 6)
    for i in range(7):
        a = i * .92; c = (cime.x + math.cos(a) * .2, cime.z - .2 - .1 * (i % 3), cime.y + math.sin(a) * .2); o = B.surface(m, "CocoVerte" if i % 3 else "Coco", lambda u, v: (lambda t, q: (c[0] + .105 * math.cos(q) * math.cos(t), c[1] + .13 * math.sin(q), c[2] + .105 * math.cos(q) * math.sin(t)))(u * 6.28318, (v - .5) * math.pi), 14, 9, 0, True)


def bananier(m, graine=1, h=1.9, feuilles_n=11):
    g = random.Random(graine)
    for k in range(3):
        a = k * 2.1 + graine; x, y = math.cos(a) * .28 * (k > 0), math.sin(a) * .28 * (k > 0); q = h * (1 - .22 * k); tige(m, "CocoVerte", [Vector((x * (1 + i * .25), y * (1 + i * .25), -.1 + q * .55 * i / 4)) for i in range(5)], .1 - .015 * k, .012, 12); cime = Vector((x * 2, y * 2, q * .5))
        feuilles(m, "PlanteBananier", [(cime, i * 2.39996 + k, 1.3 - .9 * i / feuilles_n + g.uniform(-.08, .08), q * g.uniform(.75, .95), q * .36, 1.3 + .6 * i / feuilles_n, g.uniform(-.4, .4), .7 + .3 * g.random()) for i in range(feuilles_n - 3 * k)], 8)


def touffe(m, graine=1, n=26, h=.62, r=.55, mat="PlanteOyat"):
    from exterieur import cartes
    g = random.Random(graine); liste = []
    for i in range(n):
        a, d = g.uniform(0, 6.283), r * math.sqrt(g.random()); p = Vector((math.cos(a) * d, math.sin(a) * d, -.04)); q = g.uniform(0, 6.283); k = g.uniform(.7, 1.15) * h; penche = Vector((math.cos(a), math.sin(a), 0)) * d * .5
        liste.append((p, Vector((0, 0, k)) + penche, Vector((math.cos(q), math.sin(q), 0)) * k * 1.15, Vector((0, 0, 1)), g.uniform(.75, 1), .7))
    cartes(m, mat, liste)


def massif(m, graine=1, l=1.5, h=1.3): from exterieur import buisson; buisson(m, l, h, graine, "PlanteHibiscus", 150)


def rocher_cote(m, t=2.0, graine=1): from exterieur import rocher; rocher(m, t, graine)


# ---------- Chaume, bois et corail ----------

def poteau(m, x, y0, y1, z, r=.075, mat="BoisIroko"): m.cyl(mat, (x, (y0 + y1) / 2, z), r, y1 - y0, "y", 14, biseau=.008)


def rambarde(m, a, b, y, h=.9, mat="BoisPonton"):
    """Poteaux et deux cordes, d'un point (x, z) à un autre."""
    n = max(1, round(math.hypot(b[0] - a[0], b[1] - a[1]) / 1.6)); pts = [(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(n + 1)]
    for x, z in pts: m.boite(mat, (x, y + h / 2, z), (.09, h, .09), .012); m.boite(mat, (x, y + h + .015, z), (.12, .03, .12), .008)
    for p, q in zip(pts, pts[1:]):
        for k in (.86, .46): m.tuyau("Corde", [(p[0] + (q[0] - p[0]) * t, y + h * k - .07 * math.sin(math.pi * t), p[1] + (q[1] - p[1]) * t) for t in [i / 8 for i in range(9)]], .017)


def chaume(m, x0, x1, z0, z1, y, h, debord=.75, faite=.36, couches=4, graine=1, axe="x"):
    """Toit de chaume à quatre pans : couches qui se recouvrent, frange de palmes sèches, faîtage tressé. faite : part de la longueur qui reste au faîtage."""
    y += .2; g = random.Random(graine); xm, zm = (x0 + x1) / 2, (z0 + z1) / 2; a, b = (x1 - x0) / 2 + debord, (z1 - z0) / 2 + debord; fa, fb = (max(.04, a * faite), .05) if axe == "x" else (.05, max(.04, b * faite)); pente = h / min(a - fa, b - fb) if min(a - fa, b - fb) > 0 else 1; bas = y - debord * h / max(.1, min(a - fa, b - fb))
    def anneau(t, sort, dy): return [(xm + sx * (fa + (a - fa) * t + sort), bas + (y + h - bas) * (1 - t) + dy, zm + sz * (fb + (b - fb) * t + sort)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for c in range(couches):
        t0, t1 = c / couches, (c + 1) / couches; haut, basb = anneau(t0, .0, -.02), anneau(t1, .1, .1)
        for i in range(4):
            p, q, r, s = (Vector(v) for v in (basb[i], basb[(i + 1) % 4], haut[(i + 1) % 4], haut[i])); lg = (q - p).length
            def f(u, v):
                w = p.lerp(q, u).lerp(s.lerp(r, u), v); e = .035 * (noise.noise(Vector((w.x * 1.6 + graine, w.y * 1.6, w.z * 1.6))) + .6 * noise.noise(Vector((w.x * 6, w.y * 3 + graine, w.z * 6)))); return w.x, w.y + e - .05 * (1 - v) ** 6 * (.6 + .5 * noise.noise(Vector((w.x * 9, w.z * 9, c)))), w.z
            surface(m, "Chaume", f, max(6, int(lg / .22)), 7, 0, False, (0, 1, 0))
            u0, u1, = Vector(basb[i]), Vector(basb[(i + 1) % 4]); surface(m, "ChaumeSombre", lambda u, v: tuple(u0.lerp(u1, u) + Vector((0, -.2 * v - .02 * math.sin(u * lg * 9), 0)) + (Vector((xm, u0.y, zm)) - u0.lerp(u1, u)) * (.012 * v)), max(6, int(lg / .22)), 2)
    d = anneau(1, .06, -.13); hd = anneau(0, 0, -.02)   # dessous
    for i in range(4): dalle(m, "ChaumeSombre", d[i], d[(i + 1) % 4], hd[(i + 1) % 4], hd[i], .02)
    frange = []; e = anneau(1, .1, .06)   # palmes sèches qui pendent au bord
    for i in range(4):
        p, q = Vector(e[i]), Vector(e[(i + 1) % 4]); lg = (q - p).length; dehors = [(0, -1), (1, 0), (0, 1), (-1, 0)][i]
        for k in range(int(lg / .3)): w = p.lerp(q, (k + g.random()) / int(lg / .3)); frange.append((V(*w), math.atan2(dehors[1], dehors[0]) + g.uniform(-.35, .35), -.55 - g.random() * .4, g.uniform(.38, .62), .34, .7, g.uniform(-.3, .3), .8))
    feuilles(m, "PlantePalmeSeche", frange, 3)
    n = max(3, int(2 * max(fa, fb) / .16)); ax = (lambda t: (xm + (t * 2 - 1) * (fa + .12), y + h + .07, zm)) if axe == "x" else (lambda t: (xm, y + h + .07, zm + (t * 2 - 1) * (fb + .12)))
    m.tuyau("ChaumeSombre", [ax(0), ax(1)], .13)
    for i in range(n): p = ax((i + .5) / n); m.anneau("Corde", p, .12, .15, .035, axe, 16)


def plancher(m, x0, x1, z0, z1, y, mat="BoisPonton", axe="x", l=.16, e=.05):
    """Lames jointives, un peu inégales. axe : sens des lames."""
    g = random.Random(int(abs(x0 * 7 + z1 * 13))); a, b = (z0, z1) if axe == "x" else (x0, x1); n = max(1, round((b - a) / l)); p = (b - a) / n
    for i in range(n):
        c = a + (i + .5) * p; dy = g.uniform(-.006, .006)
        if axe == "x": m.boite(mat, ((x0 + x1) / 2, y - e / 2 + dy, c), (x1 - x0 + g.uniform(-.03, .03), e, p - .012), .005, 1)
        else: m.boite(mat, (c, y - e / 2 + dy, (z0 + z1) / 2), (p - .012, e, z1 - z0 + g.uniform(-.03, .03)), .005, 1)


def persienne(m, c, l, h, mat="VoletTurquoise"):
    """Volet à lames inclinées, face vers -Z."""
    for s in (-1, 1): m.boite(mat, (c[0] + s * (l / 2 - .03), c[1], c[2]), (.06, h, .04), .006); m.boite(mat, (c[0], c[1] + s * (h / 2 - .03), c[2]), (l, .06, .04), .006)
    n = int(h / .07); [m.boite(mat, (c[0], c[1] - h / 2 + .06 + (i + .5) * (h - .12) / n, c[2]), (l - .1, .05, .012), .002, 1, rot=Matrix.Rotation(.6, 3, "X")) for i in range(n)]


def bungalow(m, l=7.4, p=6.2, murs="EnduitBlanc", bois="BoisIroko", volets="VoletTurquoise", pilotis=.5, terrasse=2.2, h=2.7, graine=1, toit=2.3, profond=0.0, soir=False, visite=False):
    """Maison des îles : murs enduits, véranda devant, toit de chaume. Façade vers -Z, origine au milieu, au niveau du sol. profond : longueur des pilotis sous l'eau.
    visite : on y entre, les vitres sont claires et les battants de la porte sont posés dans Unity."""
    y = pilotis; verre = "Vitrine_Verre" if visite else None; z0, z1 = -p / 2 + terrasse / 2, p / 2; ext = -p / 2 - terrasse / 2
    for x in (-l / 2 + .2, 0, l / 2 - .2):
        for z in (ext + .2, z0, (z0 + z1) / 2, z1 - .2): m.cyl(bois if profond else "PierreCorail", (x, (y - .12 - profond) / 2 - .1, z), .13, y + profond + .1, "y", 12)
    plancher(m, -l / 2 - .15, l / 2 + .15, ext, z0 + .1, y, "BoisPonton"); m.boite("BoisPonton", (0, y - .12, (ext + z1) / 2), (l + .1, .16, z1 - ext), .01)
    trous = [(0, 0, 1.7, 2.2), (-l * .33, .85, 1.1, 1.25), (l * .33, .85, 1.1, 1.25)]; mur(m, murs, (0, y, z0), l, h, trous, "z", -1)
    for s in (-1, 1): mur(m, murs, (s * l / 2, y, (z0 + z1) / 2), z1 - z0, h, [(0, .85, 1.3, 1.25)], "x", s); fenetre(m, (s * l / 2, y + 1.475, (z0 + z1) / 2), 1.3, 1.25, "x", s, None, soir, False, bois, verre=verre)
    mur(m, murs, (0, y, z1), l, h, [(-l * .25, .85, 1.2, 1.25), (l * .25, .85, 1.2, 1.25)], "z", 1)
    for s in (-1, 1): fenetre(m, (s * l * .25, y + 1.475, z1), 1.2, 1.25, "z", 1, None, soir, False, bois, verre=verre); fenetre(m, (s * l * .33, y + 1.475, z0), 1.1, 1.25, "z", -1, None, soir, False, bois, verre=verre); [persienne(m, (s * l * .33 + t * .84, y + 1.475, z0 - .03), .5, 1.3, volets) for t in (-1, 1)]
    # Porte double vitrée
    for s in (-1, 1): m.boite(bois, (s * .83, y + 1.1, z0 + .06), (.08, 2.2, .1), .008)
    for s in () if visite else (-1, 1): m.boite(bois, (s * .42, y + .3, z0 + .09), (.78, .56, .05), .01); m.boite("VitreSoir" if soir else "Vitre", (s * .42, y + 1.36, z0 + .09), (.7, 1.5, .012), 0); m.boite(bois, (s * .045, y + 1.1, z0 + .08), (.07, 2.14, .06), .006); m.boite(bois, (s * .79, y + 1.1, z0 + .08), (.07, 2.14, .06), .006); m.boite("Alu", (s * .1, y + 1.02, z0 + .03), (.024, .18, .03), .008)
    m.boite(bois, (0, y + 2.18, z0 + .07), (1.74, .09, .1), .008)
    for x in (-l / 2 + .12, -l * .17, l * .17, l / 2 - .12): poteau(m, x, y, y + h, ext + .14, .075, bois); [m.tuyau(bois, [(x, y + h - .5, ext + .14), (x + s * .4, y + h - .06, ext + .14)], .032) for s in (-1, 1) if abs(x + s * .4) < l / 2]
    m.boite(bois, (0, y + h - .04, ext + .14), (l + .2, .14, .12), .01)
    rambarde(m, (-l / 2 + .12, ext + .14), (-l * .17, ext + .14), y, .85, bois); rambarde(m, (l * .17, ext + .14), (l / 2 - .12, ext + .14), y, .85, bois)
    for s in (-1, 1): rambarde(m, (s * (l / 2 - .12), ext + .14), (s * (l / 2 - .12), z0 - .1), y, .85, bois)
    chaume(m, -l / 2, l / 2, ext, z1, y + h, toit, .7, .38, 4, graine)
    n = max(1, round(y / .17)); [m.boite("BoisPonton", (0, y * (n - i) / (n + 1) - .025, ext - .16 - i * .28), (1.9, .05, .3), .008) for i in range(n)]
    applique(m, (1.12, y + 1.9, z0 - .01), "z", -1)
    # Hamac entre deux poteaux
    x0, x1, zh = l * .17, l / 2 - .12, ext + .95; surface(m, "ToileCorail" if graine % 2 else "ToileTurquoise", lambda u, v: (x0 + .1 + (x1 - x0 - .2) * u, y + 1.25 - .6 * math.sin(math.pi * u) - .12 * math.sin(math.pi * v), zh + (v - .5) * .62 * math.sin(math.pi * min(1, max(0, u * .9 + .05)))), 20, 8, .012) if l > 6 else None


def paillote(m, l=6.0, p=4.6, h=2.6, bar=True, nom=None, graine=1):
    """Grand abri de chaume sur poteaux, avec son comptoir et ses tabourets. Ouvert vers -Z."""
    plancher(m, -l / 2 - .3, l / 2 + .3, -p / 2 - .3, p / 2 + .3, .14, "BoisPonton"); m.boite("BoisFlotte", (0, .04, 0), (l + .5, .1, p + .5), .02)
    for x in (-l / 2, 0, l / 2):
        for z in (-p / 2, p / 2):
            if x or z > 0: poteau(m, x, .1, h + .1, z, .09, "BoisFlotte")
    for z in (-p / 2, p / 2): m.cyl("BoisFlotte", (0, h, z), .07, l + .4, "x", 12)
    for x in (-l / 2, l / 2): m.cyl("BoisFlotte", (x, h + .06, 0), .07, p + .4, "z", 12)
    chaume(m, -l / 2, l / 2, -p / 2, p / 2, h, 1.9, .8, .3, 4, graine)
    if bar:
        m.boite("Bambou", (0, .66, -.3), (l * .62, 1.04, .5), .02); m.boite("BoisIroko", (0, 1.21, -.34), (l * .68, .07, .72), .02); m.boite("BoisIroko", (0, 1.5, p / 2 - .3), (l * .7, .05, .34), .01); m.boite("BoisIroko", (0, 1.95, p / 2 - .3), (l * .7, .05, .34), .01); g = random.Random(graine)
        for i in range(22):
            x = (i / 21 - .5) * l * .62; r = g.uniform(.03, .042); k = g.uniform(.2, .32); by = 1.525 if i % 2 else 1.975; m.cyl(g.choice(("CocoVerte", "ToileCorail", "ToileJaune", "ToileTurquoise", "BoisIroko")), (x, by + k * .4, p / 2 - .3), r, k * .8, "y", 12, biseau=.006); m.cyl("Etiquette", (x, by + k * .92, p / 2 - .3), r * .4, k * .26, "y", 10)
        for i in range(4): x = (i - 1.5) * l * .15; m.cyl("BoisIroko", (x, .92, -1.05), .19, .06, "y", 24, biseau=.012); [m.tuyau("BoisIroko", [(x + math.cos(a) * .12, .9, -1.05 + math.sin(a) * .12), (x + math.cos(a) * .2, .14, -1.05 + math.sin(a) * .2)], .02) for a in (.8, 2.37, 3.94, 5.5)]; m.anneau("Alu", (x, .42, -1.05), .165, .185, .02, "y", 24)
        for i in range(3): x = (i - 1) * l * .22; m.cyl("Corde", (x, h - .2, -.5), .008, .5, "y", 6); m.cyl("ToileJaune", (x, h - .55, -.5), .15, .2, "y", 16, r2=.06); m.boite("Lanterne", (x, h - .66, -.5), (.09, .05, .09), .02)
    if nom: m.boite("BoisIroko", (0, h - .28, -p / 2 - .12), (3.2, .5, .06), .02); m.texte("Etiquette", nom, (0, h - .28, -p / 2 - .155), .3)


def boutique(m):
    """Toit de chaume des magasins (13 m sur 9), vitrine vers -Z à z = 0, et ses poteaux."""
    chaume(m, -6.6, 6.6, -1.5, 9.1, 3.6, 3.1, .5, .42, 5, 6)
    for x in (-6.4, -2.2, 2.2, 6.4): poteau(m, x, 0, 3.75, -1.35, .1, "BoisFlotte"); [m.tuyau("BoisFlotte", [(x, 3.1, -1.35), (x + s * .5, 3.68, -1.35)], .04) for s in (-1, 1) if abs(x + s * .5) < 6.5]
    m.cyl("BoisFlotte", (0, 3.7, -1.35), .08, 13.2, "x", 12)


# ---------- Villas ----------
# Même repère que les locaux du jeu : sol à y = 0, mur de façade à z = -1,9, x au milieu.

def lanternes(m, xs, y, z):
    for x in xs: m.cyl("Corde", (x, y, z), .008, .6, "y", 6); m.cyl("Bambou", (x, y - .43, z), .19, .26, "y", 20, r2=.1); m.boite("Lanterne", (x, y - .54, z), (.11, .05, .11), .02)


def toit_petite_villa(m):
    """Grand chaume pointu qui descend sur le balcon de l'étage, porté par deux poteaux qui partent du jardin."""
    dos = 5.46; chaume(m, -3.95, 3.95, -2.1, dos + 1.9, 6.35, 3.1, .7, .3, 6, 11, "z"); balcon(m, 7.9, dos, dos + 2.0, 3.2, "BoisIroko")
    for x in (-3.75, 3.75): poteau(m, x, -.1, 6.5, dos + 1.8, .11, "BoisIroko"); m.cyl("BoisIroko", (x, 6.45, dos + .9), .07, 2.0, "z", 12); m.tuyau("BoisIroko", [(x, 5.8, dos + 1.8), (x * .84, 6.42, dos + 1.8)], .045)
    m.cyl("BoisIroko", (0, 6.45, dos + 1.8), .08, 7.7, "x", 12); lanternes(m, (-1.9, 1.85), 6.2, dos + 1.0); hamac(m, (-3.55, 4.7, dos + .15), (-3.55, 4.7, dos + 1.75))
    for x in (-3.75, 0, 3.75): m.boite("BoisIroko", (x, 3.0, dos + 1.0), (.14, .2, 2.0), .02)
    for i in range(9): m.boite("BoisIroko", (-3.95 + i * .11, 4.75, -2.17), (.05, 2.5, .08), .01)   # claustra côté rue


def toit_grande_villa(m):
    """Deux chaumes qui se croisent : celui de la maison et celui de la suite, qui avance au-dessus du balcon."""
    dos = 6.46; chaume(m, -4.95, 4.95, -2.05, dos, 6.95, 3.0, .75, .42, 6, 12); chaume(m, .1, 4.95, 2.4, dos + 2.5, 6.9, 2.5, .55, .5, 5, 13, "z"); balcon(m, 10.2, dos, dos + 2.6, 3.4)
    for x in (-4.9, .1, 4.9): poteau(m, x, -.1, 3.2 if x < 0 else 7.05, dos + 2.4, .12, "BoisIroko")
    m.cyl("BoisIroko", (2.5, 7.0, dos + 2.4), .08, 5.0, "x", 12); [m.cyl("BoisIroko", (x, 7.0, dos + 1.2), .07, 2.5, "z", 12) for x in (.1, 4.9)]; lanternes(m, (1.2, 3.8), 6.7, dos + 1.4)
    # Pare-soleil de bois à l'ouest du balcon, et mur de pierre de corail à l'angle de la rue
    for i in range(11): m.boite("BoisIroko", (-4.8 + i * .42, 6.62, dos + .75), (.07, .16, 1.5), .012)
    m.boite("BoisIroko", (-2.7, 6.52, dos + 1.42), (4.5, .12, .1), .015); [poteau(m, x, 3.4, 6.5, dos + 1.42, .055, "BoisIroko") for x in (-4.85, -.6)]
    m.boite("PierreCorail", (-4.65, 3.4, -2.16), (.62, 7.0, .14), .03, 3)


def piscine(m, l=3.2, p=4.0, bord="PierreCorail", fond="Mosaique", cascade=False):
    """Bassin hors sol : margelle, marches, eau claire et éclairage. Entrée vers -Z. cascade : l'eau déborde du côté de la mer."""
    b, h = .3, .38
    for s in (-1, 1): m.boite(bord, (s * (l - b) / 2, h / 2 - .06, 0), (b, h + .08, p - 2 * b), .03, 3)
    m.boite(bord, (0, h / 2 - .06, (b - p) / 2), (l, h + .08, b), .03, 3); m.boite(bord, (0, h / 2 - (.08 if cascade else .06), (p - b) / 2), (l - 2 * b if cascade else l, h + (.02 if cascade else .08), b), .03, 3)
    if cascade: [m.boite(bord, (s * (l - b) / 2, h / 2 - .06, (p - b) / 2), (b, h + .08, b), .03, 3) for s in (-1, 1)]
    m.boite(fond, (0, .0, 0), (l - 2 * b + .02, .04, p - 2 * b + .02), .004); m.boite("EauPiscine", (0, .3, b / 2 if cascade else 0), (l - 2 * b, .01, p - 2 * b + (b if cascade else 0)), .002)
    for s in (-1, 1): m.boite(bord, (0, .065, -p / 2 + (b + .17 if s > 0 else -.17)), (1.4, .25, .34), .025, 3)
    for z in (-p * .28, p * .28): [m.cyl("BandeauLumiere", (s * (l / 2 - b - .006), .18, z), .06, .02, "x", 18) for s in (-1, 1)]
    if cascade: m.boite("EauPiscine", (0, .16, p / 2 + .008), (l - 2 * b, .29, .01), .002); m.boite(bord, (0, .03, p / 2 + .22), (l, .14, .42), .03, 3); m.boite("EauPiscine", (0, .104, p / 2 + .2), (l - .3, .008, .26), .002)
    for s in (-1, 1): m.tuyau("Alu", [(s * .62, .1, -p / 2 + b + .3), (s * .62, .95, -p / 2 + b + .1), (s * .62, .98, -p / 2 + .08), (s * .62, .38, -p / 2 + .04)], .02)


def garde_verre(m, a, b, y, h=.95):
    """Garde-corps de verre entre deux points (x, z)."""
    lg = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(1, round(lg / 1.7)); axe = abs(b[0] - a[0]) > abs(b[1] - a[1])
    for i in range(n):
        t = (i + .5) / n; c = (a[0] + (b[0] - a[0]) * t, y + h / 2 + .06, a[1] + (b[1] - a[1]) * t); l = lg / n - .06; m.boite("Verre", c, (l, h - .1, .016) if axe else (.016, h - .1, l), .003)
    m.boite("BoisIroko", ((a[0] + b[0]) / 2, y + h + .04, (a[1] + b[1]) / 2), (lg + .06, .05, .08) if axe else (.08, .05, lg + .06), .012)
    for i in range(n + 1): t = i / n; m.boite("Alu", (a[0] + (b[0] - a[0]) * t, y + .1, a[1] + (b[1] - a[1]) * t), (.05, .2, .05), .006)


def balcon(m, l, z0, z1, y, mat="EnduitBlanc"):
    """Dalle en porte-à-faux derrière la maison, vue sur la mer."""
    m.boite(mat, (0, y - .13, (z0 + z1) / 2), (l, .24, z1 - z0), .03); plancher(m, -l / 2 + .08, l / 2 - .08, z0, z1 - .08, y + .03, "BoisIroko"); garde_verre(m, (-l / 2 + .06, z1 - .08), (l / 2 - .06, z1 - .08), y + .03)
    for s in (-1, 1): garde_verre(m, (s * (l / 2 - .06), z0), (s * (l / 2 - .06), z1 - .08), y + .03)


def toit_marina(m):
    """Capitainerie : toit-terrasse de bois, vigie vitrée, mât à fanions, panneaux solaires et balcon sur la mer."""
    y = 6.88; z0, z1 = -2.1, 7.7; x = 5.95
    m.boite("PlanchesBlanches", (0, y + .02, (z0 + z1) / 2), (2 * x + 1.1, .22, z1 - z0 + 1.2), .04); plancher(m, -x - .3, x + .3, z0 - .3, z1 + .3, y + .17, "BoisPonton")
    for a, b in (((-x - .35, z0 - .4), (x + .35, z0 - .4)), ((x + .35, z0 - .4), (x + .35, z1 + .4)), ((x + .35, z1 + .4), (-x - .35, z1 + .4)), ((-x - .35, z1 + .4), (-x - .35, z0 - .4))): rambarde(m, a, b, y + .15, .85, "PlanchesBlanches")
    # vigie
    vx, vz, r, vy = -2.6, 1.6, 1.7, y + .15; n = 8
    for i in range(n):
        a0, a1 = (i + .5) * math.pi / 4, (i + 1.5) * math.pi / 4; p, q = (vx + r * math.cos(a0), vz + r * math.sin(a0)), (vx + r * math.cos(a1), vz + r * math.sin(a1))
        dalle(m, "PlanchesBlanches", (p[0], vy, p[1]), (q[0], vy, q[1]), (q[0], vy + .8, q[1]), (p[0], vy + .8, p[1]), .06); dalle(m, "VitreSoir", (p[0], vy + .8, p[1]), (q[0], vy + .8, q[1]), (q[0], vy + 1.95, q[1]), (p[0], vy + 1.95, p[1]), .03); m.cyl("PlanchesBlanches", (p[0], vy + 1.0, p[1]), .06, 2.0, "y", 10)
    m.cyl("ToileTurquoise", (vx, vy + 2.02, vz), r + .35, .1, "y", 40, biseau=.02); m.cyl("ToileTurquoise", (vx, vy + 2.5, vz), r + .25, .9, "y", 40, r2=.12); m.cyl("Alu", (vx, vy + 3.3, vz), .03, .8, "y", 10)
    # mât et fanions
    mx, mz = 3.4, 1.0; m.cyl("PlanchesBlanches", (mx, y + 3.2, mz), .08, 6.2, "y", 16, r2=.04); m.cyl("PlanchesBlanches", (mx, y + 4.6, mz), .045, 2.6, "x", 12)
    for k, (bx, bz) in enumerate(((-x + .2, z1), (x, z0 + .4))):
        for i in range(14):
            t = (i + .5) / 14; px, py, pz = mx + (bx - mx) * t, y + 6.1 - (5.0) * t - .5 * math.sin(math.pi * t), mz + (bz - mz) * t; c = ("ToileCorail", "ToileJaune", "ToileTurquoise", "ToileRayee")[(i + k) % 4]
            dalle(m, c, (px - .14, py, pz), (px + .14, py, pz), (px + .01, py - .34, pz), (px - .01, py - .34, pz), .008)
        m.tuyau("Corde", [(mx + (bx - mx) * t, y + 6.12 - 5.0 * t - .5 * math.sin(math.pi * t), mz + (bz - mz) * t) for t in [i / 16 for i in range(17)]], .012)
    for i in range(3): m.boite("PanneauBleu", (2.0 + i * 1.35, y + .52, 5.4), (1.25, .05, 2.0), .01, rot=Matrix.Rotation(-.32, 3, "X")); m.boite("Alu", (2.0 + i * 1.35, y + .3, 5.9), (1.1, .5, .05), .005)
    # enseigne et bouée au-dessus du portail
    m.boite("BoisIroko", (-2.0, 3.62, -2.2), (3.6, .52, .06), .02); m.texte("Etiquette", "MARINA DU LAGON", (-2.0, 3.6, -2.235), .27, "-z", .012)
    m.anneau("ToileCorail", (4.85, 3.3, -2.17), .26, .42, .1, "z", 36)
    balcon(m, 11.7, 7.66, 9.86, 3.3, "PlanchesBlanches"); [poteau(m, sx, -.1, 3.1, 9.66, .1, "BoisIroko") for sx in (-5.6, -1.9, 1.9, 5.6)]


def toit_palais(m):
    """Palais du Lagon : dalles blanches, bassin suspendu, pavillon de chaume et jardinières au sommet, balcons à chaque étage."""
    y = 10.18; z0, z1 = -2.1, 8.5; x = 6.5
    m.boite("EnduitBlanc", (0, y + .06, (z0 + z1) / 2), (2 * x + 1.7, .34, z1 - z0 + 2.0), .07, 4); plancher(m, -x - .5, x + .5, z0 - .7, z1 + .7, y + .26, "BoisIroko")
    for a, b in (((-x - .7, z0 - .85), (x + .7, z0 - .85)), ((x + .7, z0 - .85), (x + .7, z1 + .85)), ((x + .7, z1 + .85), (-x - .7, z1 + .85)), ((-x - .7, z1 + .85), (-x - .7, z0 - .85))): garde_verre(m, a, b, y + .24)
    chaume(m, -5.4, 1.4, .1, 5.2, y + 2.75, 2.1, .7, .4, 4, 21)
    for px in (-5.2, -2.0, 1.2):
        for pz in (.3, 5.0): poteau(m, px, y + .2, y + 2.95, pz, .1, "BoisIroko")
    # bassin
    m.boite("EnduitBlanc", (4.3, y + .5, 3.0), (3.4, .7, 7.0), .06, 3); m.boite("EauBassin", (4.3, y + .845, 3.0), (3.0, .03, 6.6), .004)
    # jardinières
    g = random.Random(8)
    for px, pz in ((-6.3, -1.9), (-6.3, 7.9), (1.9, -1.9), (2.0, 7.9), (6.3, -1.9)):
        m.boite("EnduitBlanc", (px, y + .55, pz), (.9, .7, .9), .06, 3); m.boite("Coco", (px, y + .89, pz), (.76, .02, .76), .002)
        feuilles(m, "PlantePalme", [(V(px, y + .9, pz), i * 2.4 + g.random(), 1.2 - i * .075, g.uniform(1.3, 1.8), .62, 1.1, g.uniform(-.2, .2), .85) for i in range(14)], 7)
    for yy in (3.3, 6.6): balcon(m, 12.7, 8.46, 10.66, yy)
    for px in (-6.1, 6.1): m.boite("EnduitBlanc", (px, 4.95, 10.4), (.34, 10.1, .34), .03)
    # marquise et bandeau lumineux sur la rue
    for yy in (3.3, 6.6): m.boite("EnduitBlanc", (0, yy, -2.45), (12.9, .26, .75), .04); m.boite("BandeauLumiere", (0, yy - .142, -2.6), (12.4, .02, .05), .002)
    m.texte("Alu", "PALAIS DU LAGON", (-2.0, 3.27, -2.835), .2, "-z", .02)


def hamac(m, a, b):
    """Hamac tendu entre deux points."""
    p, q = Vector(a), Vector(b); surface(m, "ToileRayee", lambda u, v: (lambda t: (p.x + (q.x - p.x) * t + (v - .5) * .95 * math.sin(math.pi * u) ** .5, p.y + (q.y - p.y) * t - .62 * math.sin(math.pi * t) - .16 * math.sin(math.pi * v), p.z + (q.z - p.z) * t))(.14 + .72 * u), 24, 8, .012)
    for t in (0, 1):
        for i in range(7): f = p.lerp(q, .14 if not t else .86); m.tuyau("Corde", [tuple(p if not t else q), (f.x + (i / 6 - .5) * .5, f.y - .62 * math.sin(math.pi * .14) - .04, f.z)], .006)


def aquarium(m):
    """Grand aquarium d'eau de mer, sur son meuble. Dos au mur (+Z). Les poissons nagent : pièces Piece_Poisson."""
    l, h, p, y = 2.4, .95, .52, .72; g = random.Random(4)
    m.boite("BoisIroko", (0, y / 2, 0), (l + .06, y, p + .04), .02); [m.boite("Puce", (x, y / 2, -p / 2 - .021), (.006, y - .1, .004), .001) for x in (-.6, 0, .6)]; [m.boite("Alu", (x, y * .62, -p / 2 - .03), (.02, .2, .02), .006) for x in (-.68, -.52, .52, .68)]
    m.boite("Verre", (0, y + h / 2, 0), (l, h, p), .008); m.boite("EauAquarium", (0, y + h / 2 - .04, 0), (l - .03, h - .1, p - .03), .002); m.boite("FondAquarium", (0, y + h / 2, p / 2 - .012), (l - .03, h - .03, .004), .001)
    surface(m, "SableClair", lambda u, v: ((u - .5) * (l - .04), y + .06 + .05 * noise.noise(Vector((u * 5, v * 2, 1))) + .03 * v, (v - .5) * (p - .04)), 40, 8)
    for i in range(9):
        x = -1.05 + i * .26 + g.uniform(-.05, .05); r = g.uniform(.05, .12); z = g.uniform(-.06, .14); surface(m, ("ToileCorail", "PierreCorail", "ToileJaune", "Rocher", "ToileTurquoise")[i % 5], lambda u, v: (lambda a, b: (x + r * math.cos(b) * math.cos(a) * (1 + .25 * noise.noise(Vector((a * 2, b * 3, i)))), y + .06 + r * 1.3 * abs(math.sin(b)) * (1 + .3 * noise.noise(Vector((a * 3, b * 2, i + 9)))), z + r * math.cos(b) * math.sin(a)))(u * 6.28318, v * 1.5708), 18, 9, 0, True)
        for k in range(6): a = g.uniform(0, 6.28); hh = g.uniform(.18, .42); m.tuyau(("ToileCorail", "PlastiqueVert", "ToileJaune")[(i + k) % 3], [(x + .1 * math.cos(a) * t + .03 * math.sin(t * 6 + k), y + .08 + hh * t, z + .06 * math.sin(a) * t) for t in (0, .25, .5, .75, 1)], .008)
    m.boite("Puce", (0, y + h + .04, 0), (l + .06, .09, p + .05), .02); m.boite("BandeauLumiere", (0, y + h - .012, 0), (l - .3, .012, .12), .002)
    for i in range(8):
        n = len(m.formes); x, yy, z = -.9 + i * .26, y + .3 + (i * 37 % 50) / 100, -.12 + (i * 53 % 24) / 100; t = .055 + .012 * (i % 3); c = ("ToileJaune", "ToileCorail", "Bleu")[i % 3]
        surface(m, c, lambda u, v: (lambda a, k: (x + (k - .5) * 2.4 * t, yy + t * .62 * math.sin(math.pi * k) ** .7 * math.sin(a), z + t * .22 * math.sin(math.pi * k) ** .7 * math.cos(a)))(u * 6.28318, .02 + .96 * v), 12, 10, 0, True)
        surface(m, "Etiquette" if i % 3 != 1 else "Puce", lambda u, v: (x - t * 1.1 - u * t * .7, yy + (v - .5) * t * (.3 + 1.1 * u), z), 3, 3, .003); m.boite("Puce", (x + t * .82, yy + t * .12, z), (.007, .009, t * .34), .002)
        f = m.formes[n:]; del m.formes[n:]; m.pieces[f"Poisson{i}"] = ((x, yy, z), f)


# ---------- Mer et port ----------

def ponton(m, l=4.0, b=2.4, eau=-3.2):
    """Tronçon de ponton, le long de Z, tablier à y = 0. Deux paires de pilotis."""
    plancher(m, -b / 2, b / 2, -l / 2, l / 2, 0)
    for s in (-1, 1): m.boite("BoisFlotte", (s * (b / 2 - .16), -.15, 0), (.16, .2, l), .01)
    for z in (-l / 2 + .5, l / 2 - .5):
        for s in (-1, 1): m.cyl("BoisFlotte", (s * (b / 2 - .02), (eau + .55) / 2, z), .12, .55 - eau, "y", 14, biseau=.02); m.cyl("BoisVieuxPort", (s * (b / 2 - .02), eau / 2 - .45, z), .128, -eau - .9, "y", 14); m.anneau("Corde", (s * (b / 2 - .02), .3, z), .115, .15, .09, "y", 18)
        m.boite("BoisFlotte", (0, -.3, z), (b + .1, .16, .14), .01)


def taquet(m):
    """Bout de ponton : échelle, bouée de sauvetage et taquets d'amarrage. Tablier à y = 0, bord à x = 0."""
    for s in (-1, 1): m.tuyau("Inox", [(.05, .85, s * .2), (.12, .95, s * .2), (.2, .8, s * .2), (.2, -1.9, s * .2)], .02)
    for i in range(7): m.cyl("Inox", (.2, .1 - i * .28, 0), .016, .4, "z", 10)


def balise(m, couleur="PhareRouge"):
    """Bouée de chenal, flottaison à y = 0."""
    m.cyl(couleur, (0, .1, 0), .62, .7, "y", 36, r2=.55, biseau=.05); m.anneau("Gris", (0, .28, 0), .6, .68, .14, "y", 36)
    for i in range(4): a = i * math.pi / 2 + .4; m.tuyau(couleur, [(math.cos(a) * .42, .45, math.sin(a) * .42), (math.cos(a) * .16, 2.1, math.sin(a) * .16)], .028)
    m.cyl(couleur, (0, 2.12, 0), .2, .08, "y", 24); m.cyl("LedRouge" if couleur == "PhareRouge" else "LedVerte", (0, 2.26, 0), .08, .2, "y", 18, biseau=.02); [m.anneau(couleur, (0, y, 0), r - .015, r + .015, .03, "y", 24) for y, r in ((.95, .34), (1.5, .25))]


def phare(m, h=17.0):
    """Phare rouge et blanc sur son socle de corail, porte vers -Z. La lanterne est au point « Feu »."""
    m.cyl("PierreCorail", (0, .5, 0), 4.2, 1.4, "y", 40, r2=3.8, biseau=.06); r = lambda t: 2.3 - .95 * t ** .85; n = 7
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n; m.cyl("PhareRouge" if i % 2 else "PhareBlanc", (0, 1.2 + h * (t0 + t1) / 2, 0), r(t0), h / n, "y", 48, r2=r(t1))
        if i in (2, 4, 6) or i == 1: a = -math.pi / 2 + (i - 2) * .9; m.boite("Vitre", (math.cos(a) * r((t0 + t1) / 2) * .985, 1.2 + h * (t0 + t1) / 2, math.sin(a) * r((t0 + t1) / 2) * .985), (.5, .9, .5), .01, rot=Matrix.Rotation(-a, 3, "Y") if False else None)
    y = 1.2 + h; m.cyl("PhareBlanc", (0, y + .12, 0), 1.5, .5, "y", 48, r2=2.05, biseau=.02); m.cyl("Fonte", (0, y + .42, 0), 2.15, .12, "y", 48)
    for k in (.45, .9): m.anneau("PhareRouge", (0, y + .48 + k, 0), 2.03, 2.08, .04, "y", 48)
    for i in range(16): a = i * math.pi / 8; m.cyl("PhareRouge", (math.cos(a) * 2.05, y + .93, math.sin(a) * 2.05), .022, .92, "y", 8)
    m.cyl("PhareBlanc", (0, y + .72, 0), 1.15, .6, "y", 32); m.cyl("VitreClaire" if "VitreClaire" in C.MATERIAUX else "Vitre", (0, y + 1.8, 0), 1.02, 1.6, "y", 24)
    for i in range(8): a = i * math.pi / 4; m.cyl("PhareRouge", (math.cos(a) * 1.06, y + 1.8, math.sin(a) * 1.06), .035, 1.6, "y", 8)
    m.cyl("PhareRouge", (0, y + 3.05, 0), 1.35, .9, "y", 40, r2=.16, biseau=.02); m.cyl("PhareRouge", (0, y + 3.6, 0), .16, .3, "y", 16, biseau=.04); m.cyl("Fonte", (0, y + 4.1, 0), .025, .9, "y", 8); m.points["Feu"] = (0, y + 1.8, 0)
    porte(m, (0, 1.2, -r(0) - .02), 1.0, 2.1, "z", -1, "VoletTurquoise"); [m.boite("PierreCorail", (0, 1.05 - i * .22, -4.0 - i * .32), (2.0, .22, .5), .02) for i in range(5)]


def ferry(m):
    """Ferry à quai, vu de derrière : la rampe est vers -Z, au niveau du quai (y = 0). On embarque en roulant dessus."""
    l, L, eau = 11.0, 34.0, -1.35; z0, z1 = 3.2, 3.2 + L; larg = lambda t: l / 2 * (1 - max(0, (t - .55) / .45) ** 2.3 * .97)
    def coque(y0, y1, mat, k0=1, k1=1):
        for s in (-1, 1): surface(m, mat, lambda u, v: (s * larg(u) * (k0 + (k1 - k0) * v), y0 + (y1 - y0) * v + .9 * max(0, u - .6) ** 2 * v * 4, z0 + L * u), 44, 6, .08)
    coque(eau - 1.0, .1, "CoqueFerryBleue", .84, 1); coque(.1, 2.6, "CoqueFerry"); coque(-.02, .16, "PhareRouge", 1.012, 1.012)
    surface(m, "Fonte", lambda u, v: ((v * 2 - 1) * larg(u) * .98, -.04, z0 + L * u), 40, 6)
    k = len(m.formes); m.boite("Fonte", (0, -.1, z0 - 1.7), (5.6, .12, 3.7), .02); [m.boite("BandeFerry", (s * 2.6, -.03, z0 - 1.7), (.14, .02, 3.6), 0) for s in (-1, 1)]; [m.boite("Zinc", (0, -.035, z0 - 3.3 + i * .32), (5.0, .02, .05), 0) for i in range(11)]; f = m.formes[k:]; del m.formes[k:]; m.pieces["Rampe"] = ((0, -.1, z0), f)   # elle se lève au départ
    for s in (-1, 1): m.boite("CoqueFerry", (s * 4.2, 1.3, z0 + .1), (2.6, 2.8, .3), .04); m.boite("BandeFerry", (s * 2.98, 1.3, z0 - .07), (.2, 2.7, .04), .01); m.cyl("Fonte", (s * 2.8, 2.3, z0 - .3), .06, .9, "x", 12); m.tuyau("Fonte", [(s * 2.75, 2.4, z0 - .1), (s * 2.7, 0, z0 - 3.3)], .025)
    # Pont supérieur, salon et passerelle
    haut = 5.2; surface(m, "CoqueFerry", lambda u, v: ((v * 2 - 1) * larg(u * .8) * .99, haut, z0 + 4 + (L - 8) * u), 30, 6, .16)
    for s in (-1, 1):
        for i in range(9): z = z0 + 5 + i * 2.6; m.boite("CoqueFerry", (s * larg((z - z0) / L) * .96, 3.9, z), (.22, 2.7, .3), .03)
        surface(m, "CoqueFerry", lambda u, v: (s * larg((4 + (L - 8) * u) / L) * .985, 4.6 + .6 * v, z0 + 4 + (L - 8) * u), 30, 2, .06)
        rambarde_fer(m, [(s * larg(t) * .95, haut + .08, z0 + L * t) for t in [.13 + i * .055 for i in range(13)]])
    m.boite("CoqueFerry", (0, 6.6, 19), (7.4, 2.7, 13), .25, 4); m.boite("VitreFonce", (0, 6.85, 19), (7.46, .95, 12.2), .05); m.boite("VitreFonce", (0, 6.85, 19), (6.6, .95, 13.06), .05); [m.boite("CoqueFerry", (s * 3.72, 6.85, 13.6 + i * 1.8), (.06, 1.0, .16), 0) for s in (-1, 1) for i in range(7)]
    m.boite("CoqueFerryBleue", (0, 8.02, 19), (7.6, .16, 13.2), .04); m.boite("CoqueFerry", (0, 9.2, 22.4), (6.4, 2.2, 4.4), .2, 4); m.boite("VitreFonce", (0, 9.5, 22.4), (6.46, .9, 3.9), .04); m.boite("VitreFonce", (0, 9.5, 22.4), (5.8, .9, 4.46), .04); m.boite("CoqueFerryBleue", (0, 10.36, 22.4), (6.9, .16, 4.9), .04)
    for s in (-1, 1): m.boite("CoqueFerryBleue", (s * 2.2, 9.6, 15.2), (1.3, 3.2, 2.0), .3, 4); m.boite("PhareRouge", (s * 2.2, 10.5, 15.2), (1.34, .5, 2.04), .1); m.cyl("Fonte", (s * 2.2, 11.4, 15.2), .28, .5, "y", 20); [m.cyl("Bouee", (s * 5.2, haut + .55, 10 + i * 4.5), .001, .001, "y", 6) for i in range(0)]
    for s in (-1, 1):
        for i in range(3): z = 13.5 + i * 4.4; B_canot(m, s * 4.7, haut + 1.0, z)
    m.cyl("CoqueFerry", (0, 12.2, 22.2), .09, 3.6, "y", 14); m.boite("CoqueFerry", (0, 12.6, 22.2), (2.0, .1, .22), .03); m.cyl("Fonte", (0, 13.1, 22.0), .12, .1, "y", 16); m.boite("Alu", (0, 13.25, 22.0), (1.7, .16, .12), .04)
    m.boite("CoqueFerryBleue", (0, 3.7, z0 + .3), (7.0, .7, .3), .05); m.texte("Etiquette", "FERRY DES ÎLES", (0, 3.7, z0 + .14), .5)
    for s in (-1, 1): m.boite("LampeSodium" if "LampeSodium" in C.MATERIAUX else "Lanterne", (s * 2.4, 4.9, z0 + 6), (1.4, .06, .2), .02)
    # Tableau arrière sous la rampe, et rideau de lanières au milieu de la cale : derrière, on ne voit plus rien.
    m.boite("CoqueFerryBleue", (0, (eau - 1) / 2, z0 + .06), (l * .93, 1.0 - eau - .02, .12), .02)
    m.boite("CoqueFerry", (0, 4.4, z0 + 16.4), (l * .97, 1.5, .3), .03); [m.boite("CoqueFerry", (s * 4.25, 1.85, z0 + 16.4), (2.5, 3.7, .3), .03) for s in (-1, 1)]; [m.boite("BandeFerry", (s * 3.04, 1.85, z0 + 16.22), (.12, 3.6, .05), .01) for s in (-1, 1)]
    m.boite("Puce", (0, 1.82, z0 + 16.5), (6.0, 3.68, .02), 0)
    for i in range(24): m.boite("PlastiqueNoir" if "PlastiqueNoir" in C.MATERIAUX else "Noir", (-2.88 + i * .25, 1.84, z0 + 16.34 + .03 * (i % 2)), (.27, 3.62, .012), .003)


def rambarde_fer(m, pts, h=1.0):
    for p in pts: m.cyl("CoqueFerry", (p[0], p[1] + h / 2, p[2]), .025, h, "y", 8)
    for k in (.35, .68, 1.0): m.tuyau("CoqueFerry", [(p[0], p[1] + h * k, p[2]) for p in pts], .02 if k < 1 else .03)


def B_canot(m, x, y, z):
    surface(m, "Bouee", lambda u, v: (lambda a, k: (x + .5 * k * math.cos(a), y + .5 * k * math.sin(a), z + (v - .5) * 2.6))(u * 6.28318, math.sin(math.pi * min(1, max(0, v))) ** .35), 20, 14, 0, True); [m.anneau("Zinc", (x, y, z + d), .49, .52, .06, "z", 20) for d in (-.6, .6)]; [m.boite("Zinc", (x, y - .5, z + d), (.5, .16, .12), .01) for d in (-.6, .6)]


def quai(m, l=9.0, p=8.0, eau=-3.0):
    """Quai de béton, bord vers +Z, dessus à y = 0."""
    m.boite("Soubassement", (0, eau / 2, 0), (l, -eau, p), .03)
    for s in (-1, 1): m.boite("BandeFerry", (s * (l / 2 - .3), .005, 0), (.16, .012, p), 0); m.cyl("Fonte", (s * (l / 2 - .7), .22, p / 2 - .5), .14, .44, "y", 20, biseau=.03); m.cyl("Fonte", (s * (l / 2 - .7), .44, p / 2 - .5), .22, .09, "y", 24, biseau=.03)
    for i in range(6): x = (i - 2.5) * l / 6; m.anneau("Puce", (x, -.75, p / 2 + .12), .16, .42, .24, "z", 28)


# ---------- Plage ----------

def parasol(m, a="ToileCorail", b="ToileRayee"):
    """Parasol rayé un peu penché et deux transats."""
    m.cyl("BoisIroko", (0, 1.15, 0), .028, 2.5, "y", 12)
    for i in range(12):
        t0, t1 = i * math.pi / 6, (i + 1) * math.pi / 6; surface(m, a if i % 2 else b, lambda u, v: (lambda t, r: (math.cos(t) * r, 2.42 - .42 * v ** 1.6 - .05 * v * math.sin(math.pi * u), math.sin(t) * r))(t0 + (t1 - t0) * u, 1.45 * v), 4, 6, .008)
        surface(m, b if i % 2 else a, lambda u, v: (lambda t: (math.cos(t) * 1.45, 2.0 - .13 * v * (1 - .5 * abs(u - .5)), math.sin(t) * 1.45))(t0 + (t1 - t0) * u), 4, 2, .006); m.tuyau("Alu", [(0, 2.4, 0), (math.cos(t0) * 1.42, 1.99, math.sin(t0) * 1.42)], .007)
    m.cyl("BoisIroko", (0, 2.47, 0), .035, .1, "y", 12, biseau=.012)
    for s in (-1, 1): transat(m, s * .95, .15, a if s > 0 else "ToileTurquoise")


def transat(m, x, z, toile="ToileCorail"):
    prof = [(-.95, .33), (-.5, .31), (.1, .32), (.35, .4), (.95, .86)]
    for s in (-1, 1): m.tuyau("BoisIroko", [(x + s * .31, y, z + d) for d, y in prof], .025); [m.boite("BoisIroko", (x + s * .3, .16, z + d), (.05, .34, .05), .008) for d in (-.75, .3)]; m.tuyau("BoisIroko", [(x + s * .31, .72, z + .75), (x + s * .3, .02, z + .95)], .022)
    from exterieur import interp
    surface(m, toile, lambda u, v: (x + (u - .5) * .58, interp(prof, -.92 + 1.84 * v) + .02 - .03 * math.sin(math.pi * u), z - .92 + 1.84 * v), 6, 24, .02); surface(m, "ToileRayee", lambda u, v: (x + (u - .5) * .44, interp(prof, .6 + .3 * v) + .06 + .035 * math.sin(math.pi * u) * math.sin(math.pi * v), z + .58 + .3 * v), 10, 6, .03)


def planche_surf(m, couleur="ToileTurquoise", bande="ToileJaune"):
    """Planche plantée dans le sable, dessous vers -Z."""
    w = lambda t: .27 * math.sin(math.pi * min(1, .04 + .96 * t)) ** .55 * (1.05 - .12 * t)
    surface(m, "Gelcoat", lambda u, v: (lambda a: (w(v) * math.cos(a), -.25 + 2.35 * v, .035 * math.sin(a) + .16 * (v - .3) ** 2))(u * 6.28318), 28, 40, 0, True)
    surface(m, couleur, lambda u, v: ((u - .5) * 1.75 * w(.12 + .38 * v), -.25 + 2.35 * (.12 + .38 * v), -.034 * math.sqrt(max(0, 1 - ((u - .5) * 1.75) ** 2)) - .003 + .16 * (.12 + .38 * v - .3) ** 2), 12, 24); surface(m, bande, lambda u, v: ((u - .5) * .05, -.25 + 2.35 * (.05 + .9 * v), -.04 + .16 * (.05 + .9 * v - .3) ** 2), 1, 24, .003)


def cabane_surf(m):
    """Râtelier de planches et panneau de location."""
    for x in (-1.6, 1.6): poteau(m, x, -.2, 1.5, .25, .06, "BoisFlotte")
    for y in (.55, 1.25): m.cyl("BoisFlotte", (0, y, .25), .045, 3.5, "x", 12)
    for i, (a, b) in enumerate((("ToileTurquoise", "ToileJaune"), ("ToileCorail", "ToileTurquoise"), ("ToileJaune", "ToileCorail"), ("VoletTurquoise", "ToileRayee"), ("ToileCorail", "ToileJaune"))):
        n = len(m.formes); planche_surf(m, a, b); [o.data.transform(Matrix.Translation(Vector((-1.24 + i * .62, .04, .02))) @ Matrix.Rotation(-.1, 4, "X")) for o in m.formes[n:]]


def torche(m):
    """Torche de bambou, allumée la nuit."""
    m.cyl("Bambou", (0, .9, 0), .035, 2.0, "y", 12); [m.anneau("Corde", (0, y, 0), .034, .046, .05, "y", 14) for y in (.5, 1.1, 1.62)]; m.cyl("Bambou", (0, 1.98, 0), .05, .26, "y", 14, r2=.11); m.cyl("Fonte", (0, 2.1, 0), .085, .06, "y", 16)
    surface(m, "Lanterne", lambda u, v: (lambda a, r: (r * math.cos(a), 2.12 + .3 * v, r * math.sin(a)))(u * 6.28318, .07 * math.sin(math.pi * (.2 + .8 * v)) ** .8 + .002), 16, 10, 0, True)


def poste_secours(m):
    """Cabane de surveillance sur pilotis, vue sur la mer (-Z)."""
    for x in (-1, 1):
        for z in (-1, 1): poteau(m, x, -.3, 2.0, z, .09, "BoisFlotte")
        m.tuyau("BoisFlotte", [(x, .2, -1), (x, 1.85, 1)], .045)
    plancher(m, -1.5, 1.5, -2.1, 1.3, 2.05, "BoisPonton"); mur(m, "PlanchesBlanches", (0, 2.05, -.9), 2.4, 2.0, [(0, .8, 1.8, .9)], "z", -1); mur(m, "PlanchesBlanches", (0, 2.05, 1.2), 2.4, 2.0, [], "z", 1)
    for s in (-1, 1): mur(m, "PlanchesBlanches", (s * 1.2, 2.05, .15), 2.1, 2.0, [(0, .8, 1.0, .9)] if s < 0 else [(.3, 0, .8, 1.9)], "x", s)
    dalle(m, "ToileCorail", (-1.7, 4.0, -1.7), (1.7, 4.0, -1.7), (1.7, 4.45, 1.5), (-1.7, 4.45, 1.5), .1); rambarde(m, (-1.45, -2.05), (1.45, -2.05), 2.05, .8, "PlanchesBlanches")
    [m.boite("BoisPonton", (2.35 - i * .16, .15 + i * .27, .45), (.3, .05, .8), .008) for i in range(7)]; [m.boite("BoisFlotte", (1.9, 1.0, .45 + s * .42), (.1, 2.5, .06), .01, rot=Matrix.Rotation(-.53 if False else 0, 3, "Y")) for s in ()]
    [m.tuyau("BoisFlotte", [(2.55, 0, .45 + s * .42), (1.4, 2.0, .45 + s * .42)], .04) for s in (-1, 1)]
    m.anneau("Bouee", (-1.26, 2.75, .95), .16, .3, .09, "x", 32); m.cyl("Alu", (1.35, 4.3, -1.9), .025, 4.6, "y", 10); surface(m, "ToileJaune", lambda u, v: (1.37 + .9 * u, 6.0 + .5 * v, -1.9 + .09 * math.sin(u * 8)), 16, 4, .008); surface(m, "ToileCorail", lambda u, v: (1.37 + .9 * u, 5.5 + .5 * v, -1.9 + .09 * math.sin(u * 8)), 16, 4, .008)


def feu_de_camp(m):
    g = random.Random(5)
    for i in range(11): a = i * .571; r = g.uniform(.12, .17); surface(m, "Rocher", lambda u, v: (lambda p, q: (math.cos(a) * .62 + r * math.cos(q) * math.cos(p), .04 + r * .75 * math.sin(q), math.sin(a) * .62 + r * math.cos(q) * math.sin(p)))(u * 6.28318, (v - .5) * math.pi), 10, 7, 0, True)
    for i in range(6): a = i * 1.047; m.tuyau("Ecorce", [(math.cos(a) * .42, .05, math.sin(a) * .42), (math.cos(a) * .04, .42, math.sin(a) * .04)], .045)
    m.cyl("Lanterne", (0, .06, 0), .3, .05, "y", 20)
    for a in (.6, 2.7, 4.7): n = len(m.formes); m.cyl("Ecorce", (0, .2, 0), .2, 1.7, "x", 16); [o.data.transform(Matrix.Rotation(a + math.pi / 2, 4, "Z") @ Matrix.Translation(Vector((0, 1.7, 0)))) for o in m.formes[n:]]


def totem(m, noms=("PLAGE", "PORT", "PHARE")):
    """Poteau indicateur de bois flotté."""
    poteau(m, 0, -.3, 2.6, 0, .07, "BoisFlotte"); g = random.Random(2)
    for i, n in enumerate(noms): s = 1 if i % 2 else -1; m.boite(("ToileTurquoise", "ToileJaune", "ToileCorail", "ToileRayee")[i % 4], (s * .32, 2.35 - i * .36, -.09), (1.15, .26, .035), .02); m.texte("Puce" if i % 4 in (1, 3) else "Etiquette", n, (s * .32, 2.35 - i * .36, -.11), .15)


def caisse_filets(m):
    """Casiers, filet et bidons, au bord du quai."""
    for i, (x, y, z) in enumerate(((0, .28, 0), (.95, .28, .1), (.45, .78, .04))): [m.boite("BoisFlotte", (x, y + d * .23, z + e * .3), (.86, .05, .06), .006) for d in (-1, 0, 1) for e in (-1, 1)]; [m.boite("BoisFlotte", (x + e * .4, y, z), (.05, .5, .6), .006) for e in (-1, 1)]; m.boite("ToileTurquoise", (x, y, z), (.74, .4, .5), .06)
    m.tuyau("Corde", [(-.9 + .3 * math.cos(a) * (1 - a / 40), .03 + a * .004, .1 + .3 * math.sin(a) * (1 - a / 40)) for a in [i * .4 for i in range(60)]], .022); m.cyl("Bouee", (-.75, .16, -.55), .16, .26, "y", 20, biseau=.06); m.cyl("ToileJaune", (-.4, .14, -.7), .14, .24, "y", 20, biseau=.05)


def mouette(m):
    """Mouette, ailes à plat. Les ailes battent : pièces AileG et AileD."""
    surface(m, "Gelcoat", lambda u, v: (lambda a, t: (.085 * math.sin(math.pi * t) ** .75 * math.cos(a), .075 * math.sin(math.pi * t) ** .75 * math.sin(a) + .03 * (t - .5), -.24 + .5 * t))(u * 6.28318, .02 + .96 * v), 16, 16, 0, True)
    surface(m, "Gelcoat", lambda u, v: (lambda a, q: (.052 * math.cos(q) * math.cos(a), .05 + .05 * math.sin(q), .26 + .06 * math.cos(q) * math.sin(a)))(u * 6.28318, (v - .5) * math.pi), 14, 10, 0, True); m.cyl("ToileJaune", (0, .045, .345), .016, .07, "z", 8, r2=.005); surface(m, "Zinc", lambda u, v: ((u - .5) * (.08 + .1 * v), .0, -.2 - .16 * v), 6, 3, .008)
    for s in (-1, 1): m.boite("Puce", (s * .04, .066, .285), (.014, .014, .014), .005)
    for s, n in ((-1, "AileG"), (1, "AileD")):
        a = len(m.formes); surface(m, "Zinc", lambda u, v: (s * (.05 + .62 * u), .03 + .07 * math.sin(u * 2.6), .1 + .05 * math.sin(u * 3.1) - .2 * u * u - (.2 - .15 * u ** 2) * v), 14, 4, .01); surface(m, "Puce", lambda u, v: (s * (.55 + .13 * u), .098 - .02 * u, .02 - .07 * u - .09 * v * (1 - .5 * u)), 4, 2, .012); f = m.formes[a:]; del m.formes[a:]; m.pieces[n] = ((s * .05, .04, .03), f)


C.MATERIAUX.update({"BoisVieuxPort": ((92, 88, 70), 0, .95, 0), "BandeFerry": ((246, 200, 48), 0, .6, 0), "VitreFonce": ((24, 34, 44), 0, .08, 0)}); C.IMAGES.update({"BoisVieuxPort": ("Ext_Planches.jpg", .8)})

OBJETS = {f"rue-{n}": v for n, v in {
    "palmier-1": (palmier, F()), "palmier-2": (palmier, F(h=9.4, penche=3.4, graine=2, palmes=28, long=4.1, r=.2)), "palmier-3": (palmier, F(h=5.2, penche=1.0, graine=3, palmes=24, long=3.4)), "palmier-4": (palmier, F(h=2.2, penche=.3, graine=4, palmes=17, long=2.7, r=.21)),
    "bananier-1": (bananier, F()), "bananier-2": (bananier, F(graine=4, h=2.5, feuilles_n=12)), "hibiscus": (massif, F()), "oyat": (touffe, F()), "oyat-2": (touffe, F(graine=3, n=40, h=.8, r=.9)), "roche-cote-1": (rocher_cote, F(t=2.2, graine=4)), "roche-cote-2": (rocher_cote, F(t=3.4, graine=7)),
    "bungalow-1": (bungalow, F()), "bungalow-2": (bungalow, F(l=8.6, p=6.8, murs="EnduitCorail", volets="PlanchesBlanches", graine=2, toit=2.6)), "bungalow-3": (bungalow, F(l=6.6, p=5.8, murs="EnduitLagon", volets="VoletTurquoise", graine=3, toit=2.1)), "bungalow-4": (bungalow, F(l=7.8, p=6.4, murs="EnduitCitron", volets="ToileCorail", graine=4, toit=2.4)),
    "visite-1": (bungalow, F(visite=True)), "visite-2": (bungalow, F(visite=True, l=8.6, p=6.8, murs="EnduitCorail", volets="PlanchesBlanches", graine=2, toit=2.6)), "visite-3": (bungalow, F(visite=True, l=6.6, p=5.8, murs="EnduitLagon", volets="VoletTurquoise", graine=3, toit=2.1)), "visite-4": (bungalow, F(visite=True, l=7.8, p=6.4, murs="EnduitCitron", volets="ToileCorail", graine=4, toit=2.4)),
    "bungalow-eau": (bungalow, F(l=6.4, p=5.6, murs="Bambou", volets="BoisIroko", pilotis=.02, profond=4.0, graine=5, toit=2.5)), "paillote": (paillote, F()), "paillote-bar": (paillote, F(l=7.6, p=5.2, nom="LE COCO BAR", graine=2)), "paillote-abri": (paillote, F(l=4.2, p=3.6, h=2.4, bar=False, graine=3)),
    "ponton": (ponton, F()), "echelle-ponton": (taquet, F()), "balise-rouge": (balise, F()), "balise-verte": (balise, F(couleur="PlastiqueVert")), "phare": (phare, F()), "ferry": (ferry, F()), "quai": (quai, F()), "boutique": (boutique, F()), "toit-petite-villa": (toit_petite_villa, F()), "piscine-1": (piscine, F()), "piscine-2": (piscine, F(l=3.6, p=6.8, bord="EnduitBlanc", cascade=True)), "piscine-3": (piscine, F(l=3.8, p=6.0, bord="EnduitBlanc")), "toit-grande-villa": (toit_grande_villa, F()), "toit-marina": (toit_marina, F()), "toit-palais": (toit_palais, F()),
    "parasol-1": (parasol, F()), "parasol-2": (parasol, F(a="ToileTurquoise")), "parasol-3": (parasol, F(a="ToileJaune")), "surf": (cabane_surf, F()), "torche": (torche, F()), "secours": (poste_secours, F()), "feu-camp": (feu_de_camp, F()), "totem": (totem, F()), "casiers": (caisse_filets, F()), "mouette": (mouette, F())}.items()}
C.MATERIAUX.update({"PlastiqueVert": ((36, 140, 84), 0, .5, 0), "Vitrine_Verre": ((210, 228, 236), 0, .04, 0)})
OBJETS["deco-aquarium"] = (aquarium, F())
C.MATERIAUX.update({"EauBassin": ((58, 190, 198), 0, .05, 0), "EauPiscine": ((64, 204, 212), 0, .04, 0), "Mosaique": ((36, 158, 176), 0, .3, 0), "EauAquarium": ((70, 176, 204), 0, .03, 0), "FondAquarium": ((16, 70, 118), 0, .5, 1.2), "SableClair": ((240, 226, 196), 0, .95, 0), "BandeauLumiere": ((255, 226, 178), 0, .4, 5)})
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.75, -1.0, .3) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
