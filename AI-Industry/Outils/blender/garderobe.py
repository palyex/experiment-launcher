"""Suite de vetements.py : coiffures, visages, chaussures et nouvelles tenues du magasin Fil Rouge.

    python garderobe.py modeles [identifiant...]
    python garderobe.py vignettes [identifiant...]
    python garderobe.py apercu DOSSIER [identifiant...]   -> chaque article porté

Une coiffure a une pièce à part (« Rotor ») : le dessus, que le jeu cache sous un chapeau. « Cheveux » prend la couleur choisie.
"""
import math, random, sys
import composants as C  # charge Blender
import personnages as P
from mathutils import Matrix, Vector
from mobilier import surface
from animaux import peau
from vetements import OR, calotte, crane, gaine, manches, membre, monture, porte

F = dict; TOUR = 2 * math.pi
C.MATERIAUX.update({"Cheveux": ((92, 58, 36), 0.0, 0.62, 0), "Joue": ((255, 128, 140), 0.0, 0.7, 0), "Rousseur": ((176, 96, 52), 0.0, 0.8, 0), "Plume": ((248, 246, 240), 0.0, 0.85, 0), "Laine": ((240, 236, 226), 0.0, 0.95, 0),
                    "FeuBleu": ((90, 190, 255), 0.0, 0.4, 3.0), "Aureole": ((255, 226, 130), 0.0, 0.4, 2.2), "Fourrure": ((250, 246, 242), 0.0, 0.95, 0), "Feutre": ((62, 44, 112), 0.0, 0.9, 0), "CuirClair": ((168, 112, 66), 0.0, 0.62, 0)})
COUPE = .665  # bord des chapeaux : au-dessus, les cheveux disparaissent sous le chapeau


def joue(y):
    """Les joues gonflent le bas du visage, comme dans personnages.py."""
    b = max(-1, min(1, (y - .262) / .268)); return 1 + .45 * max(0, -b) ** 2 * (1 + b)


def devant(x, y, g):
    """Profondeur du visage en (x, y)."""
    b = (y - .262) / .268; return .262 * math.sqrt(max(.05, joue(y) ** 2 * (1 - b * b) - (x / .292) ** 2)) + g


# ---------- Cheveux ----------

def ligne(front, tempe, nuque, dents=.045, n=17, raie=.0):
    """Naissance des cheveux autour du crâne : u = 0,25 devant, 0,75 derrière. « dents » : longueur des pointes ; « raie » : frange balayée d'un côté."""
    def f(u):
        s = math.sin(u * TOUR); k = (u * n + .25 * math.sin(u * 40)) % 1; pointe = (1 - k) ** 1.5 if k > .12 else (k / .12) * .82
        return tempe + (front - tempe) * max(0, s) ** 1.1 + (nuque - tempe) * max(0, -s) ** 1.2 - dents * pointe * (1 + .5 * max(0, s)) + raie * math.cos(u * TOUR) * max(0, s) ** 2
    return f


def cheveux(m, bord, g=.024, dessus=.03, meches=22, relief=.005, mode=None):
    def epais(u, v): return g + (dessus - g) * max(0, (v - .5) * 2) + relief * math.sin(u * TOUR * meches + 5 * math.sin(v * 7)) * math.sin(math.pi * min(1, max(0, v)))
    def bas(u, v): b = min(bord(u), COUPE - .002); e = max(0, min(1, (bord(u) - COUPE) * 60)); k = b + (COUPE - b) * v; return crane(u, k, 0, epais(u, k) * min(1, v * 5 + .15) * (1 - e) - .03 * e)
    surface(m, "Cheveux", bas, 132, 18, 0, True)
    def haut():
        def f(u, v): b = max(bord(u), COUPE); k = b + (1 - b) * v; return crane(u, k, 0, epais(u, k) * (1 if bord(u) < COUPE else min(1, v * 5 + .15)))
        surface(m, "Cheveux", f, 132, 22, 0, True)
        if mode: mode()
    membre(m, (0, 0, 0), haut)


def meche(m, points, r0, r1=.004, n=14):
    """Mèche effilée le long d'une courbe."""
    pts = [Vector(p) for p in points]
    def f(u, v):
        t = v * (len(pts) - 1); i = min(int(t), len(pts) - 2); k = t - i; a = pts[max(0, i - 1)]; b, c = pts[i], pts[i + 1]; d = pts[min(len(pts) - 1, i + 2)]
        p = .5 * (2 * b + (c - a) * k + (2 * a - 5 * b + 4 * c - d) * k * k + (3 * b - a - 3 * c + d) * k ** 3); w = (c - b).normalized(); x = w.cross(Vector((.3, .1, 1))).normalized(); y = w.cross(x)
        r = (r0 + (r1 - r0) * v ** 1.4) * min(1, v * 9 + .25); q = u * TOUR; return tuple(p + x * math.cos(q) * r + y * math.sin(q) * r)
    surface(m, "Cheveux", f, n, 18, 0, True)


def courts(m):
    cheveux(m, ligne(.76, .5, .3, .07, 15, .06), .028, .058, 15, .01)


