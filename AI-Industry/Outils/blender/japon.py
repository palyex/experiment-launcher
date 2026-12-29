"""Le Japon, fabriqué avec Blender : toits recourbés, torii, pagode, cerisiers, boutiques, gare et train.

    python japon.py modeles [identifiant...]       -> Assets/AIIndustry/Art/Composants/rue-*.fbx et materiaux.json
"""
import math, random, sys
import bpy
from mathutils import Matrix, Vector
import composants as C
import tropiques  # matières de bois et de verre
from bateaux import surface
from exterieur import V

F = dict
C.MATERIAUX.update({"TuileNuit": ((58, 66, 82), .1, .45, 0), "TuileVerte": ((52, 98, 88), .1, .45, 0), "TuileFaite": ((40, 46, 60), .1, .5, 0), "LaqueRouge": ((190, 44, 32), 0, .35, 0), "BoisSombre": ((74, 48, 34), 0, .7, 0), "BoisHinoki": ((206, 164, 112), 0, .6, 0),
                    "PapierShoji": ((250, 240, 214), 0, .8, .55), "PlatreBlanc": ((242, 238, 228), 0, .9, 0), "OrTemple": ((222, 172, 70), .8, .3, 0), "PierreGrise": ((146, 148, 146), 0, .92, 0), "MousseVerte": ((104, 132, 66), 0, .95, 0), "LanterneRouge": ((236, 66, 40), 0, .6, 2.2),
                    "LanternePapier": ((255, 222, 160), 0, .7, 2.4), "NorenIndigo": ((34, 54, 112), 0, .9, 0), "NorenRouge": ((186, 40, 44), 0, .9, 0), "NorenVert": ((44, 104, 78), 0, .9, 0), "PetaleRose": ((250, 186, 206), 0, .85, 0), "PetaleClair": ((254, 222, 232), 0, .85, 0),
                    "TrainVert": ((28, 122, 104), .1, .25, 0), "TrainCreme": ((246, 240, 222), .1, .25, 0), "NeonRose": ((255, 70, 150), 0, .4, 4), "NeonBleu": ((60, 190, 255), 0, .4, 4), "BoisTorii": ((206, 62, 36), 0, .5, 0), "VerreTour": ((70, 104, 128), .3, .08, 0), "FenetreTour": ((255, 218, 150), 0, .3, 1.6), "GravierBlanc": ((226, 222, 212), 0, .95, 0), "BambouVert": ((112, 152, 66), 0, .5, 0)})
C.IMAGES.update({"BoisSombre": ("Ext_Planches.jpg", .8), "BoisHinoki": ("Ext_Planches.jpg", .8), "PierreGrise": ("Ext_Corail.jpg", .6), "PlatreBlanc": ("Ext_Enduit.jpg", .4)})


# ---------- Toits ----------

def toit(m, x0, x1, z0, z1, y, h, debord=1.0, releve=.5, faite=.45, mat="TuileNuit", onde=.3):
    """Toit à quatre pans, tuiles rondes, pentes creusées et coins relevés. faite : part de la largeur que garde le faîtage. Bas des pans à la hauteur y."""
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; a, b = (x1 - x0) / 2 + debord, (z1 - z0) / 2 + debord; f = max(.02, min(a - b * .5, a * faite) if a > b else a * faite * .3)
    def point(s, d, face):
        """s : -1 à 1 le long de l'égout ; d : 0 à l'égout, 1 au faîtage."""
        l, p = (a, b) if face % 2 == 0 else (b, a); long = l + ((f if face % 2 == 0 else .02) - l) * d; prof = p + ((.02 if face % 2 == 0 else f) - p) * d
        haut = y + h * (.5 * d + .5 * d * d) + releve * abs(s) ** 5 * (1 - d) ** 2; u, w = s * long, -prof
        return {0: (cx + u, haut, cz + w), 1: (cx - w, haut, cz + u), 2: (cx - u, haut, cz - w), 3: (cx + w, haut, cz - u)}[face]
    for face in range(4):
        l = a if face % 2 == 0 else b; n = max(4, round(2 * l / onde))
        def pan(u, v, face=face, n=n):
            p = point(u * 2 - 1, v, face); return (p[0], p[1] + .045 * abs(math.sin(u * n * math.pi)) * (1 - .4 * v), p[2])
        surface(m, mat, pan, n * 4, 12, .05)
        surface(m, "BoisSombre", lambda u, v, face=face: (lambda p: (p[0], p[1] - .1, p[2]))(point(u * 2 - 1, v * .98, face)), 24, 6)
        m.tuyau("TuileFaite", [(lambda p: (p[0], p[1] + .06, p[2]))(point(1, t / 6, face)) for t in range(7)], .11)
        m.tuyau("BoisSombre", [(lambda p: (p[0], p[1] - .05, p[2]))(point(t / 8 - 1, 0, face)) for t in range(17)], .055)
    if a > b:
        m.boite("TuileFaite", (cx, y + h + .14, cz), (2 * f + .5, .34, .3), .05, 3); [m.boite("TuileFaite", (cx + s * (f + .25), y + h + .36, cz), (.18, .6, .36), .06, 3) for s in (-1, 1)]
    else: m.boite("TuileFaite", (cx, y + h + .1, cz), (.5, .3, .5), .06, 3)


