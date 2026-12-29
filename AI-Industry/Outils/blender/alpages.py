"""Le décor de la montagne, fabriqué avec Blender : toits de chalets, village, sapins sous la neige, murets et glissières.

    python alpages.py textures                       -> Plante_SapinNeige.png, Plante_ForetNeige.png (à partir des images d'été)
    python alpages.py modeles [identifiant...]       -> Assets/AIIndustry/Art/Composants/rue-*.fbx et materiaux.json
    python alpages.py apercu <dossier> [identifiant...]
"""
import math, random, sys
import bpy, bmesh
from mathutils import Matrix, Vector, noise
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import composants as C
import exterieur as X
from exterieur import V, applique, banc, cheminee, dalle, fenetre, hasard, mur, porte, rocher, sapin
from mobilier import surface

F = dict
C.MATERIAUX.update({"EauPiscine": ((64, 204, 212), 0, .04, 0), "BoisChalet": ((172, 140, 108), 0, .8, 0), "BoisVieux": ((112, 94, 78), 0, .85, 0), "BoisMiel": ((214, 180, 136), 0, .8, 0), "PierreGrise": ((236, 232, 226), 0, .92, 0), "PlanteSapinNeige": ((236, 240, 246), 0, .7, 0),
                    "VoletSapin": ((44, 84, 64), 0, .55, 0), "VoletCarmin": ((150, 38, 40), 0, .55, 0), "VitreDome": ((60, 92, 118), .2, .08, 0), "BandeJaune": ((236, 120, 30), 0, .6, 0), "CoqueDome": ((226, 230, 236), .5, .35, 0)})
C.IMAGES.update({"BoisChalet": ("Ext_Planches.jpg", .8), "BoisVieux": ("Ext_Planches.jpg", .8), "BoisMiel": ("Ext_Planches.jpg", .8), "PierreGrise": ("Ext_Rocher.jpg", 1.4), "PlanteSapinNeige": ("Plante_SapinNeige.png", 0)})


# ---------- Neige ----------

def bosse(x, z, k=1.0): return noise.noise(Vector((x * k, z * k, 3.7)))


def manteau(m, coins, epais=.2, nu=26, nv=12, graine=0.0):
    """Couche de neige sur un pan de toit. coins : bas gauche, bas droite, haut droite, haut gauche. Elle s'arrondit et déborde un peu en bas."""
    a, b, c, d = (Vector(p) for p in coins); bord = lambda t: min(1, max(0, t)) ** .42
    def f(u, v):
        p = a.lerp(b, u).lerp(d.lerp(c, u), v); w = bord(min(u, 1 - u) * nu / 2.2) * bord(v * nv / 1.8 + .02)
        e = epais * w * (.86 + .3 * bosse(p.x + graine, p.z + p.y, .8)); return p.x, p.y + e - (1 - w) * .03, p.z
    return surface(m, "Neige", f, nu, nv, 0, False, (0, 1, 0))


def bourrelet(m, x0, x1, y, z, r=.13, graine=0.0, axe="x"):
    """Neige posée sur une arête horizontale : garde-corps, muret, corniche."""
    n = max(6, int(abs(x1 - x0) / .25))
    def f(u, v):
        t = x0 + (x1 - x0) * u; a = math.pi * v; e = r * min(1, min(u, 1 - u) * n / 1.5 + .15) ** .5 * (.8 + .4 * bosse(t + graine, z, 1.7)); p = (t, y + math.sin(a) * e * .8, z + math.cos(a) * e)
        return p if axe == "x" else (p[2], p[1], p[0])
    return surface(m, "Neige", f, n, 6, 0, False, (0, 1, 0))


def glacons(m, x0, x1, y, z, n, graine=1, axe="x"):
    g = random.Random(graine)
    for i in range(n):
        x = x0 + (x1 - x0) * (i + g.random()) / n; h = g.uniform(.08, .36); m.cyl("Glace", (x, y - h / 2, z) if axe == "x" else (z, y - h / 2, x), .004, h, "y", 7, r2=.022)


# ---------- Toits de chalet ----------

def toit_neige(m, x0, x1, z0, z1, y, pente, debord=.9, avant=1.1, bois="BoisVieux", pignon="BoisChalet", epais=.24, graine=1.0, pignons=(True, True), arriere=None):
    """Toit à deux pentes, faîtage vers la rue (Z), très débordant, sous une épaisse couche de neige."""
    xm = (x0 + x1) / 2; demi = (x1 - x0) / 2; t = math.tan(math.radians(pente)); haut = y + demi * t; bas = y - debord * t; za, zb = z0 - avant, z1 + (avant * .6 if arriere is None else arriere); e = .16
    for s in (-1, 1):
        x = xm + s * (demi + debord); pan = [(x, bas + e, za), (x, bas + e, zb), (xm, haut + e, zb), (xm, haut + e, za)]; dalle(m, bois, *(pan if s < 0 else pan), .1)
        manteau(m, [(x, bas + e, za - .05), (x, bas + e, zb + .05), (xm, haut + e, zb + .05), (xm, haut + e, za - .05)], epais, 30, 14, graine + s)
        # Chevrons, rives et planche de bord
        for i in range(int((zb - za) / .8) + 1): z = za + .12 + i * .8; tige_carree(m, bois, (x, bas + .03, z), (xm, haut + .03, z), .1)
        for z in (za - .01, zb + .01): tige_carree(m, bois, (x, bas + .06, z), (xm, haut + .06, z), .07, .3)
        glacons(m, za, zb, bas + e - .1, x + s * .02, int((zb - za) * 1.6), int(graine * 7) + s, "z")
    # Pannes qui portent l'avancée
    for q in (-1, -.5, 0, .5, 1): x = xm + q * demi; yq = haut - abs(q) * demi * t; m.boite(bois, (x, yq - .06, (za + zb) / 2), (.16, .18, zb - za - .1), .01)
    if pignon:
        for z, k, ok in ((z0, 1, pignons[0]), (z1, -1, pignons[1])):
            if not ok: continue
            bm = bmesh.new(); v = [[bm.verts.new(V(xx, yy, z + k * d)) for xx, yy in ((x0, y - .01), (xm, haut), (x1, y - .01))] for d in (0, .2)]; bm.faces.new(v[0]); bm.faces.new(v[1][::-1])
            for i in range(3): bm.faces.new((v[0][i], v[0][(i + 1) % 3], v[1][(i + 1) % 3], v[1][i]))
            m._objet(bm, pignon, lisse=False)
    return haut


def tige_carree(m, mat, a, b, l, h=None):
    a, b = V(*a), V(*b); d = b - a; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(l, h or l, d.length), verts=bm.verts)
    z = d.normalized(); cote = Vector((0, 1, 0)); cote = (cote - z * cote.dot(z)).normalized(); r = Matrix((cote, z.cross(cote), z)).transposed(); bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) / 2) @ r.to_4x4(), verts=bm.verts); m._objet(bm, mat, lisse=False)


def balcon(m, x0, x1, y, z, p=1.0, bois="BoisVieux", coeurs=True, graine=1.0):
    """Balcon de bois devant une façade, tournée vers -Z."""
    m.boite(bois, ((x0 + x1) / 2, y - .07, z - p / 2), (x1 - x0, .1, p), .01); n = int((x1 - x0) / .17)
    for x in [x0 + .05, x1 - .05] + [x0 + (x1 - x0) * i / 4 for i in (1, 2, 3)]: m.boite(bois, (x, y + .5, z - p + .06), (.1, 1.08, .1), .008); tige_carree(m, bois, (x, y - .12, z - p + .1), (x, y - .75, z), .09)
    m.boite(bois, ((x0 + x1) / 2, y + 1.03, z - p + .06), (x1 - x0 + .06, .07, .15), .012); m.boite(bois, ((x0 + x1) / 2, y + .1, z - p + .06), (x1 - x0, .07, .06), .008)
    for i in range(n): x = x0 + (i + .5) * (x1 - x0) / n; m.boite("BoisMiel", (x, y + .55, z - p + .055), (.125, .84, .025), .004)
    for s, x in ((-1, x0 + .04), (1, x1 - .04)): m.boite(bois, (x, y + 1.03, z - p / 2), (.12, .07, p), .01); [m.boite("BoisMiel", (x, y + .55, z - .1 - i * .17), (.025, .84, .125), .004) for i in range(int(p / .17))]
    bourrelet(m, x0, x1, y + 1.06, z - p + .06, .085, graine)