def longs(m):
    cheveux(m, ligne(.79, .42, .3, .03, 13, -.06), .03, .04, 16, .007)
    def rideau(u, v): a = math.pi * (.9 + 1.2 * u); r = 1 - .12 * v + .1 * v ** 3; w = .01 * math.sin(u * 75 + v * 3); y = .34 - (.5 + .035 * math.sin(u * 37)) * v; return (.315 * r + w) * math.cos(a), y, (.292 * r + w + .02 * v) * math.sin(a) - .01 * v
    surface(m, "Cheveux", rideau, 120, 18, .02, False)


def afro(m):
    g = random.Random(6)
    def boucles(bas, haut, n):
        b = []
        for i in range(n):
            y = bas + (haut - bas) * ((i + .5) / n) ** .9; a = i * 2.39996; k = math.cos(math.asin(max(-1, min(1, y)))); r = g.uniform(.052, .07)
            if math.sin(a) * k > .55 and y < .52: continue   # le visage reste dégagé
            b.append(((.345 * k * math.cos(a), .275 + .335 * y, .315 * k * math.sin(a) - .015), (r, r, r)))
        peau(m, b, "Cheveux", .016, 2, "")
    boucles(-.25, .5, 90); membre(m, (0, 0, 0), lambda: boucles(.32, 1, 95))


def crete(m):
    def pics():
        for i in range(9):
            a = math.radians(28 + i * 16.5); b = math.radians(28 + i * 16.5 + 9); c = Vector((0, .262 + .27 * math.sin(a), .262 * math.cos(a))); d = Vector((0, math.sin(b), math.cos(b) - .25)).normalized()
            for s in (-1, 1): meche(m, [tuple(c - d * .02 + Vector((s * .012, 0, 0))), tuple(c + d * .09 + Vector((s * .008, 0, 0))), tuple(c + d * (.2 - .008 * abs(i - 3)))], .046, .003)
    cheveux(m, ligne(.76, .6, .36, .008, 40), .006, .008, 60, .0012, pics)


def couettes(m):
    cheveux(m, ligne(.74, .5, .32, .06, 15), .026, .034, 15, .008)
    for s in (-1, 1):
        P.boule(m, "Corail", (s * .315, .33, -.05), (.03, .034, .034), 20, 14)
        for k in range(5): a = k / 5 * TOUR; meche(m, [(s * .325, .335 + .018 * math.sin(a), -.05 + .018 * math.cos(a)), (s * (.41 + .02 * math.cos(a)), .3 + .02 * math.sin(a), -.06 + .025 * math.cos(a)), (s * .43, .16, -.07 + .03 * math.cos(a)), (s * .39, .03 - .02 * math.sin(a), -.06)], .042, .006)


def chignon(m):
    def rond():
        c = Vector((0, .555, -.1))
        for i in range(9): a = i / 9 * TOUR; meche(m, [tuple(c + Vector((math.cos(a + t * 1.2) * .075 * math.sin(.4 + t * 2.3), -.05 + t * .15, math.sin(a + t * 1.2) * .075 * math.sin(.4 + t * 2.3)))) for t in (0, .33, .66, 1)], .036, .02)
        P.boule(m, "Cheveux", tuple(c + Vector((0, .02, 0))), (.07, .07, .07), 24, 16); m.anneau("Corail", tuple(c + Vector((0, -.055, 0))), .055, .075, .022, "y", 36)
    cheveux(m, ligne(.78, .55, .36, .012, 30), .018, .024, 30, .004, rond)


def pics(m):
    def haut():
        g = random.Random(4)
        for i in range(34):
            u, k = i * .618 % 1, .7 + .3 * ((i % 7) / 7); p = Vector(crane(u, k, 0, .005)); n = (p - Vector((0, .2, 0))).normalized(); t = Vector((0, .5, .35 if u < .5 else -.2))
            meche(m, [tuple(p), tuple(p + n * .07 + t * .02), tuple(p + n * .11 + t * g.uniform(.1, .17))], .05, .003)
    cheveux(m, ligne(.76, .5, .3, .07, 13), .026, .034, 13, .009, haut)


# ---------- Visage ----------

def trait(m, mat, pts, r, g=.004): m.tuyau(mat, [(x, y, devant(x, y, g)) for x, y in pts], r)


def pastille(m, mat, x, y, rx, ry, g=.003, tour=0):
    def f(u, v): a = u * TOUR; dx, dy = rx * v * math.cos(a), ry * v * math.sin(a); X = x + dx * math.cos(tour) - dy * math.sin(tour); Y = y + dx * math.sin(tour) + dy * math.cos(tour); return X, Y, devant(X, Y, g * (1 - v * v) + .0008)
    surface(m, mat, f, 28, 6, vers=(0, 0, 1))


def sourire(m, l=.07, y=.175, d=.028): trait(m, "Oeil", [(l * t, y - d * (1 - t * t)) for t in [i / 6 - 1 for i in range(13)]], .0065)


def joues(m): sourire(m, .042, .18, .018); [pastille(m, "Joue", s * .172, .193, .04, .026) for s in (-1, 1)]


def moustache(m):
    for s in (-1, 1):
        def f(u, v, s=s): t = v; x = s * (.004 + .128 * t); y = .19 - .03 * math.sin(t * 2.6) + .046 * t ** 3; r = .03 * math.sin(math.pi * (t * .86 + .14)) ** .8 + .002; a = u * TOUR; return x, y + r * math.sin(a), devant(x, y, .012) + r * .75 * math.cos(a)
        surface(m, "Cheveux", f, 20, 22, 0, True)