def auvent(m, x0, x1, z, y, p=1.0, mat="TuileNuit", sens=-1):
    """Petit toit au-dessus d'une façade. sens : -1 vers la rue."""
    n = max(4, round((x1 - x0) / .3)); surface(m, mat, lambda u, v: (x0 + (x1 - x0) * u, y + .45 * v * v + .1 * v + .04 * abs(math.sin(u * n * math.pi)), z + sens * p * (1 - v)), n * 4, 6, .05)
    m.boite("BoisSombre", ((x0 + x1) / 2, y - .05, z + sens * (p - .08)), (x1 - x0, .09, .09), .01); [m.boite("BoisSombre", (x0 + .3 + i * (x1 - x0 - .6) / 3, y + .02, z + sens * p / 2), (.09, .1, p - .1), .01) for i in range(4)]


# ---------- Façades ----------

def shoji(m, x, y, z, l, h, sens=-1, allume=True):
    """Panneau de papier quadrillé de bois."""
    m.boite("PapierShoji" if allume else "PlatreBlanc", (x, y, z), (l, h, .03), .002); w = z + sens * .03
    for i in range(5): m.boite("BoisSombre", (x - l / 2 + i * l / 4, y, w), (.035 if i in (0, 4) else .02, h, .035), .003)
    n = max(3, round(h / .32)); [m.boite("BoisSombre", (x, y - h / 2 + j * h / n, w), (l, .035 if j in (0, n) else .018, .035), .003) for j in range(n + 1)]


def lattis(m, x, y, z, l, h, sens=-1):
    """Claustra de bois devant une vitre."""
    m.boite("VitreSoir", (x, y, z), (l, h, .03), 0); n = round(l / .11); [m.boite("BoisSombre", (x - l / 2 + (i + .5) * l / n, y, z + sens * .06), (.045, h, .05), .004) for i in range(n)]; [m.boite("BoisSombre", (x, y + s * h / 2, z + sens * .06), (l + .08, .08, .08), .008) for s in (-1, 1)]


def noren(m, x, y, z, l, mat="NorenIndigo", signe=None, sens=-1):
    """Rideau de porte fendu."""
    m.cyl("BoisHinoki", (x, y, z), .022, l + .24, "x", 10); n = 3
    for i in range(n): w = l / n; surface(m, mat, lambda u, v: (x - l / 2 + (i + .02 + .96 * u) * w, y - .72 * v, z + sens * .05 * math.sin(v * 2.4 + i) * v + .012 * math.sin(u * 9)), 8, 6, .01)
    if signe: m.texte("PlatreBlanc", signe, (x, y - .36, z + sens * .09), .3, "-z", .004)


def lampion(m, x, y, z, r=.17, h=.44, mat="LanterneRouge"):
    surface(m, mat, lambda u, v: (x + math.sin(u * 6.28318) * r * (math.sin(math.pi * (.14 + .72 * v)) ** .5 - .03 * abs(math.sin(v * 25))), y + h * (v - .5), z + math.cos(u * 6.28318) * r * (math.sin(math.pi * (.14 + .72 * v)) ** .5 - .03 * abs(math.sin(v * 25)))), 18, 18, 0, True)
    [m.cyl("Puce", (x, y + s * h * .5, z), r * .62, .05, "y", 16) for s in (-1, 1)]; m.cyl("Puce", (x, y + h * .5 + .12, z), .008, .24, "y", 6)