def colombage(m, x0, x1, y0, y1, z, bois="BoisVieux"):
    for x in (x0, x1): m.boite(bois, (x, (y0 + y1) / 2, z - .03), (.2, y1 - y0, .12), .01)
    m.boite(bois, ((x0 + x1) / 2, y1 - .1, z - .03), (x1 - x0, .22, .12), .01)


def fumee_cheminee(m, x, z, y0, y1): cheminee(m, x, z, y0, y1, "PierreGrise"); X_ = m; surface(X_, "Neige", lambda u, v: (x + (u * 2 - 1) * .39, y1 + .07 + .1 * (1 - abs(u * 2 - 1) ** 4) * (1 - abs(v * 2 - 1) ** 4), z + (v * 2 - 1) * .31), 10, 8, 0, False, (0, 1, 0))


# ---------- Logements du joueur : le jeu construit les murs, voici ce qui se pose dessus ----------

def plaid(m, x, y, z, mat): m.boite(mat, (x, y, z), (.5, .03, .62), .012, 3)


def chaise_alpage(m, x, y, z, sens=1, bois="BoisMiel", tissu="VoletCarmin"):
    """Chaise longue de bois tournée vers la vallée, un plaid dessus."""
    for s in (-1, 1): m.boite(bois, (x + s * .33, y + .34, z), (.06, .06, .86), .008); m.boite(bois, (x + s * .36, y + .56, z), (.12, .035, .74), .01); [m.boite(bois, (x + s * .33, y + .28, z + d), (.06, .56, .06), .006) for d in (-.3, .3)]
    for i in range(6): m.boite(bois, (x, y + .37 - .012 * (6 - i), z - .3 + i * .125), (.62, .025, .11), .006)
    for i in range(5): xx = x - .26 + i * .13; tige_carree(m, bois, (xx, y + .3, z - .32), (xx * .5 + x * .5 + (xx - x) * .62, y + 1.02 - abs(i - 2) * .05, z - .62), .1, .022)
    plaid(m, x, y + .4, z + .02, tissu)


def balcon_vallee(m, l, y, z, p, bois="BoisVieux", garde="planches", graine=1.0, lame="BoisMiel"):
    """Balcon derrière la maison, face aux sommets : z est le mur, p la profondeur, y le dessus du plancher."""
    n = int(p / .15); m.boite(bois, (0, y - .16, z + p / 2), (l, .1, p), .01)
    for i in range(n): m.boite(lame, (0, y - .05, z + (i + .5) * p / n), (l - .04, .09, p / n - .012), .008)
    b = z + p - .08; m.boite(bois, (0, y - .2, b), (l + .1, .28, .14), .02)
    k = max(3, round(l / 1.9))
    for i in range(k + 1):
        x = -l / 2 + .1 + i * (l - .2) / k; m.boite(bois, (x, y - .3, z + p / 2), (.16, .2, p), .015); tige_carree(m, bois, (x, y - 1.5, z + .05), (x, y - .36, z + p * .62), .14)
        if garde != "verre": m.boite(bois, (x, y + .5, b), (.12, 1.08, .12), .012)
    cotes = [((-l / 2 + .06, z), (-l / 2 + .06, b)), ((l / 2 - .06, z), (l / 2 - .06, b))]
    if garde == "verre":
        for a, c in [((-l / 2 + .06, b), (l / 2 - .06, b))] + cotes:
            lg = math.hypot(c[0] - a[0], c[1] - a[1]); q = max(1, round(lg / 1.6)); axe = abs(c[0] - a[0]) > .1
            for i in range(q): u = (i + .5) / q; w = lg / q - .07; m.boite("Verre", (a[0] + (c[0] - a[0]) * u, y + .53, a[1] + (c[1] - a[1]) * u), (w, .9, .018) if axe else (.018, .9, w), .003)
            for i in range(q + 1): u = i / q; m.boite("NoirMetal", (a[0] + (c[0] - a[0]) * u, y + .52, a[1] + (c[1] - a[1]) * u), (.05, 1.04, .05), .005)
            m.boite("NoirMetal", ((a[0] + c[0]) / 2, y + 1.05, (a[1] + c[1]) / 2), (lg + .08, .05, .09) if axe else (.09, .05, lg + .08), .012)
    else:
        m.boite(bois, (0, y + 1.05, b), (l + .1, .08, .17), .015); m.boite(bois, (0, y + .12, b), (l - .1, .08, .08), .01)
        for (ax, az), (cx, cz) in cotes: m.boite(bois, (ax, y + 1.05, (az + cz) / 2), (.15, .08, cz - az), .012); m.boite(bois, (ax, y + .12, (az + cz) / 2), (.08, .08, cz - az), .01)
        if garde == "planches":   # planches découpées, un cœur sur trois
            q = int((l - .3) / .2)
            for i in range(q):
                x = -l / 2 + .15 + (i + .5) * (l - .3) / q; m.boite("BoisMiel", (x, y + .58, b), (.15, .84, .03), .012)
                if i % 3 == 1: m.cyl("VoletCarmin", (x, y + .72, b + .017), .038, .012, "z", 20)
            for (ax, az), (cx, cz) in cotes: [m.boite("BoisMiel", (ax, y + .58, az + .14 + i * .2), (.03, .84, .15), .012) for i in range(int((cz - az) / .2))]
        else:   # croix de Saint-André
            q = k
            for i in range(q):
                x0 = -l / 2 + .16 + i * (l - .2) / q; x1 = x0 + (l - .2) / q - .12
                tige_carree(m, bois, (x0, y + .18, b), (x1, y + 1.0, b), .07); tige_carree(m, bois, (x0, y + 1.0, b), (x1, y + .18, b), .07); m.cyl("Fonte", ((x0 + x1) / 2, y + .59, b + .05), .05, .03, "z", 20)
            for (ax, az), (cx, cz) in cotes: tige_carree(m, bois, (ax, y + .18, az + .08), (ax, y + 1.0, cz - .08), .07); tige_carree(m, bois, (ax, y + 1.0, az + .08), (ax, y + .18, cz - .08), .07)
    bourrelet(m, -l / 2, l / 2, y + 1.08, b, .085, graine)
    for (ax, az), (cx, cz) in cotes: bourrelet(m, az, cz, y + 1.08, ax, .07, graine + ax, "z")
    glacons(m, -l / 2, l / 2, y - .33, b, int(l * 1.6), int(graine * 9))
    return b


def guirlande_ampoules(m, x0, x1, y, z, creux=.28):
    q = 24; pts = [(x0 + (x1 - x0) * i / q, y - creux * abs(math.sin(math.pi * 2 * i / q)), z) for i in range(q + 1)]; m.tuyau("Puce", pts, .008)
    for i in range(1, q, 2): px, py, pz = pts[i]; m.cyl("Puce", (px, py - .03, pz), .014, .04, "y", 10); m.cyl("Lanterne", (px, py - .085, pz), .028, .07, "y", 14, r2=.018)


def bain_nordique(m, x, y, z, r=.86):
    """Bain de bois fumant, cerclé de fer."""
    q = 40
    for i in range(q): a = 2 * math.pi * i / q; m.boite("BoisMiel", (x + r * math.cos(a), y + .43, z + r * math.sin(a)), (.05, .86, 2 * math.pi * r / q - .006), .008, rot=Matrix.Rotation(a, 3, "Z"))
    for h in (.18, .66): m.anneau("Fonte", (x, y + h, z), r + .022, r + .034, .05, "y", 64)
    m.cyl("EauPiscine", (x, y + .72, z), r - .03, .02, "y", 64); m.anneau("BoisVieux", (x, y + .87, z), r - .06, r + .07, .04, "y", 64)
    for k, h in enumerate((.2, .42)): m.boite("BoisVieux", (x + r + .42 - k * .2, y + h, z), (.24, .05, .7), .01); [m.boite("BoisVieux", (x + r + .42 - k * .2, y + h / 2, z + d), (.2, h, .05), .008) for d in (-.3, .3)]