def barbe(m):
    def f(u, v): a = math.radians(-14 + 208 * u); k = .06 + (.42 - .15 * math.sin(math.pi * u) ** 1.2) * v; w = (.022 + .03 * math.sin(math.pi * u)) * min(1, (1 - v) * 2.6 + .04); x, y, z = crane(a / TOUR, k, 0, 0); q = joue(y) + (w + .004 * math.sin(u * 80)) / .27; return x * q, y - .03 * math.sin(math.pi * u) * (1 - v), z * q
    surface(m, "Cheveux", f, 96, 18, 0, False, (0, 0, 1)); moustache(m); trait(m, "Oeil", [(-.03, .148), (0, .143), (.03, .148)], .005, .046)


def rousseur(m): sourire(m, .05, .178, .02); [pastille(m, "Rousseur", s * (.165 + dx), .2 + dy, .0068, .0068) for s in (-1, 1) for dx, dy in ((-.03, .004), (0, .018), (.028, .002), (-.012, -.016), (.016, -.018))]


def etoile(m):
    sourire(m, .06, .175, .024)
    def f(u, v): a = u * TOUR; r = (.034 if round(u * 10) % 2 == 0 else .0155) * v; x, y = .172 + r * math.sin(a), .192 + r * math.cos(a); return x, y, devant(x, y, .006 * (1 - v) + .001)
    surface(m, OR, f, 10, 4, vers=(0, 0, 1))


# ---------- Chaussures ----------

def pied(g, bas=0):
    """Forme du pied gonflée de g ; « bas » : semelle plate."""
    def f(u, v): a, b = u * TOUR, (v - .5) * math.pi; y = math.sin(b); return (.09 + g) * math.cos(b) * math.cos(a), -.448 + ((.072 + g) * y if y > 0 else (.032 + bas) * y), .042 + (.136 + g) * math.cos(b) * math.sin(a)
    return f


def semelle(m, mat, g, y0, y1, talon=0):
    def f(u, v): a = u * TOUR; k = [1, 1.02, 1.02, 1, 0][min(4, int(v * 4 + .001))]; y = [y0, y0 + .004, y1 - .004, y1, y1][min(4, int(v * 4 + .001))]; return (.09 + g) * k * math.cos(a), y, .042 + (.136 + g) * k * math.sin(a)
    surface(m, mat, f, 48, 4, 0, True); m.cyl(mat, (0, y0 + .002, .042), .088, .004, "y", 40)


def tige(m, mat, y0, y1, g, e=.006): gaine(m, mat, P.JAMBE, y0, y1, g, e, 40, 10)


def par_pied(m, dessine):
    for s in (-1, 1): membre(m, (s * P.HANCHE[0], P.HANCHE[1], 0), lambda s=s: dessine(s))


def baskets(m):
    def f(s):
        surface(m, "Corail", pied(.014), 44, 24, 0, True); semelle(m, "Blanc", .024, -.482, -.448); tige(m, "Corail", -.44, -.345, .02); tige(m, "Blanc", -.36, -.342, .024)
        surface(m, "Blanc", lambda u, v: (lambda p: (p[0], p[1], p[2]))(pied(.0175)(.06 + u * .38, .52 + v * .14)), 24, 6, .003, False, (0, 0, 1))
        for i in range(4): z = .07 + i * .022; h = -.448 + .088 * math.sqrt(max(0, 1 - ((z - .042) / .15) ** 2)); m.tuyau("Blanc", [(-.034, h - .008, z), (0, h + .003, z + .003), (.034, h - .008, z)], .0052)
        for k in (0, 1): m.tuyau("Blanc", [(s * .1 * math.cos(t), -.452 + .02 * math.sin(k + t * 2), .03 + k * .026 + .02 * t) for t in (0, .2, .4, .6)], .006)
    par_pied(m, f)


def bottes(m):
    def f(s):
        surface(m, "CuirClair", pied(.016), 44, 24, 0, True); semelle(m, "Terre", .024, -.482, -.455); tige(m, "CuirClair", -.44, -.2, .02); tige(m, "Fourrure", -.225, -.175, .03, .012)
        for y in (-.4, -.36, -.32, -.28): m.tuyau("Terre", [(-.034, y, .1), (0, y + .012, .112), (.034, y, .1)], .005)
        for y in (-.4, -.36, -.32, -.28): [m.cyl(OR, (k * .036, y, .1), .006, .006, "z", 12) for k in (-1, 1)]
    par_pied(m, f)


def mocassins(m):
    def f(s): surface(m, "Laque", pied(.011), 44, 24, 0, True); semelle(m, "Noir", .016, -.482, -.462); m.boite("Noir", (0, -.478, -.05), (.12, .02, .07), .006, 3); m.boite(OR, (0, -.373, .082), (.05, .012, .016), .004, 3); tige(m, "Laque", -.435, -.4, .012)
    par_pied(m, f)