def boutique(m, l=7.0, p=6.5, etages=2, mur="PlatreBlanc", rideau="NorenIndigo", nom="RAMEN", neon=None, graine=1, tuile="TuileNuit"):
    """Maison de rue : boutique en bas, logement en haut. Façade vers -Z, z de -p/2 à p/2."""
    h = 3.0; z = -p / 2; H = h * etages; g = random.Random(graine)
    m.boite("PierreGrise", (0, .02, 0), (l + .2, .3, p + .2), .03); m.boite(mur, (0, H / 2 + .1, .1), (l, H, p - .2), .02)
    for x in (-l / 2, l / 2): [m.boite("BoisSombre", (x, H / 2 + .1, w), (.2, H, .2), .015) for w in (z + .06, p / 2)]
    for k in range(etages + 1): m.boite("BoisSombre", (0, max(.24, k * h + .06), z + .05), (l, .18, .22), .015)
    # rez-de-chaussée : porte coulissante, claustra
    m.boite("Puce", (-l * .2, 1.25, z + .1), (2.0, 2.1, .1), 0); [shoji(m, -l * .2 + s * .5, 1.24, z + .02, .98, 2.05) for s in (-1, 1)]; lattis(m, l * .24, 1.55, z, l * .38, 1.7); m.boite("BoisSombre", (l * .24, .45, z), (l * .42, .5, .1), .01)
    auvent(m, -l / 2 - .3, l / 2 + .3, z, 2.75, 1.15, tuile); noren(m, -l * .2, 2.42, z - .3, 2.1, rideau)
    [lampion(m, x, 2.1, z - .8, mat="LanterneRouge" if rideau != "NorenVert" else "LanternePapier") for x in ((-l / 2 + .2, l * .06, l / 2 - .3))]
    m.boite("BoisSombre", (0, 3.62, z - .36), (l * .62, .62, .1), .02); m.boite("BoisHinoki", (0, 3.62, z - .42), (l * .6, .54, .03), .01); m.texte("Puce", nom, (0, 3.6, z - .45), .36, "-z", .02)
    for k in range(1, etages):
        y = k * h + 1.75 + (.25 if k == 1 else 0)
        for i in range(3): shoji(m, (i - 1) * l * .3, y, z - .01, l * .25, 1.15, allume=g.random() < .7)
        if k > 1: m.boite("BoisSombre", (0, k * h + .2, z - .45), (l, .1, .9), .01); [m.boite("BoisSombre", (-l / 2 + .1 + i * (l - .2) / 14, k * h + .65, z - .86), (.04, .85, .04), .004) for i in range(15)]; m.boite("BoisSombre", (0, k * h + 1.08, z - .86), (l, .07, .08), .008)
    toit(m, -l / 2, l / 2, z, p / 2, H + .1, 1.5, .75, .28, .55, tuile)
    # enseigne verticale et néon
    m.boite("Puce", (l / 2 + .32, H * .66, z - .1), (.12, 2.2, .62), .02); [m.boite(neon or "LanternePapier", (l / 2 + .32 + s * .07, H * .66, z - .1), (.01, 2.05, .5), .002) for s in (-1, 1)]
    # climatiseur, pots
    m.boite("Blanc", (-l / 2 + .7, .55, p / 2 + .2), (.8, .6, .3), .03); [(m.cyl("PierreGrise", (x, .3, z - .28), .17, .34, "y", 14, r2=.22), feuillage(m, (x, .62, z - .28), .28, 40, g, "PlanteHibiscus")) for x in (l / 2 - .5, l * .04)]


def konbini(m):
    """Supérette ouverte jour et nuit."""
    l, p, h = 11.0, 7.5, 3.6; z = -p / 2
    m.boite("Blanc", (0, h / 2, .2), (l, h, p - .4), .03); m.boite("VitreSoir", (0, 1.45, z + .02), (l - .5, 2.5, .05), 0); [m.boite("Alu", (-l / 2 + .25 + i * (l - .5) / 8, 1.45, z - .02), (.06, 2.5, .08), .008) for i in range(9)]; m.boite("Alu", (0, .16, z - .02), (l - .4, .12, .1), .01)
    for mat, y, e in (("NeonBleu", 3.42, .2), ("Blanc", 3.12, .34), ("TrainVert", 2.86, .16)): m.boite(mat, (0, y, z - .16), (l + .2, e, .36), .02)
    m.texte("TrainVert", "KONBINI 24", (0, 3.12, z - .345), .3, "-z", .012)
    for i in range(3): m.boite("Blanc", (-l / 2 + 1.0 + i * .98, .92, z - .5), (.92, 1.84, .6), .04); m.boite(("NeonBleu", "LanterneRouge", "NeonRose")[i], (-l / 2 + 1.0 + i * .98, 1.3, z - .81), (.74, .8, .01), .002); m.boite("Puce", (-l / 2 + 1.0 + i * .98, .42, z - .81), (.6, .18, .01), .002)


def feuillage(m, c, r, n, g, mat):
    liste = []
    for i in range(n):
        a, q = g.uniform(0, 6.283), math.asin(g.uniform(-.55, 1)); e = r * g.uniform(.55, 1); p = V(c[0] + math.cos(a) * math.cos(q) * e, c[1] + math.sin(q) * e, c[2] + math.sin(a) * math.cos(q) * e); t = r * g.uniform(.5, .8); liste.append((p, g.uniform(0, 6.283), g.uniform(-.3, .9), t, t * .85, .5, g.uniform(-.6, .6), .55 + .45 * (math.sin(q) + .55) / 1.55))
    tropiques.feuilles(m, mat, liste, 2)


def cerisier(m, h=5.2, graine=1):
    """Cerisier en fleur : tronc tordu, branches étalées, nuages de pétales."""
    g = random.Random(graine); base = [(0, -.3, 0), (.12, h * .16, .05), (-.08, h * .3, .1), (.1, h * .42, 0)]; m.tuyau("Ecorce", base, .19); m.cyl("Ecorce", (0, .05, 0), .34, .7, "y", 12, r2=.2)
    for i in range(8):
        a = i * .785 + g.uniform(-.2, .2); l = h * g.uniform(.34, .5); y = h * g.uniform(.66, .9); d = lambda t: (math.cos(a) * l * t + .1, h * .4 + (y - h * .4) * t ** .7, math.sin(a) * l * t); m.tuyau("Ecorce", [d(0), d(.35), d(.7), d(1)], .065)
        for t in (.6, 1.0): boule(m, d(t), h * g.uniform(.13, .19), g)
    for i in range(5): a = i * 1.256; boule(m, (math.cos(a) * h * .15, h * g.uniform(.86, .98), math.sin(a) * h * .15), h * g.uniform(.15, .2), g)