def petit_chalet(m):
    x, z0, z1, y = 4.21, -2.12, 5.91, 6.08; haut = toit_neige(m, -x, x, z0, z1, y, 35, .95, 1.25, graine=1.3, arriere=1.95); colombage(m, -x + .08, x - .08, -.05, y, z0)
    for s in (-1, 1): fumee = 0; m.boite("PierreGrise", (s * (x + .02), .32, 1.0), (.12, .84, z1 - z0 + .1), .02); bourrelet(m, z0, z1, .74, s * (x + .06), .07, 2.0 + s, "z")
    m.boite("BoisMiel", (0, y + .95, z0 - .03), (.9, .9, .05), .01); m.boite("VitreSoir", (0, y + .95, z0 - .06), (.72, .72, .02), 0); [m.boite("BoisVieux", (0, y + .95, z0 - .075), d, .004) for d in ((.74, .05, .03), (.05, .74, .03))]
    # Madriers croisés aux angles, bandeau de l'étage, volets
    for s in (-1, 1):
        for zz in (z0, z1):
            for i in range(20): m.boite("BoisVieux", (s * (x + .02), .16 + i * .3, zz + (.05 if zz < 0 else -.05)), (.3 if i % 2 else .16, .24, .16 if i % 2 else .3), .03)
    m.boite("BoisVieux", (0, 3.28, z0 - .04), (2 * x - .1, .26, .1), .015); [m.boite("BoisMiel", (-x + .3 + i * .3, 3.28, z0 - .1), (.1, .1, .03), .01) for i in range(27)]
    for u, w, h0, h1 in ((-1.9, 1.7, 3.6, 5.1), (1.4, 1.5, 3.95, 5.1), (-1.75, 1.6, .95, 2.2)):
        for s in (-1, 1): m.boite("VoletCarmin", (u + s * (w / 2 + .22), (h0 + h1) / 2, z0 - .03), (.38, h1 - h0, .045), .008); [m.boite("BoisVieux", (u + s * (w / 2 + .22), q, z0 - .06), (.34, .07, .02), .004) for q in (h0 + .2, h1 - .2)]
        m.boite("BoisVieux", (u, h0 - .16, z0 - .14), (w, .2, .24), .015); surface(m, "Neige", lambda a, b, u=u, w=w, h0=h0: (u + (a - .5) * w * .96, h0 - .06 + .09 * (1 - abs(a * 2 - 1) ** 4) * (1 - abs(b * 2 - 1) ** 2), z0 - .25 + b * .22), 14, 6, 0, False, (0, 1, 0))
    b = balcon_vallee(m, 8.0, 3.0, z1 - .05, 2.1, graine=2.2); chaise_alpage(m, -3.1, 3.0, z1 + 1.05); chaise_alpage(m, -2.2, 3.0, z1 + 1.05); guirlande_ampoules(m, -3.9, 3.9, 5.75, b)
    fumee_cheminee(m, 3.7, 3.4, 5.6, haut + .5)
    # Bûches contre le mur est, luge à côté de la porte
    g = random.Random(3)
    for i in range(16):
        for j in range(8): m.cyl("Ecorce", (x + .33, .12 + j * .155, .1 + i * .165 + (j % 2) * .08), .074, .42 * g.uniform(.9, 1.05), "x", 12); m.cyl("BoisMiel", (x + .33 + .213, .12 + j * .155, .1 + i * .165 + (j % 2) * .08), .066, .012, "x", 12)
    bourrelet(m, .0, 2.8, 1.3, x + .33, .2, 5.0, "z")


def grand_chalet(m):
    """Grosse maison de maître : pierre en bas, crépi et colombages en haut, verrière sur deux étages, grand balcon et bain nordique."""
    x, z0, z1, y = 5.41, -2.12, 7.51, 7.28; haut = toit_neige(m, -x, x, z0, z1, y, 27, 1.1, 1.9, graine=2.7, epais=.3, arriere=2.3); colombage(m, -x + .1, x - .1, 3.2, y, z0)
    for s in (-1, 1):
        m.boite("PierreGrise", (s * (x + .04), 1.55, (z0 + z1) / 2), (.2, 3.3, z1 - z0 + .16), .02); bourrelet(m, z0, z1, 3.2, s * (x + .1), .08, 4.0 + s, "z")
        for i in range(6): zz = z0 + .2 + i * (z1 - z0 - .4) / 5; m.boite("BoisVieux", (s * (x + .02), 5.25, zz), (.1, 4.0, .2), .012)
        for i in range(5): a = z0 + .3 + i * (z1 - z0 - .4) / 5; c = a + (z1 - z0 - .4) / 5 - .2; tige_carree(m, "BoisVieux", (s * (x + .02), 3.4 if i % 2 else 7.0, a), (s * (x + .02), 7.0 if i % 2 else 3.4, c), .1, .16)
        m.boite("PierreGrise", (s * (x - .1), 1.65, z0 - .14), (.6, 3.4, .4), .03); bourrelet(m, s * (x - .1) - .3, s * (x - .1) + .3, 3.34, z0 - .14, .18, s)
    # Colombages de la façade, entre les ouvertures
    m.boite("BoisVieux", (0, 3.3, z0 - .05), (2 * x, .34, .14), .015); m.boite("BoisVieux", (0, 6.6, z0 - .03), (2 * x - .2, .2, .1), .01)
    for u in (-4.2, -.4, 1.45, 3.95): m.boite("BoisVieux", (u, 5.0, z0 - .03), (.18, 3.3, .1), .01)
    tige_carree(m, "BoisVieux", (-.3, 3.5, z0 - .02), (1.35, 6.5, z0 - .02), .08, .16); tige_carree(m, "BoisVieux", (-.3, 6.5, z0 - .02), (1.35, 3.5, z0 - .02), .08, .16)
    for s in (-1, 1): m.boite("VoletSapin", (2.7 + s * 1.13, 5.2, z0 - .1), (.24, 1.6, .05), .008)
    m.boite("VitreSoir", (0, y + 1.0, z0 - .06), (1.5, 1.0, .03), 0); [m.boite("BoisMiel", (d, y + 1.0, z0 - .085), (.07, 1.04, .05), .006) for d in (-.75, 0, .75)]; [m.boite("BoisMiel", (0, y + 1.0 + d, z0 - .085), (1.56, .07, .05), .006) for d in (-.5, .5)]
    b = balcon_vallee(m, 10.4, 3.4, z1 - .05, 2.6, garde="croix", graine=3.4, lame="BoisVieux"); bain_nordique(m, -2.9, 3.4, z1 + 1.2); guirlande_ampoules(m, -5.1, 5.1, 6.75, b, .36)
    fumee_cheminee(m, 4.85, 4.45, 6.9, haut + .6); fumee_cheminee(m, -3.0, 1.2, y + .2, haut + .3)
    for i in range(3): m.boite("PierreGrise", (-x - .5, .35 + i * .0, 1.0 + i * 1.3), (.7, .7, 1.1), .05); sapinet(m, -x - .5, .7, 1.0 + i * 1.3)


def sapinet(m, x, y, z):
    for k in range(4): m.cyl("VoletSapin", (x, y + .18 + k * .22, z), .3 - k * .065, .3, "y", 18, r2=.03)
    m.cyl("Neige", (x, y + 1.02, z), .06, .12, "y", 12, r2=.005)