def chaussons(m):
    def f(s):
        surface(m, "Fourrure", lambda u, v: (lambda p: (p[0] + .003 * math.sin(u * 150 + v * 60), p[1] + .003 * math.sin(v * 90), p[2] + .003 * math.cos(u * 130)))(pied(.026)(u, v)), 90, 44, 0, True); tige(m, "Fourrure", -.43, -.385, .026, .014)
        for k in (-1, 1):
            P.boule(m, "Fourrure", (k * .038, -.33, .085), (.02, .075, .013), 20, 16); P.boule(m, "Joue", (k * .038, -.33, .094), (.011, .055, .008), 16, 12); P.boule(m, "Oeil", (k * .034, -.415, .178), (.0085, .011, .006), 14, 10)
        P.boule(m, "Joue", (0, -.437, .203), (.012, .009, .008), 14, 10)
    par_pied(m, f)


def patins(m):
    def f(s):
        surface(m, "Blanc", pied(.016), 44, 24, 0, True); tige(m, "Blanc", -.44, -.27, .022); tige(m, "Violet", -.285, -.265, .028); m.boite("Violet", (0, -.478, .042), (.09, .014, .25), .005, 3); [m.cyl("NoirMetal", (0, -.456, z), .008, .2, "x", 12) for z in (-.045, .125)]
        for x in (-1, 1):
            for z in (-.045, .125): m.cyl("LedRose", (x * .1, -.456, z), .0275, .026, "x", 28, biseau=.007); m.cyl("Alu", (x * .1, -.456, z), .011, .031, "x", 16)
        for y in (-.38, -.33): m.boite("Violet", (0, y, .098), (.09, .018, .02), .006, 3); m.boite("Alu", (.03, y, .11), (.02, .024, .008), .003)
    par_pied(m, f)


def palmes(m):
    def f(s):
        surface(m, "CasqueJaune", pied(.014), 44, 24, 0, True)
        surface(m, "CasqueJaune", lambda u, v: ((u * 2 - 1) * (.07 + .07 * v) * (1 - .12 * v * abs(u * 2 - 1)), -.47 + .012 * math.sin(v * 3), .12 + .3 * v - .03 * v * (u * 2 - 1) ** 2), 24, 14, .008, False, (0, 1, 0)); [m.tuyau("Corail", [(k * .03, -.448, .16), (k * .042, -.45, .28), (k * .055, -.46, .4)], .007) for k in (-1, 0, 1)]
    par_pied(m, f)


# ---------- Chapeaux ----------

def toque(m):
    m.cyl("Laine", (0, .47, 0), .245, .13, "y", 56, r2=.25, biseau=.012)
    surface(m, "Laine", lambda u, v: (lambda b: ((.26 + .075 * math.sin(b)) * (1 + .055 * math.cos(u * TOUR * 9)) * math.cos(u * TOUR) * (1 if v < .6 else math.sqrt(max(0, 1 - ((v - .6) / .4) ** 2))), .52 + .19 * min(1, v / .6) + .06 * max(0, v - .6) / .4, (.25 + .075 * math.sin(b)) * (1 + .055 * math.cos(u * TOUR * 9)) * math.sin(u * TOUR) * (1 if v < .6 else math.sqrt(max(0, 1 - ((v - .6) / .4) ** 2)))))(min(1, v / .6) * 2.2), 108, 30, 0, True)


def cowboy(m):
    def bord(u, v): a = u * TOUR; r = .2 + .235 * v; return r * 1.05 * math.cos(a), .435 + .1 * abs(math.cos(a)) ** 2.4 * v * v - .03 * v * abs(math.sin(a)), r * 1.08 * math.sin(a)
    surface(m, "CuirClair", bord, 72, 12, .012, True)
    def coiffe(u, v): a = u * TOUR; r = (.262 - .035 * v) * (1 if v < .72 else math.sqrt(max(0, 1 - ((v - .72) / .28) ** 2))); y = .43 + .235 * min(1, v / .72) + (.012 if v > .72 else 0) * (v - .72) / .28; creux = .055 * math.exp(-(r * math.cos(a) / .07) ** 2) * max(0, (v - .55) / .45); return r * math.cos(a) * (1 - .12 * max(0, math.sin(a)) * v), y - creux, r * math.sin(a)
    surface(m, "CuirClair", coiffe, 72, 28, 0, True); m.cyl("Cuir", (0, .468, 0), .268, .034, "y", 64); m.boite(OR, (.0, .468, .268), (.05, .04, .01), .006, 3)


def sorcier(m):
    def cone(u, v): a = u * TOUR; r = .265 * (1 - v) ** .85 + .004; p = v * v * .16; return r * math.cos(a) + p * 1.1 + .008 * math.sin(v * 30) * (1 - v), .42 + .56 * v - .09 * v ** 4, r * math.sin(a) - p * .6
    surface(m, "Feutre", lambda u, v: (lambda a, r: (r * math.cos(a), .428 + .018 * math.sin(a * 3) * v, r * math.sin(a)))(u * TOUR, .22 + .22 * v), 64, 8, .01, True); surface(m, "Feutre", cone, 56, 40, 0, True); m.cyl(OR, (0, .462, 0), .262, .034, "y", 56)
    g = random.Random(3)
    for i in range(9):
        u, v = (i * .27) % 1, .16 + (i % 5) * .13; c = Vector(cone(u, v)); n = Vector((math.cos(u * TOUR), .35, math.sin(u * TOUR))).normalized(); x = n.cross(Vector((0, 1, 0))).normalized(); y = x.cross(n); t = g.uniform(.018, .03)
        surface(m, "Aureole", lambda a, w: tuple(c + n * .006 + (x * math.sin(a * TOUR) + y * math.cos(a * TOUR)) * (t if round(a * 10) % 2 == 0 else t * .45) * w), 10, 2, .002, False, tuple(n))