def boule(m, c, r, g):
    """Touffe de fleurs : une masse bosselée et des pétales qui dépassent."""
    k = g.uniform(0, 9); surface(m, "PetaleRose", lambda u, v: (lambda a, q, e: (c[0] + math.cos(a) * math.cos(q) * e, c[1] + .1 * r + math.sin(q) * e * .72, c[2] + math.sin(a) * math.cos(q) * e))(u * 6.28318, (v - .5) * math.pi, r * (.86 + .13 * math.sin(u * 6.28318 * 4 + k) * math.sin(v * 9 + k))), 16, 9, 0, True)
    for i in range(26):
        a, q = g.uniform(0, 6.283), math.asin(g.uniform(-.7, 1)); e = r * g.uniform(.86, 1.08); m.boite("PetaleClair" if i % 3 else "PetaleRose", (c[0] + math.cos(a) * math.cos(q) * e, c[1] + .1 * r + math.sin(q) * e * .75, c[2] + math.sin(a) * math.cos(q) * e), (r * .3, r * .1, r * .26), r * .04, 1, rot=None)


def bambous(m, graine=1, n=9, h=6.0):
    g = random.Random(graine)
    for i in range(n):
        x, z = g.uniform(-1, 1), g.uniform(-.8, .8); t = h * g.uniform(.7, 1.05); px, pz = g.uniform(-.5, .5), g.uniform(-.5, .5); f = lambda k: (x + px * k * k, t * k, z + pz * k * k); m.tuyau("BambouVert", [f(k / 5) for k in range(6)], g.uniform(.035, .055))
        for k in range(1, 9): q = f(k / 9); m.cyl("BambouVert", q, .062, .03, "y", 8)
        for k in (.55, .7, .82, .94): feuillage(m, f(k), .55, 9, g, "PlanteBananier")


# ---------- Temples ----------

def torii(m, h=5.2, l=4.6):
    """Grand portique laqué de rouge."""
    for s in (-1, 1): m.cyl("BoisTorii", (s * l / 2, h * .42, 0), .22, h * .86, "y", 24, r2=.18); m.cyl("Puce", (s * l / 2, .24, 0), .29, .5, "y", 24, biseau=.03); m.cyl("Puce", (s * l / 2, h * .86, 0), .25, .1, "y", 24)
    m.boite("BoisTorii", (0, h * .7, 0), (l + 1.5, .3, .22), .02); m.boite("BoisTorii", (0, h * .79, 0), (.34, h * .16, .14), .01); m.boite("OrTemple", (0, h * .79, -.08), (.5, .62, .05), .02); m.boite("Puce", (0, h * .79, -.11), (.4, .52, .02), .01)
    for mat, y, e, d in (("BoisTorii", .9, .26, .34), ("Puce", .955, .16, .46)): surface(m, mat, lambda u, v: (lambda a, t: (t * (l / 2 + 1.15 + (.12 if mat == "Puce" else 0)), h * y + .34 * abs(t) ** 2.6 + math.cos(a) * e * .55, math.sin(a) * d * .5))(u * 6.28318 + .785, v * 2 - 1), 4, 30, 0, True); [m.boite(mat, (s * (l / 2 + 1.12 + (.12 if mat == "Puce" else 0)), h * y + .32, 0), (.04, e * .76, d * .7), .005) for s in (-1, 1)]


def lanterne_pierre(m):
    m.cyl("PierreGrise", (0, .1, 0), .36, .2, "y", 6); m.cyl("PierreGrise", (0, .62, 0), .13, .9, "y", 14, r2=.11); m.cyl("PierreGrise", (0, 1.12, 0), .2, .14, "y", 6, r2=.32); m.boite("LanternePapier", (0, 1.38, 0), (.26, .3, .26), .01)
    for x in (-.17, .17): [m.boite("PierreGrise", (x, 1.38, z), (.07, .36, .07), .01) for z in (-.17, .17)]
    m.cyl("PierreGrise", (0, 1.68, 0), .5, .26, "y", 6, r2=.1); m.cyl("PierreGrise", (0, 1.88, 0), .08, .18, "y", 12, r2=.03); m.cyl("MousseVerte", (.05, 1.63, .05), .4, .05, "y", 6, r2=.3)