def refuge(m):
    x, z0, z1, y = 6.41, -2.12, 8.71, 6.88; haut = toit_neige(m, -x, x, z0, z1, y, 22, .6, 1.5, "NoirMetal", "BoisVieux", .3, 6.1, arriere=2.2)
    b = balcon_vallee(m, 12.0, 3.3, z1 - .05, 2.4, "NoirMetal", "verre", 5.3, "BoisVieux"); [chaise_alpage(m, -3.2 + i * 1.0, 3.3, z1 + 1.15, 1, "NoirMetal", "BandeJaune") for i in range(2)]
    m.cyl("NoirMetal", (-4.6, 3.55, z1 + 1.1), .34, .5, "y", 40, r2=.4); m.cyl("Lanterne", (-4.6, 3.79, z1 + 1.1), .3, .04, "y", 32); [tige_ronde(m, "Ecorce", (-4.6 - .2 * math.cos(a), 3.8, z1 + 1.1 - .2 * math.sin(a)), (-4.6 + .05 * math.cos(a), 4.02, z1 + 1.1 + .05 * math.sin(a)), .035) for a in (0, 2.1, 4.2)]
    for s in (-1, 1):
        m.boite("PierreGrise", (s * (x + .04), 1.55, (z0 + z1) / 2), (.18, 3.3, z1 - z0 + .14), .02); bourrelet(m, z0, z1, 3.19, s * (x + .09), .09, 7.0 + s, "z"); m.boite("PierreGrise", (s * (x - .2), 1.6, z0 - .14), (.7, 3.3, .36), .03); bourrelet(m, s * (x - .2) - .34, s * (x - .2) + .34, 3.24, z0 - .14, .16, s)
        for i in range(4): z = .3 + i * 1.9; m.boite("NoirMetal", (s * (x + .1), 5.0, z), (.12, 3.6, .16), .01)
    # Panneaux solaires dégagés de la neige, antenne, cloche de brume, enseigne
    t = math.tan(math.radians(24))
    for i in range(3):
        z = 1.0 + i * 2.1; xx = -3.0; yy = haut - 3.0 * t + .52; a, b = 1.35, .95; dalle(m, "Nuit", (xx - a, yy - a * t, z - b), (xx - a, yy - a * t, z + b), (xx + a, yy + a * t, z + b), (xx + a, yy + a * t, z - b), .05)
        for k in range(1, 6): q = -a + k * 2 * a / 6; tige_carree(m, "Alu", (xx + q, yy + q * t + .03, z - b), (xx + q, yy + q * t + .03, z + b), .015)
    m.tuyau("NoirMetal", [(3.2, haut - 1.5, 5.6), (3.2, haut + 1.0, 5.6), (3.2, haut + 3.2, 5.6)], .045); [m.tuyau("Alu", [(3.2 - .5 + i * .08, haut + 1.6 + i * .3, 5.6), (3.2, haut + 1.6 + i * .3, 5.6), (3.2 + .5 - i * .08, haut + 1.6 + i * .3, 5.6)], .014) for i in range(5)]; m.cyl("FeuRouge", (3.2, haut + 3.26, 5.6), .05, .1, "y", 16)
    fumee_cheminee(m, 2.6, 2.2, y + .6, haut + .5); m.boite("BoisMiel", (0, 7.35, z0 - .05), (3.4, .6, .07), .02); m.texte("Puce", "REFUGE DES CIMES", (0, 7.35, z0 - .09), .3, "-z", .012)
    m.cyl("Cuivre", (0, haut - .35, z0 - .75), .17, .3, "y", 28, r2=.09); m.cyl("NoirMetal", (0, haut - .12, z0 - .75), .02, .2, "y", 10)


def observatoire(m):
    for etage, g in ((0, 3.1), (3.3, 7.7)):
        b = balcon_vallee(m, 12.6, etage, 9.26, 2.2, "BardageSombre", "verre", g, "BardageSombre"); m.boite("LedCyan", (0, etage - .2, b + .075), (12.5, .03, .01), 0)
        for i in range(2): chaise_alpage(m, -3.1 + i, etage, 10.3, 1, "Alu", "Nuit")
    x, z0, z1, y = 6.81, -2.12, 9.31, 6.88; zm = (z0 + z1) / 2; p = z1 - z0; m.boite("BardageSombre", (0, y + .02, zm), (2 * x + .1, .1, p + .1), .01)
    for s in (-1, 1): m.boite("BardageSombre", (s * x, y + .28, zm), (.18, .7, p + .18), .02); m.boite("BardageSombre", (0, y + .28, zm + s * p / 2), (2 * x + .18, .7, .18), .02); bourrelet(m, z0, z1, y + .62, s * x, .13, 3.0 + s, "z"); bourrelet(m, -x, x, y + .62, zm + s * p / 2, .13, 8.0 + s)
    surface(m, "Neige", lambda u, v: ((u * 2 - 1) * x, y + .1 + .22 * (.8 + .4 * bosse(u * 9, v * 8)), zm + (v * 2 - 1) * p / 2), 34, 26, 0, False, (0, 1, 0))
    # Coupole : tambour, calotte à nervures, trappe ouverte et télescope
    cx, cz, r, h = -1.6, zm + .4, 3.7, y + 1.15; m.cyl("PierreGrise", (cx, y + .55, cz), r + .1, 1.3, "y", 72); m.anneau("NoirMetal", (cx, h + .03, cz), r - .05, r + .2, .16, "y", 96); m.anneau("LedCyan", (cx, h - .12, cz), r + .1, r + .13, .05, "y", 96)
    fente = .62
    def calotte(u, v, rr=r):
        a = math.radians(-90) + u * 2 * math.pi; b = v * math.pi / 2; return cx + rr * math.cos(b) * math.cos(a), h + .1 + rr * math.sin(b), cz + rr * math.cos(b) * math.sin(a)
    bm = bmesh.new(); nu, nv = 120, 40; g = [[bm.verts.new(V(*calotte(i / nu, j / nv))) for i in range(nu)] for j in range(nv)]
    for j in range(nv - 1):
        for i in range(nu):
            q = [g[j][i], g[j][(i + 1) % nu], g[j + 1][(i + 1) % nu], g[j + 1][i]]; c = sum((w.co for w in q), Vector()) / 4
            if abs(c.x - cx) < fente and c.y < cz + .55 and c.z > h + .5: continue   # la trappe
            bm.faces.new(q)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.09); m._objet(bm, "CoqueDome")
    for i in range(16):
        a = math.radians(-90) + (i + .5) * 2 * math.pi / 16; m.tuyau("Alu", [(cx + (r + .02) * math.cos(b) * math.cos(a), h + .1 + (r + .02) * math.sin(b), cz + (r + .02) * math.cos(b) * math.sin(a)) for b in [k * math.pi / 2 / 10 for k in range(10)]], .022)
    for s in (-1, 1): m.tuyau("NoirMetal", [(cx + s * (fente + .06), h + .1 + (r + .06) * math.sin(b), cz - (r + .06) * math.cos(b)) for b in [.15 + k * 1.52 / 12 for k in range(13)]], .06); m.tuyau("Neige", [(cx + s * 1.6, h + .16 + r * math.sin(b) * .985, cz + .35 - r * math.cos(b) * .72) for b in [.95 + k * .5 / 6 for k in range(7)]], .16)
    a = math.radians(48); d = (0, math.sin(a), -math.cos(a)); at = lambda t, u=0: (cx, h + 1.0 + d[1] * t + d[2] * u * -1, cz + .5 + d[2] * t + d[1] * u); tige_ronde(m, "Blanc", at(-.8), at(3.1), .46); tige_ronde(m, "NoirMetal", at(3.1), at(3.24), .5); tige_ronde(m, "VitreDome", at(3.2), at(3.25), .42); tige_ronde(m, "Alu", at(.6), at(.85), .5); tige_ronde(m, "NoirMetal", at(-1.2, .0), at(-.8), .2); tige_ronde(m, "NoirMetal", at(-.4, .62), at(1.6, .62), .1); m.boite("NoirMetal", (cx, h + .4, cz + .6), (1.4, 1.3, .7), .06, 3)
    # Antenne satellite et groupe technique
    ax, az = 4.1, zm + 1.8; m.cyl("NoirMetal", (ax, y + .9, az), .12, 1.6, "y", 24)
    n = Vector((.45, .7, -.55)).normalized(); e1 = n.orthogonal().normalized(); e2 = n.cross(e1); o = Vector((ax, y + 2.0, az)); surface(m, "Blanc", lambda u, v: tuple(o + (e1 * math.cos(u * 2 * math.pi) + e2 * math.sin(u * 2 * math.pi)) * v * 1.25 + n * .42 * v * v), 48, 10, .03, True); tige_ronde(m, "Alu", tuple(o), tuple(o + n * .95), .03); tige_ronde(m, "NoirMetal", tuple(o + n * .9), tuple(o + n * 1.08), .09)
    m.boite("EnduitBlanc", (4.1, y + .75, zm - 2.6), (2.4, 1.1, 1.6), .04); surface(m, "Neige", lambda u, v: (4.1 + (u * 2 - 1) * 1.25, y + 1.29 + .18 * (1 - abs(u * 2 - 1) ** 5) * (1 - abs(v * 2 - 1) ** 5), zm - 2.6 + (v * 2 - 1) * .85), 16, 12, 0, False, (0, 1, 0))
    m.boite("BardageSombre", (0, y + .3, z0 - .14), (4.8, .66, .1), .02); m.texte("LedBlanche", "OBSERVATOIRE", (0, y + .29, z0 - .21), .4, relief=.02)