def viking(m):
    calotte(m, "Acier", .62, .024, .01); m.anneau("Bronze", (0, .37, 0), .278, .312, .045, "y", 64)
    for i in range(16): a = i / 16 * TOUR; P.boule(m, OR, (.312 * math.cos(a), .37, .298 * math.sin(a)), (.01, .01, .01), 12, 8)
    m.tuyau("Bronze", [(0, .262 + .296 * math.sin(math.radians(b)), .29 * math.cos(math.radians(b))) for b in range(24, 160, 12)], .016)
    for s in (-1, 1):
        def corne(u, v, s=s): a = u * TOUR; t = v * 1.5; c = (.3 + .16 * math.sin(t) * 1.0, .42 + .2 * (1 - math.cos(t)), 0); r = .052 * (1 - v) ** .8 + .003; return s * (c[0] + r * math.cos(a) * math.sin(t)), c[1] + r * math.cos(a) * math.cos(t), r * math.sin(a)
        surface(m, "Papier", corne, 28, 26, 0, True); m.cyl("Bronze", (s * .295, .42, 0), .06, .03, "x", 32, biseau=.008)


def oreilles(m):
    m.tuyau("Noir", [(.318 * math.cos(a), .262 + .298 * math.sin(a), 0) for a in [math.radians(4 + 172 * i / 16) for i in range(17)]], .013)
    for s in (-1, 1):
        for mat, t, z in (("Noir", 1, 0), ("Joue", .62, .016)):
            surface(m, mat, lambda u, v, t=t, z=z, s=s: (lambda a, r: (s * (.16 + .035 * v * t) + r * .085 * t * math.cos(a), .49 + (.02 if t < 1 else 0) + .165 * v * t, z + r * .028 * t * math.sin(a)))(u * TOUR, (1 - v) ** .75), 28, 14, 0, True)


def aureole(m): m.tuyau("Aureole", [(.17 * math.cos(i / 32 * TOUR), .66 + .02 * math.sin(i / 32 * TOUR), .17 * math.sin(i / 32 * TOUR)) for i in range(33)], .018); m.tuyau("Acier", [(0, .52, -.1), (0, .6, -.2), (0, .65, -.17)], .004)


def bob(m):
    calotte(m, "Menthe", .67, .022, .01); surface(m, "Menthe", lambda u, v: (lambda p, k: (p[0] * k, p[1] - .05 * v, p[2] * k))(crane(u, .67, 0, .026), 1 + .2 * v), 64, 10, .01, True)
    for k in (.35, .6, .85): m.tuyau("Blanc", [(lambda p, q: (p[0] * q, p[1] - .05 * k + .007, p[2] * q))(crane(i / 40, .67, 0, .028), 1 + .2 * k) for i in range(41)], .0026)


def fete(m):
    surface(m, "Violet", lambda u, v: (lambda r: (r * math.cos(u * TOUR), .5 + .3 * v, r * math.sin(u * TOUR)))(.125 * (1 - v) + .002), 48, 16, 0, True)
    for i in range(3): m.tuyau(("CasqueJaune", "Corail", "Menthe")[i], [(lambda r, a: (r * math.cos(a), .5 + .3 * k / 20, r * math.sin(a)))(.125 * (1 - k / 20) + .004, i * 2.1 + k * .28) for k in range(20)], .008)
    P.boule(m, "CasqueJaune", (0, .81, 0), (.032, .032, .032), 20, 14); m.tuyau("CasqueJaune", [(.125 * math.cos(i / 24 * TOUR), .502, .125 * math.sin(i / 24 * TOUR)) for i in range(25)], .012)


# ---------- Lunettes ----------