def pagode(m, etages=5):
    """Pagode à cinq toits et flèche d'or."""
    y = 1.0; m.boite("PierreGrise", (0, .5, 0), (9.4, 1.0, 9.4), .06); [m.boite("PierreGrise", (0, .13 + i * .25, -4.9 - (3 - i) * .32), (2.8, .25, .34), .01) for i in range(4)]
    for k in range(etages):
        c = 3.0 - k * .33; h = 2.6 - k * .12; m.boite("PlatreBlanc", (0, y + h / 2, 0), (2 * c - .1, h, 2 * c - .1), .01)
        for s in (-1, 1):
            for t in (-1, -.34, .34, 1): m.cyl("LaqueRouge", (s * c, y + h / 2, t * c), .13, h, "y", 12); m.cyl("LaqueRouge", (t * c, y + h / 2, s * c), .13, h, "y", 12)
            for q in (.16, h - .12): m.boite("LaqueRouge", (0, y + q, s * c), (2 * c + .3, .16, .2), .01); m.boite("LaqueRouge", (s * c, y + q, 0), (.2, .16, 2 * c + .3), .01)
        shoji(m, 0, y + 1.15, -c - .04, 1.5, 1.8); shoji(m, 0, y + 1.15, c + .04, 1.5, 1.8, 1)
        if k:
            for s in (-1, 1): m.boite("LaqueRouge", (0, y + .62, s * (c + .5)), (2 * c + 1.1, .06, .07), .01); m.boite("LaqueRouge", (s * (c + .5), y + .62, 0), (.07, .06, 2 * c + 1.1), .01); m.boite("BoisSombre", (0, y + .04, s * (c + .3)), (2 * c + 1.1, .09, .6), .01); m.boite("BoisSombre", (s * (c + .3), y + .04, 0), (.6, .09, 2 * c + 1.1), .01)
        for i in range(-3, 4):
            for s in (-1, 1): m.boite("BoisSombre", (i * c / 3, y + h + .02, s * (c + .4)), (.14, .16, 1.0), .01); m.boite("BoisSombre", (s * (c + .4), y + h + .02, i * c / 3), (1.0, .16, .14), .01)
        dernier = k == etages - 1; toit(m, -c, c, -c, c, y + h + .08, 2.6 if dernier else 1.35, 1.55, .5, .02 if dernier else .5, "TuileNuit", .34); y += h + (2.6 if dernier else .95)
    m.cyl("OrTemple", (0, y + 1.6, 0), .06, 3.4, "y", 12); m.cyl("OrTemple", (0, y + .2, 0), .34, .3, "y", 20, r2=.16); [m.anneau("OrTemple", (0, y + .7 + i * .26, 0), .2 - i * .012, .34 - i * .02, .06, "y", 28) for i in range(8)]; m.cyl("OrTemple", (0, y + 3.4, 0), .13, .3, "y", 14, r2=.01)


def temple(m):
    """Sanctuaire du Renard : galerie, gros cordage, tronc à vœux et grand toit."""
    l, p, h = 10.0, 7.0, 3.6; m.boite("PierreGrise", (0, .35, 0), (l + 3, .7, p + 3), .05); [m.boite("PierreGrise", (0, .12 + i * .23, -p / 2 - 2.4 + i * .3), (4.4, .23, .34), .01) for i in range(3)]
    m.boite("PlatreBlanc", (0, .7 + h / 2, .6), (l - .4, h, p - 1.4), .02); [m.cyl("LaqueRouge", (-l / 2 + i * l / 5, .7 + h / 2, z), .17, h, "y", 16) for i in range(6) for z in (-p / 2 - .6, -p / 2 + .7, p / 2)]
    [m.boite("LaqueRouge", (0, .7 + q, -p / 2 - .6), (l + .5, .2, .22), .01) for q in (h - .15, h - .7)]; [shoji(m, (i - 1.5) * 2.0, 1.95, -p / 2 + 1.24, 1.9, 2.4) for i in range(4)]
    surface(m, "Corde", lambda u, v: (lambda t, a: ((t - .5) * 5.4, .7 + h - .75 - .3 * math.sin(math.pi * t) + math.cos(a) * (.06 + .13 * math.sin(math.pi * t)), -p / 2 - .82 + math.sin(a) * (.06 + .13 * math.sin(math.pi * t))))(v, u * 6.28318 + v * 14), 10, 60, 0, True); [m.boite("PlatreBlanc", (x, .7 + h - 1.45, -p / 2 - .84), (.22, .5, .01), .002) for x in (-1.5, -.5, .5, 1.5)]
    m.boite("BoisHinoki", (0, 1.05, -p / 2 - .3), (1.9, .7, .8), .02); [m.boite("BoisSombre", (-.85 + i * .19, 1.42, -p / 2 - .3), (.05, .05, .74), .008) for i in range(10)]
    toit(m, -l / 2, l / 2, -p / 2 - .6, p / 2, .7 + h, 3.6, 1.8, .7, .5, "TuileVerte", .36)
    for s in (-1, 1): lampion(m, s * 2.9, 3.1, -p / 2 - .95, .3, .8)


def pont_rouge(m, l=7.0, b=2.0):
    """Pont en arc du jardin."""
    f = lambda t: .9 * math.sin(math.pi * t); surface(m, "BoisHinoki", lambda u, v: ((v - .5) * l, f(v), (u - .5) * b), 2, 40, .1)
    for s in (-1, 1): m.tuyau("LaqueRouge", [((t / 8 - .5) * l, f(t / 8) + .85, s * b / 2) for t in range(9)], .06); m.tuyau("LaqueRouge", [((t / 8 - .5) * l, f(t / 8) + .42, s * b / 2) for t in range(9)], .035); [(m.cyl("LaqueRouge", ((t / 6 - .5) * l, f(t / 6) + .45, s * b / 2), .07, 1.0, "y", 12), m.cyl("OrTemple", ((t / 6 - .5) * l, f(t / 6) + 1.0, s * b / 2), .09, .12, "y", 12, r2=.02)) for t in range(7)]


# ---------- Gare ----------