def tige_ronde(m, mat, a, b, r):
    a, b = V(*a), V(*b); d = b - a; bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=36, radius1=r, radius2=r, depth=d.length); bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) / 2) @ Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4(), verts=bm.verts); m._objet(bm, mat)


# ---------- Village ----------

def chalet(m, l=8.4, p=8.0, etages=2, bois="BoisChalet", volets="VoletSapin", graine=1, pente=29, garage=False):
    """Chalet de village, pignon vers -Z, centré : pierre en bas, bois en haut, balcon et neige."""
    pose = m.boite; m.boite = lambda mat, c, d, biseau=0, *a, **k: pose(mat, c, d, 0)
    g = random.Random(graine); x1, z1 = l / 2, p / 2; bas = 2.7; h = bas + 2.6 * (etages - 1) + .15; xp = -l * .3 if garage else 0
    xs = [x for x in (-l * .3, 0, l * .3) if x != xp and not (garage and x > 0)]; w0 = [(x, .95, 1.1, 1.25) for x in xs]; trous = w0 + [(xp, .12, .95, 2.12)] + ([(l * .22, 0, 2.6, 2.2)] if garage else [])
    mur(m, "PierreGrise", (0, 0, -z1), l, bas, trous)
    for x, y, w, k in w0: fenetre(m, (x, y + k / 2, -z1), w, k, volets=volets, soir=g.random() < .6, bois="BoisMiel")
    porte(m, (xp, .12, -z1)); applique(m, (xp + .78, 2.0, -z1))
    if garage: [m.boite("BoisMiel", (l * .22, .16 + i * .32, -z1 + .1), (2.6, .31, .05)) for i in range(7)]
    mur(m, "PierreGrise", (0, 0, z1), l, bas, [(x, .95, 1.1, 1.25) for x in (-l * .25, l * .25)], sens=1); [fenetre(m, (x, .95 + .625, z1), 1.1, 1.25, sens=1, soir=g.random() < .5, bois="BoisMiel") for x in (-l * .25, l * .25)]
    for s in (-1, 1): mur(m, "PierreGrise", (s * x1, 0, 0), p - .4, bas, [(.8, .95, 1.0, 1.2)], "x", s); fenetre(m, (s * x1, 1.55, .8), 1.0, 1.2, "x", s, soir=g.random() < .5, bois="BoisMiel")
    for e in range(1, etages):
        y = bas + 2.6 * (e - 1); hh = h - y if e == etages - 1 else 2.6; wins = [(x, .25 if abs(x) < .1 else .85, 1.0, 2.0 if abs(x) < .1 else 1.25) for x in (-l * .3, 0, l * .3)]; q = .06
        mur(m, bois, (0, y, -z1 - q), l + 2 * q, hh, wins); [fenetre(m, (x, y + b + k / 2, -z1 - q), w, k, volets=volets if abs(x) > .1 else None, soir=g.random() < .6, bois="BoisMiel", appui=False) for x, b, w, k in wins]
        dos = [(x, .85, 1.0, 1.25) for x in (-l * .25, l * .25)]; mur(m, bois, (0, y, z1 + q), l + 2 * q, hh, dos, sens=1); [fenetre(m, (x, y + b + k / 2, z1 + q), w, k, sens=1, volets=volets, soir=g.random() < .5, bois="BoisMiel") for x, b, w, k in dos]
        for s in (-1, 1): mur(m, bois, (s * (x1 + q), y, 0), p - .28, hh, [(-.6, .85, 1.0, 1.25)], "x", s); fenetre(m, (s * (x1 + q), y + .85 + .625, -.6), 1.0, 1.25, "x", s, soir=g.random() < .5, bois="BoisMiel")
        balcon(m, -l * .46, l * .46, y + .1, -z1 - q, 1.0, graine=graine + e)
    haut = toit_neige(m, -x1 - .06, x1 + .06, -z1 - .06, z1 + .06, h, pente, .95, 1.35, "BoisVieux", bois, .3, graine * 1.7)
    t = math.tan(math.radians(pente)); k = min(1.0, (haut - h) * .45); m.boite("VitreSoir", (0, h + k * .8, -z1 - .08), (1.0, k, .03)); [m.boite("BoisMiel", (0, h + k * .8, -z1 - .1), d) for d in ((1.05, .06, .04), (.06, k, .04))]
    fumee_cheminee(m, x1 * .5, z1 * .4, h, haut + .55)


def eglise(m):
    """Église du village : nef de pierre, clocher élancé."""
    pose = m.boite; m.boite = lambda mat, c, d, biseau=0, *a, **k: pose(mat, c, d, 0)
    l, p, h = 7.0, 13.0, 5.2; z0, z1 = -3.0, 10.0; arcs = [(-3.6 + 2.4 * i, 1.6, .9, 2.4) for i in range(4)]
    for s in (-1, 1):
        mur(m, "EnduitCreme", (s * l / 2, 0, 3.5), p, h, arcs, "x", s); [fenetre(m, (s * l / 2, 2.8, 3.5 + a[0]), .9, 2.4, "x", s, soir=True, bois="Fonte") for a in arcs]
        for i in range(5): m.boite("PierreGrise", (s * (l / 2 + .25), 1.8, -1.4 + i * 2.4), (.5, 3.6, .5)); bourrelet(m, s * (l / 2 + .25) - .28, s * (l / 2 + .25) + .28, 3.6, -1.4 + i * 2.4, .27, i)
    mur(m, "EnduitCreme", (0, 0, z1), l, h, (), sens=1); mur(m, "EnduitCreme", (0, 0, z0), l, h); toit_neige(m, -l / 2, l / 2, z0, z1, h, 44, .5, .3, "BoisVieux", "EnduitCreme", .22, 3.3)
    # Clocher
    c, zc, H = 1.75, z0 - 1.2, 11.0; m.boite("PierreGrise", (0, .6, zc), (2 * c + .3, 1.2, 2 * c + .3)); mur(m, "EnduitCreme", (0, 0, zc - c), 2 * c, H, ((0, 0, 1.5, 2.8), (0, 5.2, .6, 1.4), (0, 8.4, 1.1, 1.7)))
    for s in (-1, 1): mur(m, "EnduitCreme", (s * c, 0, zc), 2 * c - .4, H, ((0, 5.2, .6, 1.4), (0, 8.4, 1.1, 1.7)), "x", s)
    mur(m, "EnduitCreme", (0, 0, zc + c), 2 * c, H, ((0, 8.4, 1.1, 1.7),), sens=1); porte(m, (0, 0, zc - c), 1.5, 2.8, vitree=False); m.boite("Puce", (0, 9.2, zc), (2.6, 1.8, 2.6)); m.cyl("Cuivre", (0, 9.2, zc - 1.0), .5, .8, "y", 28, r2=.25)
    for s in (-1, 1):   # horloge
        m.cyl("Blanc", (0, 7.4, zc - c - .02), .62, .06, "z", 48); m.anneau("Fonte", (0, 7.4, zc - c - .04), .6, .68, .08, "z", 48); [m.boite("Fonte", (math.sin(i * math.pi / 6) * .5, 7.4 + math.cos(i * math.pi / 6) * .5, zc - c - .06), (.05, .05, .02)) for i in range(12)]; m.boite("Fonte", (0, 7.6, zc - c - .07), (.05, .42, .02)); m.boite("Fonte", (.15, 7.4, zc - c - .07), (.32, .05, .02)); break
    m.boite("PierreGrise", (0, H, zc), (2 * c + .4, .25, 2 * c + .4)); bm = bmesh.new(); base = [bm.verts.new(V(x, H + .1, zc + z)) for x, z in ((-c - .25, -c - .25), (c + .25, -c - .25), (c + .25, c + .25), (-c - .25, c + .25))]; cime = bm.verts.new(V(0, H + 7.2, zc)); [bm.faces.new((base[i], base[(i + 1) % 4], cime)) for i in range(4)]; m._objet(bm, "Ardoise", lisse=False)
    for a, b in ((-1, 0), (1, 0), (0, -1), (0, 1)):   # neige accrochée au bas de la flèche
        surface(m, "Neige", lambda u, v, a=a, b=b: (lambda k, w: ((a * (c + .3) if a else (u * 2 - 1) * (c + .28)) * k, H + .12 + 2.9 * v * (.8 + .2 * bosse(u * 6, a + b * 3)) + .13 * (1 - v), zc + (b * (c + .3) if b else (u * 2 - 1) * (c + .28)) * k))(1 - 2.9 * v * (.8 + .2 * bosse(u * 6, a + b * 3)) / 7.1, 0), 18, 8, .06)
    m.tuyau("Alu", [(0, H + 7.1, zc), (0, H + 7.7, zc), (0, H + 8.3, zc)], .04); m.boite("Alu", (0, H + 7.95, zc), (.5, .06, .06))
    [m.boite("PierreGrise", (0, .1 - .08 * i, zc - c - .35 - .3 * i), (2.4 + .3 * i, .16, .4)) for i in range(2)]