def coeurs(m):
    k = [(16 * math.sin(t) ** 3 / 210, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 210) for t in [i / 24 * TOUR for i in range(24)]]; monture(m, k, "Corail", .009)
    for s in (-1, 1): surface(m, "Velours", lambda u, v, s=s: (lambda t: (lambda x, y: (x, y, devant(x, y, .028)))(s * .112 + 16 * math.sin(t) ** 3 / 210 * v, .262 + (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 210 * v))(u * TOUR), 36, 6, .003, True)


def ski(m):
    forme = lambda t, k: (.205 * k * math.copysign(abs(math.cos(t)) ** .55, math.cos(t)), .268 + .082 * k * math.copysign(abs(math.sin(t)) ** .7, math.sin(t)) - .022 * k * math.exp(-(math.cos(t) * 5) ** 2) * (math.sin(t) < 0) * -1)
    m.tuyau("Blanc", [(lambda p: (p[0], p[1], devant(p[0], p[1], .035)))(forme(i / 40 * TOUR, 1)) for i in range(41)], .02)
    surface(m, "Miroir", lambda u, v: (lambda p: (p[0], p[1], devant(p[0], p[1], .05 + .01 * (1 - v * v))))(forme(u * TOUR, v)), 48, 10, 0, False, (0, 0, 1)); surface(m, "Corail", lambda u, v: (lambda p: (p[0], p[1] - .022 + .05 * v, p[2]))(crane(.5 * u + .5, .5, 0, .012)), 48, 4, .006, False, (0, 0, -1))
    [surface(m, "Corail", lambda u, v, s=s: (lambda x: (s * x, .246 + .05 * v, devant(x, .262, .014 + .012 * (1 - u))))(.2 + .088 * u), 10, 4, .005, False, (s, 0, 1)) for s in (-1, 1)]


def monocle(m):
    pts = [(.112 + .066 * math.cos(i / 24 * TOUR), .262 + .066 * math.sin(i / 24 * TOUR)) for i in range(25)]; m.tuyau(OR, [(x, y, devant(x, y, .03)) for x, y in pts], .0075)
    m.tuyau(OR, [(.176, .25, devant(.176, .25, .03)), (.21, .15, .23), (.22, .05, .18), (.19, -.03, .13)], .0035)


def pixels(m):
    c = .022
    for i, r in enumerate(("XXXXXXXXXXXXXXXXXX", " XooXXXX  XooXXXX ", " XXooXXX  XXooXXX ", "  XXXXX    XXXXX  ", "   XXX      XXX   ")):
        for j, k in enumerate(r):
            if k != " ": x, y = (j - 8.5) * c, .3 - i * c; m.boite("Noir" if k == "X" else "Blanc", (x, y, max(devant(min(.2, abs(x)), .262, .02), .24)), (c, c, .022), 0)


# ---------- Hauts ----------

def blouse(m):
    gaine(m, "Blanc", P.CORPS, .5, 1.1, .024, bas=.016); manches(m, "Blanc", -.36, .019, "Blanc")
    def face(mat, l0, l1, y0, y1, g): surface(m, mat, lambda u, v: (lambda x, y: (lambda c: (x, y, c[1] + (c[3] + g) * math.sqrt(max(0, 1 - (x / (c[2] + g)) ** 2))))(P.courbe(P.CORPS, y)))((u * 2 - 1) * (l0 + (l1 - l0) * v), y0 + (y1 - y0) * v), 16, 20, .003, False, (0, 0, 1))
    face("ToileMarine", .004, .078, .82, 1.09, .0265); m.tuyau("Gris", [(0, y, (lambda c: c[1] + c[3] + .027)(P.courbe(P.CORPS, y))) for y in (.53, .62, .72, .82)], .0028)
    for y in (.76, .67, .58): c = P.courbe(P.CORPS, y); m.cyl("Etiquette", (.018, y, c[1] + c[3] + .026), .009, .006, "z", 16)
    c = P.courbe(P.CORPS, .9); m.boite("Blanc", (.1, .88, .158), (.075, .085, .02), .008, 3); [m.cyl(k, (.082 + i * .017, .93, .166), .0045, .05, "y", 12) for i, k in enumerate(("Bleu", "Corail", "Noir"))]; m.boite("Led", (-.09, .88, .168), (.055, .035, .008), .004)


def bomber(m):
    gaine(m, "TissuHaut", P.CORPS, .57, 1.09, .03); gaine(m, "Noir", P.CORPS, .535, .585, .02, .01, 72, 6); gaine(m, "Noir", P.CORPS, 1.07, 1.115, .024, .012, 56, 5); manches(m, "TissuHaut", -.34, .027, "Noir")
    pts = [(0, y, (lambda c: c[1] + c[3] + .032)(P.courbe(P.CORPS, y))) for y in (.54, .66, .8, .94, 1.04, 1.09)]; m.tuyau("Alu", pts, .0055); m.boite("Alu", (0, .99, pts[4][2] + .005), (.014, .036, .008), .003)
    for s in (-1, 1): m.tuyau("Noir", [(s * .1, .74, .2), (s * .135, .68, .195)], .006)


def maillot(m):
    gaine(m, "TissuHaut", P.CORPS, .56, 1.095, .014, bas=.006); manches(m, "TissuHaut", -.15, .015, "Blanc"); gaine(m, "Blanc", P.CORPS, 1.075, 1.1, .018, .004, 56, 4)
    for x in (-.15, .15): surface(m, "Blanc", lambda u, v, x=x: (lambda y: (lambda c: (x + (u - .5) * .03, y, c[1] + (c[3] + .016) * math.sqrt(max(0, 1 - ((x + (u - .5) * .03) / (c[2] + .016)) ** 2))))(P.courbe(P.CORPS, y)))(.57 + .42 * v), 5, 20, .002, False, (0, 0, 1))
    c = P.courbe(P.CORPS, .82); m.texte("Blanc", "07", (0, .84, c[1] - c[3] - .016), .2, relief=.006); m.boite("Blanc", (-.08, .96, .152), (.03, .036, .008), .008, 3)


def pull(m):
    gaine(m, "TissuHaut", P.CORPS, .56, 1.095, .024); manches(m, "TissuHaut", -.35, .021, "Laine"); gaine(m, "Laine", P.CORPS, .53, .575, .021, .01, 72, 6); gaine(m, "Laine", P.CORPS, 1.06, 1.12, .022, .014, 56, 6)
    for y, n, h in ((.92, 30, .022), (.7, 34, .022)):
        for k in (-1, 1): m.tuyau("Laine", [(lambda c, a: ((c[2] + .03) * math.cos(a), y + k * .04 + h * (1 if i % 2 else -1) * .5, c[1] + (c[3] + .03) * math.sin(a)))(P.courbe(P.CORPS, y), i / (2 * n) * TOUR) for i in range(2 * n + 1)], .0052)
    for i in range(12):
        a = i / 12 * TOUR; c = P.courbe(P.CORPS, .81); p = Vector(((c[2] + .029) * math.cos(a), .81, c[1] + (c[3] + .029) * math.sin(a))); t = Vector((-math.sin(a), 0, math.cos(a)))
        for k in range(3): b = k * math.pi / 3; d = (t * math.cos(b) + Vector((0, 1, 0)) * math.sin(b)) * .03; m.tuyau("Laine", [tuple(p - d), tuple(p + d)], .005)


def short(m):
    gaine(m, "TissuBas", P.CORPS, .405, .585, .013); gaine(m, "Blanc", P.CORPS, .567, .592, .0155, .004, 56, 4); [m.tuyau("Blanc", [(s * .012, .578, .226), (s * .022, .55, .234), (s * .018, .52, .235)], .004) for s in (-1, 1)]
    par_pied(m, lambda s: (gaine(m, "TissuBas", P.JAMBE, -.16, .07, .017, .005, 40, 14, .008), gaine(m, "Blanc", P.JAMBE, -.165, -.148, .027, .004, 40, 3)))


# ---------- Dos ----------

def ailes(m):
    for s in (-1, 1):
        for rang, (n, l, y, z, e) in enumerate(((8, .42, .93, -.215, .05), (7, .3, .95, -.235, .044), (5, .19, .965, -.25, .038))):
            for i in range(n):
                t = i / (n - 1); a = math.radians(62 - 118 * t); o = Vector((s * (.05 + .19 * math.sin(t * 1.4 + .15)), y + .1 * math.cos(t * 2.2) - .03, z)); d = Vector((s * math.cos(a), math.sin(a), -.16)).normalized(); long = l * (1 - .3 * t); x = d.cross(Vector((0, 0, 1))).normalized()
                surface(m, "Plume", lambda u, v: tuple(o + d * long * v + x * (u * 2 - 1) * e * math.sin(math.pi * min(1, .16 + v * .84)) ** .6 + Vector((0, 0, -.014 * (1 - (u * 2 - 1) ** 2) - .05 * v * v))), 8, 12, .005, False, (0, 0, -1))


def reacteur(m):
    m.boite("NoirMetal", (0, .84, -.215), (.2, .28, .06), .02, 4); m.boite("LedCyan", (0, .92, -.248), (.08, .012, .006), .002); m.boite("CasqueJaune", (0, .8, -.25), (.1, .06, .012), .006, 3)
    for s in (-1, 1):
        m.cyl("Alu", (s * .125, .84, -.27), .075, .34, "y", 48, biseau=.01); surface(m, "Corail", lambda u, v, s=s: (s * .125 + .0755 * math.cos(v * 1.57) * math.cos(u * TOUR), 1.0 + .11 * math.sin(v * 1.57), -.27 + .0755 * math.cos(v * 1.57) * math.sin(u * TOUR)), 40, 12, 0, True)
        [m.anneau("NoirMetal", (s * .125, y, -.27), .072, .079, .018, "y", 48) for y in (.74, .94)]; m.cyl("NoirMetal", (s * .125, .645, -.27), .05, .06, "y", 40, r2=.066); m.cyl("FeuBleu", (s * .125, .613, -.27), .046, .006, "y", 32)
        surface(m, "FeuBleu", lambda u, v, s=s: (s * .125 + .04 * (1 - v) * math.cos(u * TOUR), .612 - .14 * v, -.27 + .04 * (1 - v) * math.sin(u * TOUR)), 24, 8, 0, True)
        pts = [(lambda c, x: (s * x, y, c[1] + (c[3] + .03) * math.sqrt(1 - (x / (c[2] + .03)) ** 2)))(P.courbe(P.CORPS, y), .118 - .02 * (y - .68) / .34) for y in (.68, .76, .85, .94, 1.02)]; m.tuyau("NoirMetal", [(s * .13, .68, -.2), (s * .245, .67, 0)] + pts + [(s * .1, 1.09, .02), (s * .095, 1.05, -.1), (s * .09, .95, -.19)], .013)


def guitare(m):
    k = len(m.formes)
    def corps(u, v): a = u * TOUR; y = math.sin(a); r = 1 + .16 * math.cos(2 * a) * -1 + .1 * -y; e = [0, .94, 1, 1, .94, 0][min(5, int(v * 5 + .01))]; return .135 * r * math.cos(a) * e, .175 * y * e * (1.02 if y < 0 else 1), [-.036, -.036, -.028, .028, .036, .036][min(5, int(v * 5 + .01))]
    surface(m, "Corail", corps, 72, 5, 0, True); m.boite("Chene", (0, .33, -.03), (.045, .42, .022), .006, 3); m.boite("Noir", (0, .3, -.043), (.043, .44, .006), .002); m.boite("Chene", (0, .575, -.026), (.075, .11, .02), .012, 3)
    m.boite("Laque", (.02, -.01, -.038), (.13, .16, .005), .02, 3); [m.boite("Alu", (0, y, -.043), (.075, .022, .012), .005, 3) for y in (.045, -.02)]; m.boite("Alu", (0, -.085, -.044), (.08, .02, .012), .004); [m.cyl("Alu", (.055 - i * .004, -.07 - i * .03, -.044), .011, .012, "z", 18) for i in range(2)]
    for i in range(6): m.tuyau("Acier", [(-.0165 + i * .0066, -.085, -.053), (-.0165 + i * .0066, .53, -.05)], .0009); m.cyl("Alu", ((-1) ** i * .046, .545 + i // 2 * .03, -.026), .007, .02, "x", 10)
    t = Matrix.Translation(Vector((-.03, -.25, .76))) @ Matrix.Rotation(math.radians(38), 4, "Y")
    for o in m.formes[k:]: o.data.transform(t)
    c = [(lambda q: (q[2] + .02) and (x, y, q[1] + (q[3] + .024) * math.sqrt(max(.02, 1 - (x / (q[2] + .024)) ** 2))))(P.courbe(P.CORPS, y)) for x, y in ((-.17, .72), (-.09, .8), (0, .89), (.08, .98), (.12, 1.05))]; m.tuyau("Cuir", [(-.13, .66, -.24), (-.235, .68, -.06)] + c + [(.13, 1.09, -.02), (.16, 1.03, -.13), (.22, 1.08, -.24)], .012)


def papillon(m):
    for s in (-1, 1):
        for t, (cx, cy, lx, ly, a) in enumerate(((.25, 1.08, .27, .2, .5), (.2, .74, .2, .15, -.55))):
            for mat, k, z in (("Noir", 1, 0), (("LedCyan", "LedViolette")[t], .86, .005), ("Bleu", .45, .009)):
                for f in (-1, 1): surface(m, mat, lambda u, v, k=k: (lambda q, r: (lambda X, Y: (s * (cx + X * math.cos(a) - Y * math.sin(a)), cy + X * math.sin(a) + Y * math.cos(a), -.2 - .22 * abs(cx + X * math.cos(a) - .03) + f * (z + .0015)))(lx * r * k * math.cos(q), ly * r * k * math.sin(q) * (1 + .3 * math.cos(q))))(u * TOUR, v), 48, 6, 0, False, (0, 0, f))
    P.boule(m, "Noir", (0, .9, -.2), (.03, .2, .03), 20, 18)


OBJETS = {
    "cheveux-courts": (courts, F()), "cheveux-longs": (longs, F()), "cheveux-pics": (pics, F()), "cheveux-couettes": (couettes, F()), "cheveux-chignon": (chignon, F()), "cheveux-crete": (crete, F()), "cheveux-afro": (afro, F()),
    "visage-sourire": (sourire, F()), "visage-joues": (joues, F()), "visage-rousseur": (rousseur, F()), "visage-etoile": (etoile, F()), "visage-moustache": (moustache, F()), "visage-barbe": (barbe, F()),
    "pieds-baskets": (baskets, F()), "pieds-bottes": (bottes, F()), "pieds-mocassins": (mocassins, F()), "pieds-chaussons": (chaussons, F()), "pieds-patins": (patins, F()), "pieds-palmes": (palmes, F()),
    "tete-chef": (toque, F()), "tete-cowboy": (cowboy, F()), "tete-sorcier": (sorcier, F()), "tete-viking": (viking, F()), "tete-oreilles": (oreilles, F()), "tete-aureole": (aureole, F()), "tete-bob": (bob, F()), "tete-fete": (fete, F()),
    "yeux-coeurs": (coeurs, F()), "yeux-ski": (ski, F()), "yeux-monocle": (monocle, F()), "yeux-pixels": (pixels, F()),
    "haut-blouse": (blouse, F()), "haut-bomber": (bomber, F()), "haut-maillot": (maillot, F()), "haut-pull": (pull, F()), "bas-court": (short, F()),
    "dos-ailes": (ailes, F()), "dos-reacteur": (reacteur, F()), "dos-guitare": (guitare, F()), "dos-papillon": (papillon, F()),
}
import vetements
vetements.OBJETS.update(OBJETS); C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (.5, -1.0, .25) if n.startswith("dos") else (.5, 1.0, .25) for n, (f, _) in OBJETS.items()})
TETE = ("cheveux", "visage", "tete", "yeux")


def sur_la_tete(n):
    def f(m):
        porte([])(m); [C.bpy.data.objects.remove(o) for o in m.formes + [o for r in m.rotors[1:] for o in r[2]]]; m.formes.clear(); del m.rotors[1:]; s = C.Modele(); OBJETS[n][0](s); [o.data.transform(Matrix.Translation((0, 0, P.COU[1]))) for o in s.formes]
        m.formes += s.formes; m.rotors += [((c[0], c[1] + P.COU[1], c[2]), a, f) for c, a, f in s.rotors]
    return f


if __name__ == "__main__":
    noms = sys.argv[2:] or list(OBJETS)
    if sys.argv[1] == "modeles":
        for n in noms: C.exporter(n)
        C.ecrire_materiaux()
    elif sys.argv[1] == "vignettes":
        C.PHOTOS = C.Path(__file__).resolve().parents[2] / "Assets/AIIndustry/UI/Images/Vetements"
        for n in noms: C.photo(n)
    else:
        noms = sys.argv[3:] or list(OBJETS); C.PHOTOS = C.Path(sys.argv[2])
        for n in noms: f = sur_la_tete(n) if n.startswith(TETE) else porte([n]); C.COMPOSANTS["porte-" + n] = (f, F()); C.VUES[f] = (.5, -1.0, .25) if n.startswith("dos") else (.4, 1.0, .16); C.photo("porte-" + n)