def gare(m):
    """Petite gare d'Asagiri : hall de bois, horloge et quai couvert. Façade vers -Z."""
    l, p, h = 15.0, 6.0, 3.8; z = -p / 2; m.boite("PierreGrise", (0, .05, 0), (l + 1, .3, p + 1), .03); m.boite("PlatreBlanc", (0, h / 2, .2), (l, h, p - .4), .02); [m.boite("BoisSombre", (-l / 2 + i * l / 6, h / 2, z + .02), (.2, h, .2), .01) for i in range(7)]
    for i in range(6): (lattis if i in (0, 5) else shoji)(m, -l / 2 + (i + .5) * l / 6, 1.4, z + .02, l / 6 - .3, 2.3)
    auvent(m, -l / 2 - .4, l / 2 + .4, z, 2.85, 1.7); toit(m, -l / 2, l / 2, z, p / 2, h, 1.9, .9, .35, .6)
    m.boite("BoisHinoki", (0, 4.35, z - .7), (4.4, .8, .12), .03); m.texte("Puce", "ASAGIRI", (0, 4.33, z - .77), .5, "-z", .02); m.cyl("Blanc", (0, 5.35, z - .55), .5, .14, "z", 40); m.anneau("OrTemple", (0, 5.35, z - .6), .47, .55, .16, "z", 40); m.boite("Puce", (0, 5.5, z - .64), (.05, .34, .02), .004); m.boite("Puce", (.12, 5.35, z - .64), (.26, .05, .02), .004)


def quai_gare(m, l=12.0):
    m.boite("PierreGrise", (0, .45, 0), (l, .9, 3.4), .03); m.boite("BandeFerry", (0, .905, -1.35), (l, .012, .3), 0)
    for x in (-l / 2 + 2, l / 2 - 2): m.cyl("BoisSombre", (x, 2.4, .7), .11, 3.0, "y", 14)
    surface(m, "TuileNuit", lambda u, v: ((u - .5) * l, 3.85 + .5 * abs(v - .6) + .04 * abs(math.sin(u * l * 10)), (v - .55) * 3.6), 160, 6, .06); m.boite("BoisHinoki", (0, 1.38, .9), (2.4, .06, .5), .01); [m.boite("BoisSombre", (x, 1.14, .9), (.07, .46, .42), .01) for x in (-1, 1)]


def train(m, tete=True):
    """Voiture du petit train vert et crème, le long de Z, avant vers +Z."""
    l = 13.0; b = 2.7
    def coque(a, z):
        x, y = math.cos(a), math.sin(a); r = (abs(x) ** 5 + abs(y) ** 5) ** -.2; k = 1 - .16 * max(0, (z - l / 2 + 1.4) / 1.4) ** 2 if tete else 1; return (x * r * b / 2 * k, 2.35 + y * r * 1.45 * k - .1 * (1 - k), z)
    surface(m, "TrainCreme", lambda u, v: coque(u * 6.28318, -l / 2 + l * v), 48, 30, 0, True)
    for z in (-l / 2, l / 2): m.boite("TrainVert" if z > 0 else "Puce", (0, 2.3, z - .03 * (1 if z > 0 else -1)), (b * (.76 if z > 0 and tete else .9), 2.2, .1), .05)
    if tete: m.boite("VitreFonce", (0, 2.75, l / 2 + .03), (1.9, .95, .05), .03); [m.cyl("LanternePapier", (s * .72, 1.62, l / 2 + .04), .14, .06, "z", 20) for s in (-1, 1)]; m.boite("Puce", (0, .85, l / 2 - .1), (2.1, .5, .3), .05)
    for s in (-1, 1):
        x = s * b / 2; m.boite("TrainVert", (x, 1.55, 0), (.05, .8, l - 1.2), .01); m.boite("OrTemple", (x, 1.98, 0), (.055, .05, l - 1.2), 0)
        for i in range(8): m.boite("VitreSoir", (x, 2.62, -l / 2 + 1.2 + i * 1.45), (.05, .92, 1.1), .04)
        for z in (-3.3, 2.6): m.boite("Alu", (x + s * .01, 2.05, z), (.05, 2.15, 1.1), .02); m.boite("VitreSoir", (x + s * .03, 2.6, z), (.03, .8, .8), .02)
    m.boite("Zinc", (0, 3.88, -.5), (1.7, .2, 5), .05); m.boite("Puce", (0, .72, 0), (2.2, .5, l - 1.4), .03)
    for z in (-4.4, 4.0): [m.cyl("Fonte", (s * .72, .42, z + d), .42, .12, "x", 28) for s in (-1, 1) for d in (-.9, .9)]


def rail(m, l=12.0):
    m.boite("PierreGrise", (0, -.02, 0), (3.2, .24, l), .04); [m.boite("BoisSombre", (0, .12, -l / 2 + (i + .5) * l / 20), (2.4, .12, .24), .01) for i in range(20)]
    for s in (-1, 1): m.boite("Alu", (s * .72, .24, 0), (.07, .13, l), .01)


# ---------- Bâtiments du joueur ----------