def fontaine(m):
    """Fontaine gelée de la place."""
    m.cyl("PierreGrise", (0, .1, 0), 2.3, .2, "y", 64, biseau=.04); m.anneau("PierreGrise", (0, .5, 0), 1.65, 2.0, .7, "y", 64); m.cyl("Glace", (0, .66, 0), 1.66, .06, "y", 64); m.cyl("PierreGrise", (0, 1.1, 0), .24, 1.5, "y", 28, r2=.18); m.cyl("PierreGrise", (0, 1.85, 0), .3, .16, "y", 48, r2=.95); m.cyl("Glace", (0, 1.95, 0), .86, .05, "y", 48); m.cyl("PierreGrise", (0, 2.2, 0), .12, .5, "y", 24, r2=.08); surface(m, "Neige", lambda u, v: (.2 * math.cos(u * 2 * math.pi) * math.sin(v * math.pi), 2.5 - .16 * math.cos(v * math.pi), .2 * math.sin(u * 2 * math.pi) * math.sin(v * math.pi)), 20, 10, 0, True)
    surface(m, "Neige", lambda u, v: ((1.82 + .2 * math.cos(math.pi * v)) * math.cos(u * 2 * math.pi), .84 + .13 * math.sin(math.pi * v) * (.8 + .5 * bosse(u * 12, 1)), (1.82 + .2 * math.cos(math.pi * v)) * math.sin(u * 2 * math.pi)), 72, 6, 0, True, (0, 1, 0)); g = random.Random(4)
    for i in range(46): a = i * 2 * math.pi / 46; hh = g.uniform(.15, .75); m.cyl("Glace", (.93 * math.cos(a), 1.9 - hh / 2, .93 * math.sin(a)), .006, hh, "y", 8, r2=.035)


def commerce(m, l=12.0, h=4.1):
    """Avancée de bois et de neige posée sur un magasin de la ville pour l'habiller à la montagne : façade vers -Z, au ras de z = 0."""
    x = l / 2; toit_neige(m, -x, x, .1, 8.4, h, 24, .7, 1.4, "BoisVieux", "BoisChalet", .3, 9.0)


def echoppe(m, toile="ToileRouille", etal="pain", graine=1):
    """Échoppe du marché d'hiver : comptoir vers -Z, toit en pente sous la neige, ampoules et marchandises."""
    g = random.Random(graine); l, p, h = 3.0, 1.9, 2.35
    for x in (-1, 1):
        for z in (-1, 1): m.boite("BoisVieux", (x * (l / 2 - .06), h / 2, z * (p / 2 - .06)), (.11, h, .11), .012)
        m.boite("BoisChalet", (x * (l / 2 - .06), .52, 0), (.05, 1.0, p - .2), .006); m.boite("BoisChalet", (x * (l / 2 - .06), 1.75, .35), (.04, 1.0, p - .9), .006)
    m.boite("BoisChalet", (0, h / 2, p / 2 - .06), (l - .2, h - .1, .05), .006)
    for i in range(8): m.boite("BoisMiel", (-l / 2 + .2 + i * (l - .4) / 7, .5, -p / 2 + .08), ((l - .4) / 7 - .02, .94, .05), .008)
    m.boite("BoisMiel", (0, 1.0, -p / 2 + .2), (l + .1, .07, .62), .014); m.boite("BoisVieux", (0, 1.62, p / 2 - .24), (l - .3, .045, .3), .006); m.boite("BoisVieux", (0, 1.16, p / 2 - .24), (l - .3, .045, .3), .006)
    # Toit : une seule pente, plus haute devant
    a, b = (-l / 2 - .28, h - .12, p / 2 + .22), (l / 2 + .28, h - .12, p / 2 + .22); c, d = (l / 2 + .28, h + .42, -p / 2 - .5), (-l / 2 - .28, h + .42, -p / 2 - .5)
    dalle(m, "BoisVieux", a, b, c, d, .07); manteau(m, [tuple(Vector(q) + Vector((0, .05, 0))) for q in (a, b, c, d)], .2, 20, 12, graine); bourrelet(m, -l / 2 - .24, l / 2 + .24, h + .44, -p / 2 - .42, .19, graine); glacons(m, -l / 2 - .2, l / 2 + .2, h + .36, -p / 2 - .48, 12, graine)
    # Lambrequin de toile et guirlande d'ampoules
    n = 10; w = (l + .5) / n
    for i in range(n): x = -l / 2 - .25 + w * (i + .5); m.boite(toile if i % 2 == 0 else "ToileBlanche", (x, h + .2, -p / 2 - .44), (w - .005, .3, .015), .004); m.cyl(toile if i % 2 == 0 else "ToileBlanche", (x, h + .05, -p / 2 - .44), w / 2 - .003, .015, "z", 20)
    for i in range(9): x = -l / 2 + .15 + i * (l - .3) / 8; m.cyl("LedAmbre", (x, h - .1 - .06 * math.sin(math.pi * (i % 4) / 4), -p / 2 - .1), .03, .06, "y", 12, r2=.014)
    def rond(mat, x, y, z, r, k=1.0): surface(m, mat, lambda u, v: (x + r * k * math.cos(u * 2 * math.pi) * math.sin(v * math.pi), y - r * .72 * math.cos(v * math.pi), z + r * math.sin(u * 2 * math.pi) * math.sin(v * math.pi)), 14, 8, 0, True)
    y0 = 1.035
    for i in range(4):
        x = -l / 2 + .42 + i * .72; m.boite("BoisClair", (x, y0 + .05, -p / 2 + .2), (.6, .1, .44), .01)
        for k in range(7):
            u, v = g.uniform(-.2, .2), g.uniform(-.13, .13)
            if etal == "pain": rond(("Meleze", "BoisMiel", "Cafe")[k % 3], x + u, y0 + .13 + .05 * (k > 4), -p / 2 + .2 + v, .085, 1.5)
            elif etal == "pots": m.cyl(("VoletCarmin", "Or", "VoletSapin", "Violet")[(i + k) % 4], (x + u, y0 + .16, -p / 2 + .2 + v), .05, .12, "y", 18, biseau=.008); m.cyl("Alu", (x + u, y0 + .23, -p / 2 + .2 + v), .052, .025, "y", 18)
            else: rond(("VoletCarmin", "Or", "VoletSapin", "Givre")[(i + k) % 4], x + u, y0 + .15, -p / 2 + .2 + v, .075, 1.0)
    for etage in (1.18, 1.64):
        for i in range(9):
            x = -l / 2 + .35 + i * (l - .7) / 8; hh = g.uniform(.13, .24); m.cyl(g.choice(("Ceramique", "Cuivre", "VoletCarmin", "Or", "VoletSapin")), (x, etage + hh / 2, p / 2 - .24), g.uniform(.05, .08), hh, "y", 18, biseau=.012)


def guirlande(m, l=10.0, fleche=.9):
    """Fil d'ampoules tendu entre deux réverbères, le long de X, accroché à y = 0."""
    f = lambda x: -fleche * (1 - (2 * x / l) ** 2); m.tuyau("Noir", [(x, f(x), 0) for x in (-l / 2 + l * i / 14 for i in range(15))], .008)
    for i in range(19): x = -l / 2 + l * (i + .5) / 19; m.cyl("NoirMetal", (x, f(x) - .03, 0), .016, .05, "y", 10); m.cyl("LedAmbre", (x, f(x) - .1, 0), .036, .09, "y", 12, r2=.02)