def toit_grande_maison(m):
    """Demeure de bois sombre : deux toits superposés, galerie sur la rue, lampions."""
    x, z0, z1, h = 10.16, -2.06, 14.26, 7.08; auvent(m, -x - .6, x + .6, z0 - .05, 3.0, 1.0); auvent(m, -x - .6, x + .6, z1 + .05, 3.1, 1.6, sens=1); toit(m, -x, x, z0, z1, h, 4.2, 1.3, .6, .55)
    for i in range(12): m.boite("BoisSombre", (-x + i * 2 * x / 11, h / 2, z0 - .1), (.2, h, .12), .01)
    for i in range(5): lampion(m, -8.6 + i * 3.2, 2.55, z0 - .85, .2, .5)
    m.texte("OrTemple", "GRANDE MAISON", (-3.5, 3.95, z0 - .2), .42, "-z", .03)


def toit_chateau(m):
    """Château blanc : trois rangs de toits, donjon et poissons d'or."""
    x, z0, z1, h = 12.16, -2.06, 16.26, 10.48
    for y in (3.35, 6.75): auvent(m, -x - .7, x + .7, z0 - .05, y, 1.0, "TuileVerte"); auvent(m, -x - .7, x + .7, z1 + .05, y, 1.0, "TuileVerte", 1)
    toit(m, -x, x, z0, z1, h, 2.9, 1.4, .7, .62, "TuileVerte"); cz = (z0 + z1) / 2
    m.boite("PlatreBlanc", (0, h + 3.4, cz), (11, 4.6, 8), .03); [m.boite("BoisSombre", (s * 5.5, h + 3.4, cz + t * 4), (.25, 4.6, .25), .01) for s in (-1, 1) for t in (-1, 1)]; [shoji(m, -3.9 + i * 2.6, h + 4.0, cz - 4.04, 1.9, 1.5) for i in range(4)]; toit(m, -5.5, 5.5, cz - 4, cz + 4, h + 5.7, 3.2, 1.3, .7, .5, "TuileVerte")
    for s in (-1, 1): m.tuyau("OrTemple", [(s * 2.7, h + 9.1, cz), (s * 2.9, h + 9.7, cz), (s * 2.6, h + 10.3, cz), (s * 2.95, h + 10.7, cz)], .16)
    m.texte("OrTemple", "CHÂTEAU DES MACHINES", (-4, 7.95, z0 - .1), .5, "-z", .04)


def toit_usine(m):
    """Usine Hikari : sheds vitrés, conduites et enseigne lumineuse."""
    x, z0, z1, h = 16.16, -2.06, 22.26, 9.28; m.boite("Alu", (0, h + .2, (z0 + z1) / 2), (2 * x + .7, .5, z1 - z0 + .7), .05)
    for i in range(6):
        z = z0 + .8 + i * 4; surface(m, "Zinc", lambda u, v: ((u - .5) * 31.4, h + .45 + 2.3 * (1 - v), z + 3.8 * v), 120, 4, .06); m.boite("VitreSoir", (0, h + 1.6, z), (31.2, 2.1, .06), 0); [m.boite("Alu", (-15.6 + k * 2.6, h + 1.6, z - .05), (.1, 2.3, .1), .01) for k in range(13)]
        for s in (-1, 1): surface(m, "Alu", lambda u, v: (s * 15.7, h + .45 + 2.3 * (1 - v) * u, z + 3.8 * v), 1, 6, .05)
    for i in range(3): m.cyl("Alu", (12.8 - i * 1.5, h + 4, z1 - 1.6), .5, 7.5, "y", 28, biseau=.05); m.cyl("LaqueRouge", (12.8 - i * 1.5, h + 7.2, z1 - 1.6), .53, .5, "y", 28)
    m.boite("Puce", (-4, h + 2.2, z0 - .12), (12, 2.1, .3), .05); m.texte("NeonBleu", "HIKARI ROBOTICS", (-4, h + 2.2, z0 - .3), 1.15, "-z", .05); m.boite("NeonBleu", (0, h - .12, z0 - .3), (2 * x, .07, .07), 0)


def toit_tour(m):
    """Tour Asagiri : quarante étages de verre au-dessus du siège, couronnée d'un toit de temple."""
    x, z0, z1, h = 18.16, -2.06, 24.26, 12.88; cz = (z0 + z1) / 2; g = random.Random(5); m.boite("PlatreBlanc", (0, h + .25, cz), (2 * x + .8, .6, z1 - z0 + .8), .05)
    y = h + .5
    for a, b, n in ((13, 9, 16), (11.4, 7.8, 14), (9.6, 6.6, 10)):
        H = n * 3.1; m.boite("VerreTour", (0, y + H / 2, cz), (2 * a, H, 2 * b), .05)
        for k in range(n + 1): m.boite("PlatreBlanc" if k % 4 == 0 else "Alu", (0, y + k * 3.1, cz), (2 * a + .24, .3 if k % 4 == 0 else .1, 2 * b + .24), 0)
        for s in (-1, 1):
            for i in range(9): m.boite("Alu", (-a + i * a / 4, y + H / 2, cz + s * b), (.16, H, .3), 0); m.boite("Alu", (s * a, y + H / 2, cz - b + i * b / 4), (.3, H, .16), 0)
            for k in range(n):
                for i in range(8):
                    if g.random() < .3: m.boite("FenetreTour", (-a + (i + .5) * a / 4, y + k * 3.1 + 1.6, cz + s * (b + .03)), (a / 4 - .3, 2.5, .03), 0)
                    if g.random() < .3: m.boite("FenetreTour", (s * (a + .03), y + k * 3.1 + 1.6, cz - b + (i + .5) * b / 4), (.03, 2.5, b / 4 - .3), 0)
        y += H
    toit(m, -9.6, 9.6, cz - 6.6, cz + 6.6, y + .2, 6, 1.8, 1.1, .5, "TuileNuit", .6); m.cyl("Alu", (0, y + 11, cz), .16, 10, "y", 12, r2=.05); m.cyl("LanterneRouge", (0, y + 16, cz), .25, .4, "y", 12)
    m.boite("Puce", (-5, 11.4, z0 - .15), (13, 1.5, .2), .04); m.texte("NeonRose", "TOUR ASAGIRI", (-5, 11.4, z0 - .28), 1.0, "-z", .05)


def bureau_equipe(m):
    """Bureau d'un commercial ou d'un ingénieur : deux écrans, clavier, lampe. L'employé se tient côté -Z."""
    m.boite("BoisHinoki", (0, .72, 0), (1.5, .04, .75), .008); [m.boite("Noir", (s * .7, .35, 0), (.05, .7, .66), .008) for s in (-1, 1)]; m.boite("Noir", (0, .45, .32), (1.36, .4, .02), .003)
    for s in (-1, 1): m.boite("Noir", (s * .32, 1.06, .17), (.6, .37, .03), .008); m.boite("NeonBleu" if s < 0 else "PapierShoji", (s * .32, 1.065, .152), (.565, .325, .004), 0); m.boite("Alu", (s * .32, .83, .19), (.05, .2, .03), .005); m.boite("Alu", (s * .32, .745, .19), (.24, .012, .16), .004)
    m.boite("Noir", (0, .75, -.16), (.44, .02, .14), .006); m.boite("Noir", (.32, .75, -.16), (.06, .025, .1), .01); m.cyl("LaqueRouge", (-.6, .79, -.1), .04, .1, "y", 18)


NOMS = [("ramen", "RAMEN KUMA", "NorenRouge", None, 7.4, 2, "PlatreBlanc"), ("arcade", "PIKOPIKO", "NorenIndigo", "NeonRose", 8.6, 3, "TrainVert"), ("manga", "MANGA", "NorenIndigo", "NeonBleu", 6.6, 3, "PlatreBlanc"), ("the", "MAISON DE THÉ", "NorenVert", None, 7.8, 1, "BoisHinoki"), ("dojo", "DOJO ODA", "NorenIndigo", None, 9.0, 1, "PlatreBlanc"),
        ("robots", "LABO ROBOTS", "NorenVert", "NeonBleu", 9.2, 3, "Blanc"), ("bains", "BAINS", "NorenRouge", None, 8.8, 2, "BoisSombre"), ("musique", "STUDIO KOTO", "NorenRouge", "NeonRose", 7.0, 2, "BoisHinoki")]
OBJETS = {f"rue-{n}": v for n, v in {
    **{f"jp-{a}": (boutique, F(nom=b, rideau=c, neon=d, l=e, etages=f, mur=g, graine=i + 1)) for i, (a, b, c, d, e, f, g) in enumerate(NOMS)},
    **{f"jp-maison-{i + 1}": (boutique, F(nom=n, rideau=r, l=l, etages=e, graine=20 + i, tuile=t, mur=w)) for i, (n, r, l, e, t, w) in enumerate((("SAKE", "NorenIndigo", 6.4, 2, "TuileNuit", "BoisHinoki"), ("SOBA", "NorenRouge", 7.2, 2, "TuileVerte", "PlatreBlanc"), ("FLEURS", "NorenVert", 6.8, 3, "TuileNuit", "PlatreBlanc")))},
    "jp-konbini": (konbini, F()), "cerisier-1": (cerisier, F()), "cerisier-2": (cerisier, F(h=6.4, graine=4)), "cerisier-3": (cerisier, F(h=3.8, graine=7)), "bambous": (bambous, F()), "torii": (torii, F()), "torii-petit": (torii, F(h=3.4, l=2.4)), "lanterne-pierre": (lanterne_pierre, F()), "pagode": (pagode, F()), "temple": (temple, F()), "pont-rouge": (pont_rouge, F()),
    "gare": (gare, F()), "quai-gare": (quai_gare, F()), "train-tete": (train, F()), "train-voiture": (train, F(tete=False)), "rail": (rail, F()), "toit-grande-maison": (toit_grande_maison, F()), "toit-chateau": (toit_chateau, F()), "toit-usine": (toit_usine, F()), "toit-tour": (toit_tour, F())}.items()}
OBJETS["deco-bureau-equipe"] = (bureau_equipe, F())
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.75, -1.0, .35) for f, _ in OBJETS.values()}); C.VUES[train] = (.9, .9, .3)

if __name__ == "__main__":
    for n in sys.argv[2:] or OBJETS: C.exporter(n)
    C.ecrire_materiaux()