# ---------- Bord de route ----------

def moellon(m, x, y, z, w, h, p, g):
    """Une pierre taillée à la main : bloc arrondi, un peu de travers."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True); s = g.uniform(0, 90)
    for v in bm.verts:
        q = v.co.copy(); rond = 1 - .16 * (q.x * q.x + q.y * q.y + q.z * q.z - .25) / .5; k = 1 + .13 * noise.noise(q * 2.3 + Vector((s, s * .7, 0)))
        v.co = Vector((q.x * w * rond * k, q.y * p * rond * k, q.z * h * rond * k))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(V(x, y, z)) @ Matrix.Rotation(g.uniform(-.05, .05), 4, "Z") @ Matrix.Rotation(g.uniform(-.05, .05), 4, "Y"), verts=bm.verts); m._objet(bm, "PierreGrise")


def muret(m, l=2.4, h=.72, p=.46, graine=5):
    """Muret de pierres sèches coiffé de neige, le long de X, fermé aux deux bouts."""
    g = random.Random(graine); y = -.12; rangs = 4; hr = (h + .12) / rangs
    m.boite("PierreGrise", (0, (h - .16) / 2, 0), (l - .22, h - .06, p - .2), .02)
    for r in range(rangs):
        for s in (-1, 1):
            x = -l / 2
            while x < l / 2 - .01:
                w = g.uniform(.24, .46); w = l / 2 - x if l / 2 - x - w < .2 else w; moellon(m, x + w / 2, y + hr / 2, s * p * .27, w * 1.06, hr * 1.1, p * .5, g); x += w
        y += hr
    def f(u, v):
        a = 2 * math.pi * u; k = 1 + .05 * math.sin(a * 5 + graine); dx, dz = math.cos(a), math.sin(a); e = max(abs(dx), abs(dz)) ** .75; r = 1 - v
        x, z = dx / e * (l / 2 + .02) * r * k, dz / e * (p / 2 + .03) * r * k; bord = min(1, (1 - r) * 5) ** .5
        return x, h - .05 + bord * (.17 + .05 * bosse(x * 2 + graine, z * 2)), z
    surface(m, "Neige", f, 72, 14, 0, True, (0, 1, 0))


def barrage(m, l=2.9):
    """Barrière de route fermée : lisses rayées, pieds lestés et feux orange."""
    for s in (-1, 1):
        x = s * (l / 2 - .28); m.boite("NoirMetal", (x, .62, 0), (.06, 1.24, .06), .006); m.boite("Puce", (x, .07, 0), (.24, .14, .74), .03, 3); m.cyl("NoirMetal", (x, 1.27, 0), .05, .05, "y", 20); m.cyl("LedAmbre", (x, 1.36, 0), .075, .15, "y", 24, r2=.06, biseau=.012)
        surface(m, "Neige", lambda u, v, x=x: (x + (.15 * math.cos(u * 2 * math.pi)) * (1 - v), .13 + .07 * min(1, v * 3) ** .5, .4 * math.sin(u * 2 * math.pi) * (1 - v)), 18, 6, 0, True, (0, 1, 0))
    for y in (.5, 1.0):
        n = 9
        for i in range(n): m.boite("Corail" if i % 2 == 0 else "Blanc", (-l / 2 + (i + .5) * l / n, y, -.045), (l / n + .001, .22, .03), 0)
        m.boite("NoirMetal", (0, y, -.026), (l + .02, .24, .012), .004); bourrelet(m, -l / 2, l / 2, y + .11, -.04, .05, y)


def glissiere(m, l=4.0):
    """Glissière de bois sur poteaux d'acier, coiffée de neige, le long de X."""
    for s in (-1, 1): m.boite("NoirMetal", (s * l / 4, .32, .1), (.1, .9, .08), .008)
    m.cyl("BoisChalet", (0, .62, 0), .11, l, "x", 18); m.boite("NoirMetal", (0, .62, .07), (l, .08, .02), 0); m.boite("Corail", (0, .62, -.105), (.12, .06, .012), .004); bourrelet(m, -l / 2, l / 2, .7, .0, .09, 2.0)


def jalon(m): m.cyl("Corail", (0, .9, 0), .028, 1.8, "y", 14); [m.cyl("Blanc", (0, y, 0), .029, .16, "y", 14) for y in (1.1, 1.5)]; m.cyl("Puce", (0, 1.8, 0), .03, .06, "y", 14)


def lanterne(m):
    """Réverbère de village en fonte, avec sa coiffe de neige."""
    m.cyl("Fonte", (0, .1, 0), .17, .22, "y", 28, r2=.12, biseau=.02); m.cyl("Fonte", (0, 1.75, 0), .055, 3.2, "y", 24, r2=.04); [m.anneau("Fonte", (0, y, 0), .03, .085, .05, "y", 24) for y in (.9, 3.1)]; m.tuyau("Fonte", [(-.42, 3.05, 0), (0, 3.2, 0), (.42, 3.05, 0)], .018)
    for s in (0,):
        m.cyl("Fonte", (0, 3.36, 0), .1, .06, "y", 4, r2=.15); m.cyl("Lanterne", (0, 3.62, 0), .13, .46, "y", 4, r2=.18); m.cyl("Fonte", (0, 3.92, 0), .25, .16, "y", 4, r2=.05); [m.boite("Fonte", (a * .165, 3.62, b * .165), (.02, .48, .02), 0) for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0))]
    surface(m, "Neige", lambda u, v: (.27 * (1 - v ** 2) * math.cos(u * 2 * math.pi), 3.9 + .2 * v, .27 * (1 - v ** 2) * math.sin(u * 2 * math.pi)), 20, 8, 0, True, (0, 1, 0))


def rocher_neige(m, t=2.4, graine=2):
    rocher(m, t, graine); a = m.formes[-1].data; bm = bmesh.new(); bm.from_mesh(a); bm.normal_update(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if sum(v.normal.z for v in f.verts) < 1.75], context="FACES")
    for v in bm.verts: v.co.z += .02 if v.is_boundary else .11 * t / 2.4
    m._objet(bm, "Neige")


def bonhomme(m):
    for y, r in ((.42, .5), (1.12, .36), (1.62, .24)): surface(m, "Neige", lambda u, v, y=y, r=r: (r * math.cos(u * 2 * math.pi) * math.sin(v * math.pi) * (1 + .04 * bosse(u * 8, v * 8)), y - r * .94 * math.cos(v * math.pi), r * math.sin(u * 2 * math.pi) * math.sin(v * math.pi)), 32, 20, 0, True)
    for s in (-1, 1): m.cyl("Puce", (s * .08, 1.69, -.22), .024, .03, "z", 14); X.tige(m, "Ecorce", [V(s * .3, 1.2, 0), V(s * .6, 1.42, -.05), V(s * .85, 1.7, -.02)], .022, .01, 7)
    m.cyl("BandeJaune", (0, 1.61, -.33), .004, .24, "z", 14, r2=.035); [m.cyl("Puce", (0, y, -.35 - .01 * k), .024, .03, "z", 14) for k, y in enumerate((1.25, 1.08, .92))]; m.anneau("Corail", (0, 1.4, 0), .17, .29, .12, "y", 36); m.boite("Corail", (.15, 1.22, -.3), (.12, .36, .05), .02, 3); m.cyl("Puce", (0, 1.83, 0), .32, .03, "y", 36); m.cyl("Puce", (0, 1.99, 0), .2, .3, "y", 36); m.anneau("Corail", (0, 1.88, 0), .2, .207, .06, "y", 36)


def pont(m, l=9.0, w=9.0):
    """Tablier de pierre sur le torrent : la route passe dessus, selon Z."""
    for s in (-1, 1):
        x = s * w / 2; m.boite("PierreGrise", (x, .25, 0), (.5, 1.3, l), .03); bourrelet(m, -l / 2, l / 2, .88, x, .27, s * 3.0, "z"); [m.boite("PierreGrise", (x, .45, z), (.75, 1.7, .75), .04) for z in (-l / 2, l / 2)]
    bm = bmesh.new(); n = 20; r = l * .42
    for x0, x1 in ((-w / 2, w / 2),):
        pts = [(r * math.cos(math.pi * i / n), -3.4 + r * .72 * math.sin(math.pi * i / n)) for i in range(n + 1)]; g = [[bm.verts.new(V(x, y, z)) for z, y in pts] for x in (x0, x1)]; h = [[bm.verts.new(V(x, -.35, z)) for z, _ in pts] for x in (x0, x1)]
        for i in range(n): bm.faces.new((g[0][i], g[0][i + 1], g[1][i + 1], g[1][i])); [bm.faces.new((g[k][i], g[k][i + 1], h[k][i + 1], h[k][i])) for k in (0, 1)]
    m._objet(bm, "PierreGrise", lisse=False); [m.boite("PierreGrise", (0, -1.9, s * (l / 2 + .1)), (w, 3.2, 1.0), 0) for s in (-1, 1)]


def panneau_village(m, texte="VALCIME"):
    for s in (-1, 1): m.boite("BoisVieux", (s * 1.15, .95, 0), (.14, 2.1, .14), .01)
    m.boite("BoisMiel", (0, 1.55, 0), (2.7, .62, .09), .03); m.texte("Puce", texte, (0, 1.55, -.05), .4, "-z", .012); bourrelet(m, -1.35, 1.35, 1.86, 0, .1, 4.0)



def panneau_tunnel(m, texte, neige=False):
    """Panneau routier bleu, avant un tunnel : le nom de la région, et le passage dessiné."""
    for s in (-1, 1): m.cyl("Alu", (s * 1.05, 1.16, .06), .045, 2.4, "y", 20); m.cyl("Fonte", (s * 1.05, .04, .06), .11, .08, "y", 24, biseau=.01)
    m.boite("Etiquette", (0, 1.95, 0), (2.7, 1.0, .05), .024, 3); m.boite("Bleu", (0, 1.95, -.012), (2.6, .9, .05), .02, 3)
    m.texte("Etiquette", texte, (.36, 1.95, -.04), .27, "-z", .004)
    n = 72; r, x, y = .25, -.93, 1.83   # la voûte et sa route
    for i in range(n):
        a = math.pi * (i + .5) / n; m.boite("Etiquette", (x + math.cos(a) * r, y + math.sin(a) * r * 1.15, -.04), (.05, .05, .012), .001)
    for s in (-1, 1): m.boite("Etiquette", (x + s * r, y - .09, -.04), (.05, .2, .012), .004); m.boite("Etiquette", (x + s * .05, y - .08, -.04), (.028, .17, .012), .003)
    if neige: bourrelet(m, -1.35, 1.35, 2.44, 0, .09, 2.0)


def telescope(m):
    """Longue-vue du belvédère."""
    m.cyl("Fonte", (0, .05, 0), .2, .1, "y", 32, biseau=.02); m.cyl("Fonte", (0, .6, 0), .05, 1.1, "y", 24); m.boite("Fonte", (0, 1.2, 0), (.12, .14, .12), .02, 3); tige_ronde(m, "Alu", (0, 1.24, .34), (0, 1.36, -.42), .085); tige_ronde(m, "Puce", (0, 1.232, .4), (0, 1.24, .34), .06); tige_ronde(m, "Puce", (0, 1.36, -.42), (0, 1.375, -.52), .1)


OBJETS = {
    "rue-toit-petit-chalet": (petit_chalet, F()), "rue-toit-grand-chalet": (grand_chalet, F()), "rue-toit-refuge": (refuge, F()), "rue-toit-observatoire": (observatoire, F()),
    "rue-chalet-1": (chalet, F()), "rue-chalet-2": (chalet, F(l=9.4, p=8.6, bois="BoisVieux", volets="VoletCarmin", graine=5, garage=True)), "rue-chalet-3": (chalet, F(l=7.6, p=7.4, bois="BoisMiel", volets="VoletSapin", graine=9, pente=34)), "rue-chalet-4": (chalet, F(l=10.4, p=9.2, etages=3, volets="VoletCarmin", graine=12, pente=26)), "rue-chalet-5": (chalet, F(l=8.0, p=7.6, bois="BoisVieux", volets="VoletSapin", graine=17, pente=32)),
    "rue-eglise": (eglise, F()), "rue-fontaine": (fontaine, F()), "rue-commerce": (commerce, F()),
    "rue-echoppe-1": (echoppe, F()), "rue-echoppe-2": (echoppe, F(toile="VoletSapin", etal="pots", graine=4)), "rue-echoppe-3": (echoppe, F(toile="VoletCarmin", etal="boules", graine=7)), "rue-guirlande": (guirlande, F()),
    "rue-muret-1": (muret, F()), "rue-muret-2": (muret, F(graine=11)), "rue-barrage": (barrage, F()), "rue-glissiere": (glissiere, F()), "rue-jalon": (jalon, F()), "rue-lanterne": (lanterne, F()), "rue-bonhomme": (bonhomme, F()), "rue-pont": (pont, F()), "rue-panneau-village": (panneau_village, F()), "rue-longue-vue": (telescope, F()), "rue-panneau-ville": (panneau_tunnel, F(texte="LA VILLE", neige=True)), "rue-panneau-montagne": (panneau_tunnel, F(texte="LA MONTAGNE")),
    "rue-rocher-neige-1": (rocher_neige, F()), "rue-rocher-neige-2": (rocher_neige, F(t=4.2, graine=6)),
}


def sapin_neige(m, **k):
    vrai = X.cartes; X.cartes = lambda mm, mat, liste: vrai(mm, "PlanteSapinNeige", liste)
    try: sapin(m, **k)
    finally: X.cartes = vrai


OBJETS.update({"rue-sapin-neige-1": (sapin_neige, F()), "rue-sapin-neige-2": (sapin_neige, F(hauteur=11.5, largeur=2.4, graine=5, couronnes=25)), "rue-sapin-neige-3": (sapin_neige, F(hauteur=6.4, largeur=1.7, graine=9, couronnes=16))})
C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (.6, -1.0, .42) for f, _ in OBJETS.values()}); C.VUES[observatoire] = (.5, -1, .5)


def textures():
    """Blanchit le dessus des rameaux, puis photographie deux sapins enneigés pour la forêt lointaine."""
    import tempfile
    from PIL import Image, ImageChops, ImageFilter
    import forets, matieres
    im = Image.open(matieres.SORTIE / "Plante_Sapin.png").convert("RGBA")
    l = im.convert("L").filter(ImageFilter.GaussianBlur(1.2)); grain = Image.effect_noise((im.width // 24, im.height // 24), 120).resize(im.size, Image.BICUBIC)
    masque = ImageChops.add(l.point(lambda v: int(min(255, max(0, (v - 20) * 4.2)))), grain.point(lambda v: int((v - 128) * .9 + 128)), 1, -84); masque = masque.point(lambda v: min(238, max(0, v)))
    neige = Image.new("RGB", im.size, (232, 240, 250)); a = im.getchannel("A"); sortie = Image.composite(neige, im.convert("RGB").point(lambda v: int(v * .82)), masque).convert("RGBA"); sortie.putalpha(a); matieres._finir(sortie, "SapinNeige", im.size)
    foret()


def foret():
    import tempfile
    from PIL import Image
    import forets, matieres
    with tempfile.TemporaryDirectory() as d:
        planche = Image.new("RGBA", (1024, 1024))
        for i, (nom, haut) in enumerate((("rue-sapin-neige-2", 12.0), ("rue-sapin-neige-1", 9.4))): f = Path(d) / f"{i}.png"; forets.vue(nom, haut, f); planche.paste(Image.open(f), (i * 512, 0))
    # De loin, une ombre sous la neige est bleutée, jamais noire.
    planche = Image.merge("RGBA", [c.point(lambda v, b=b: int(min(255, b + v * 1.3 * (1 - b / 255)))) for c, b in zip(planche.split()[:3], (66, 82, 88))] + [planche.getchannel("A")])
    a = planche.getchannel("A").point(lambda v: 255 if v > 90 else 0); planche.putalpha(a); matieres._finir(planche, "ForetNeige", (1024, 1024))


if __name__ == "__main__":
    if sys.argv[1] == "textures": textures()
    elif sys.argv[1] == "foret": foret()
    elif sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
