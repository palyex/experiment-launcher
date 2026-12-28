"""Vêtements des joueurs, dessinés sur le bonhomme de personnages.py, et mobilier du magasin.

    python vetements.py modeles [identifiant...]
    python vetements.py apercu DOSSIER [identifiant...]   -> chaque vêtement porté

Un haut a deux « Rotor » (manches gauche et droite), un bas aussi (jambes) : Unity les accroche aux membres.
Chapeaux et lunettes partent du cou, comme la tête. « TissuHaut » et « TissuBas » prennent la couleur choisie.
"""
import math, sys
import bpy
import composants as C  # charge Blender
import personnages as P
from mobilier import surface

F = dict
OR = "Or"


def gaine(m, mat, cles, y0, y1, gonfle, e=0.006, n=56, k=26, bas=0.0):
    """Tissu qui suit un profil du corps entre deux hauteurs. « bas » : évasement en bas."""
    def f(u, v):
        a = u * 2 * math.pi; y = y0 + (y1 - y0) * v; cx, cz, rx, rz = P.courbe(cles, y); g = gonfle + bas * (1 - v) ** 3
        return cx + (rx + g) * math.cos(a), y, cz + (rz + g) * math.sin(a)
    return surface(m, mat, f, n, k, e, True)


def membre(m, centre, dessine):
    avant = len(m.formes); dessine(); formes = m.formes[avant:]; del m.formes[avant:]; m.rotors.append((centre, "x", formes))


def manches(m, mat, y0, gonfle, poignet=None):
    for s in (-1, 1):
        def f():
            gaine(m, mat, P.forme_bras(s), y0, 0.03, gonfle, 0.005, 36, 20)
            if poignet: gaine(m, poignet, P.forme_bras(s), y0 - 0.02, y0 + 0.02, gonfle + 0.003, 0.004, 36, 4)
        membre(m, (s * P.EPAULE[0], P.EPAULE[1], 0), f)


def tshirt(m):
    gaine(m, "TissuHaut", P.CORPS, 0.56, 1.095, 0.013, bas=0.006); manches(m, "TissuHaut", -0.17, 0.014)


def sweat(m):
    gaine(m, "TissuHaut", P.CORPS, 0.55, 1.1, 0.024); gaine(m, "TissuHaut", P.CORPS, 0.52, 0.575, 0.02, 0.008, 56, 5); manches(m, "TissuHaut", -0.36, 0.02, "TissuHaut")
    # Capuche posée sur les épaules, poche kangourou et cordons
    surface(m, "TissuHaut", lambda u, v: (lambda a, b: ((0.135 + 0.05 * math.cos(b)) * math.cos(a), 1.075 - 0.035 * math.sin(a) + (0.045 + 0.03 * max(0, -math.sin(a))) * math.sin(b), (0.125 + (0.05 + 0.03 * max(0, -math.sin(a))) * math.cos(b)) * math.sin(a) - 0.015))(u * 6.28318, v * 6.28318), 48, 18, 0, True)
    def poche(u, v): x = (u * 2 - 1) * (0.115 - 0.03 * v); y = 0.6 + 0.12 * v; cx, cz, rx, rz = P.courbe(P.CORPS, y); return x, y, cz + (rz + 0.03) * math.sqrt(1 - (x / (rx + 0.03)) ** 2)
    surface(m, "TissuHaut", poche, 18, 8, 0.008, False, (0, 0, 1))
    for s in (-1, 1): m.tuyau("CableBlanc", [(s * 0.045, 1.045, 0.15), (s * 0.05, 0.97, 0.177), (s * 0.046, 0.9, 0.195)], 0.005)


def gilet(m):
    gaine(m, "GiletFluo", P.CORPS, 0.56, 1.085, 0.02)
    for y in (0.64, 0.76): gaine(m, "BandeReflet", P.CORPS, y - 0.018, y + 0.018, 0.0265, 0.003, 56, 4)
    for s in (-1, 1):
        def bretelle(u, v): y = 0.76 + 0.3 * v; x = s * (0.105 - 0.01 * v) + (u - 0.5) * 0.036; cx, cz, rx, rz = P.courbe(P.CORPS, y); return x, y, cz + (rz + 0.0265) * math.sqrt(max(0, 1 - (x / (rx + 0.0265)) ** 2))
        surface(m, "BandeReflet", bretelle, 5, 16, 0.003, False, (0, 0, 1))
    m.tuyau("Noir", [(0, y, (lambda c: c[1] + c[3] + 0.024)(P.courbe(P.CORPS, y))) for y in (0.57, 0.7, 0.85, 1.0, 1.05)], 0.004)
    for s in (-1, 1): membre(m, (s * P.EPAULE[0], P.EPAULE[1], 0), lambda: gaine(m, "GiletFluo", P.forme_bras(s), -0.05, 0.03, 0.017, 0.005, 36, 8))


def costume(m):
    gaine(m, "TissuHaut", P.CORPS, 0.53, 1.1, 0.021, bas=0.01); manches(m, "TissuHaut", -0.36, 0.017, "Blanc")
    def plastron(mat, h, large, g, bas):   # chemise en V puis cravate
        def f(u, v): y = bas + (h - bas) * v; x = (u * 2 - 1) * large(v); cx, cz, rx, rz = P.courbe(P.CORPS, y); return x, y, cz + (rz + g) * math.sqrt(max(0, 1 - (x / (rx + g)) ** 2))
        surface(m, mat, f, 16, 20, 0.003, False, (0, 0, 1))
    plastron("Blanc", 1.09, lambda v: 0.004 + 0.075 * v, 0.0225, 0.8); plastron("Velours", 1.055, lambda v: 0.022 - 0.01 * v if v > 0.1 else 0.002 + 0.2 * v, 0.027, 0.77); m.boite("Velours", (0, 1.055, 0.152), (0.034, 0.03, 0.02), 0.007, 3)
    for y in (0.75, 0.68): c = P.courbe(P.CORPS, y); m.cyl(OR, (0, y, c[1] + c[3] + 0.023), 0.009, 0.007, "z", 16, biseau=0.002)
    c = P.courbe(P.CORPS, 0.92); m.boite("Blanc", (0.1, 0.93, c[3] + 0.0 - 0.005), (0.04, 0.016, 0.012), 0.003)


def bas(m):
    gaine(m, "TissuBas", P.CORPS, 0.405, 0.585, 0.012); gaine(m, "Cuir", P.CORPS, 0.565, 0.592, 0.0145, 0.004, 56, 4); m.boite("Alu", (0, 0.579, 0.224), (0.036, 0.026, 0.008), 0.003, 3)
    for s in (-1, 1):
        def f(): gaine(m, "TissuBas", P.JAMBE, -0.405, 0.07, 0.012, 0.005, 40, 20); gaine(m, "TissuBas", P.JAMBE, -0.41, -0.375, 0.0165, 0.004, 40, 4)
        membre(m, (s * P.HANCHE[0], P.HANCHE[1], 0), f)


# ---------- Tête ----------

def crane(u, v0, v, g):
    """Point du crâne gonflé de g : v de v0 (bord du chapeau) à 1 (sommet)."""
    a, b = u * 2 * math.pi, (v0 + (1 - v0) * v - 0.5) * math.pi; return (0.292 + g) * math.cos(b) * math.cos(a), 0.262 + (0.268 + g) * math.sin(b), (0.262 + g) * math.cos(b) * math.sin(a)


def calotte(m, mat, v0, g, e=0.008): surface(m, mat, lambda u, v: crane(u, v0, v, g), 56, 22, e, True)


def casquette(m):
    calotte(m, "Corail", 0.64, 0.012); m.cyl("Corail", (0, 0.545, 0), 0.016, 0.014, "y", 20, biseau=0.004)
    def visiere(u, v): a = math.radians(28 + 124 * u); r = v; x, y, z = crane(a / 6.28318, 0.64, 0, 0.012); k = math.sin(math.pi * u) ** 0.5; return x * (1 + 0.1 * r * k), y - 0.004 - 0.05 * r * r * k, z + 0.2 * r * k
    surface(m, "Corail", visiere, 28, 10, 0.012, False, (0, 1, 0)); x, y, z = crane(0.25, 0.7, 0.15, 0.02); m.boite("Etiquette", (0, y, z - 0.004), (0.09, 0.055, 0.014), 0.006, 3)


def bonnet(m):
    calotte(m, "ToileMarine", 0.62, 0.02, 0.01)
    for i in range(44): a = i / 44; m.tuyau("ToileMarine", [crane(a, 0.605, 0, 0.034), crane(a, 0.66, 0, 0.036), crane(a, 0.7, 0, 0.034)], 0.013)
    P.boule(m, "ToileBlanche", (0, 0.6, 0), (0.062, 0.06, 0.062), 24, 16)


def casque_audio(m):
    m.tuyau("NoirMetal", [(0.33 * math.cos(a), 0.29 + 0.31 * math.sin(a), 0) for a in [math.radians(4 + 172 * i / 12) for i in range(13)]], 0.016); m.tuyau("Noir", [(0.31 * math.cos(a), 0.29 + 0.295 * math.sin(a), 0) for a in [math.radians(50 + 80 * i / 8) for i in range(9)]], 0.026)
    for s in (-1, 1): m.cyl("Noir", (s * 0.3, 0.27, 0), 0.085, 0.06, "x", 40, biseau=0.02); m.cyl("NoirMetal", (s * 0.34, 0.27, 0), 0.075, 0.03, "x", 40, biseau=0.01); m.anneau("LedCyan", (s * 0.356, 0.27, 0), 0.05, 0.058, 0.004, "x", 40)


def casque_chantier(m):
    calotte(m, "CasqueJaune", 0.63, 0.03, 0.01)
    def bord(u, v): a = u * 6.28318; x, y, z = crane(u, 0.63, 0, 0.03); k = 0.03 + 0.05 * max(0, math.sin(a)) ** 2; r = math.hypot(x, z); return x * (1 + k * v / r), y - 0.012 * v, z * (1 + k * v / r)
    surface(m, "CasqueJaune", bord, 56, 5, 0.012, True)
    for d in (-0.07, 0, 0.07): m.tuyau("CasqueJaune", [(d * 0.9, *(lambda b: (0.262 + 0.3 * math.sin(b), 0.294 * math.cos(b)))(math.radians(40 + 100 * i / 10))) for i in range(11)], 0.016 if d else 0.022)


def haut_de_forme(m):
    m.cyl("Laque", (0, 0.45, 0), 0.31, 0.018, "y", 56, biseau=0.006); surface(m, "Laque", lambda u, v: ((0.215 + 0.03 * abs(v * 2 - 1) ** 2) * math.cos(u * 6.28318), 0.45 + 0.33 * v, (0.205 + 0.03 * abs(v * 2 - 1) ** 2) * math.sin(u * 6.28318)), 56, 12, 0.006, True)
    m.cyl("Laque", (0, 0.782, 0), 0.243, 0.012, "y", 56, biseau=0.005); m.cyl("Velours", (0, 0.488, 0), 0.241, 0.06, "y", 56)


def couronne(m):
    def f(u, v): a = u * 6.28318; p = abs((u * 8) % 1 - 0.5) * 2; return (0.235 + 0.018 * v) * math.cos(a), 0.415 + (0.075 + 0.115 * p) * v, (0.215 + 0.018 * v) * math.sin(a)
    surface(m, OR, f, 96, 8, 0.012, True); m.anneau(OR, (0, 0.42, 0), 0.215, 0.248, 0.03, "y", 56)
    for i in range(8):
        a = (i / 8) * 6.28318; P.boule(m, OR, (0.253 * math.cos(a), 0.612, 0.233 * math.sin(a)), (0.017,) * 3, 16, 10); a += math.pi / 8; P.boule(m, ("Velours", "Bleu", "Vert")[i % 3], (0.25 * math.cos(a), 0.455, 0.23 * math.sin(a)), (0.017, 0.02, 0.017), 16, 10)
    def coiffe(u, v): a, b = u * 6.28318, v * math.pi / 2; return 0.215 * math.cos(b) * math.cos(a), 0.44 + 0.13 * math.sin(b), 0.197 * math.cos(b) * math.sin(a)
    surface(m, "Velours", coiffe, 48, 12, 0, True)


def devant(x, y, g):
    """Profondeur du visage en (x, y)."""
    dy = (y - 0.262) / 0.268; return 0.262 * math.sqrt(max(0.05, 1 - dy * dy - (x / 0.292) ** 2)) + g


def monture(m, forme, mat, r=0.007, y=0.262):
    for s in (-1, 1):
        pts = [(s * 0.112 + dx, y + dy, devant(s * 0.112 + dx, y + dy, 0.03)) for dx, dy in forme]; m.tuyau(mat, pts + [pts[0]], r)
        m.tuyau(mat, [(s * 0.186, y + 0.02, devant(0.186, y, 0.03)), (s * 0.27, y + 0.025, 0.14), (s * 0.3, y + 0.02, 0.02), (s * 0.297, y, -0.03)], r)
    m.tuyau(mat, [(-0.04, y + 0.015, devant(0.04, y, 0.03)), (0, y + 0.028, devant(0, y, 0.032)), (0.04, y + 0.015, devant(0.04, y, 0.03))], r)


def lunettes_rondes(m): monture(m, [(0.072 * math.cos(i * math.pi / 8), 0.068 * math.sin(i * math.pi / 8)) for i in range(16)], "Bronze")


def lunettes_soleil(m):
    monture(m, [(-0.074, 0.044), (0, 0.05), (0.076, 0.046), (0.074, 0), (0.05, -0.05), (0, -0.06), (-0.05, -0.05), (-0.074, 0)], "Noir", 0.009)
    for s in (-1, 1): surface(m, "Laque", lambda u, v, s=s: (lambda x, y: (x, y, devant(x, y, 0.028)))(s * 0.112 + 0.074 * v * math.cos(u * 6.28318), 0.258 + 0.052 * v * math.sin(u * 6.28318)), 28, 6, 0.003, True)


def casque_virtuel(m):
    def f(u, v): p = lambda a, e: math.copysign(abs(a) ** e, a); a, b = u * 6.28318, (v - 0.5) * math.pi; return 0.235 * p(math.cos(b), 0.35) * p(math.cos(a), 0.4), 0.27 + 0.095 * p(math.sin(b), 0.5), 0.2 + 0.125 * p(math.cos(b), 0.35) * p(math.sin(a), 0.4)
    surface(m, "Blanc", f, 56, 28, 0, True); m.boite("Laque", (0, 0.27, 0.322), (0.36, 0.13, 0.02), 0.035, 4); m.boite("LedCyan", (0, 0.27, 0.3335), (0.2, 0.008, 0.002), 0.001)
    surface(m, "Noir", lambda u, v: (lambda p: (p[0], p[1] - 0.02 + 0.05 * v, p[2]))(crane(0.5 * u - 0.5 + 0.0, 0.5, 0, 0.012)), 40, 4, 0.006, False, (0, 0, -1))


# ---------- Dos ----------

def sac(m):
    m.boite("ToileMoutarde", (0, 0.8, -0.265), (0.29, 0.36, 0.16), 0.055, 5); m.boite("ToileMoutarde", (0, 0.72, -0.355), (0.21, 0.15, 0.06), 0.025, 4); m.boite("Cuir", (0, 0.9, -0.33), (0.26, 0.1, 0.05), 0.02, 4); m.boite(OR, (0, 0.85, -0.36), (0.03, 0.03, 0.012), 0.003)
    m.tuyau("Cuir", [(-0.05, 0.98, -0.25), (-0.03, 1.03, -0.25), (0.03, 1.03, -0.25), (0.05, 0.98, -0.25)], 0.01)
    for s in (-1, 1):
        pts = []
        for y in (0.68, 0.76, 0.85, 0.94, 1.02): c = P.courbe(P.CORPS, y); x = 0.118 - 0.02 * (y - 0.68) / 0.34; pts.append((s * x, y, c[1] + (c[3] + 0.03) * math.sqrt(1 - (x / (c[2] + 0.03)) ** 2)))
        m.tuyau("Cuir", [(s * 0.16, 0.66, -0.17), (s * 0.245, 0.67, 0.0)] + pts + [(s * 0.1, 1.09, 0.02), (s * 0.095, 1.05, -0.1), (s * 0.09, 0.97, -0.2)], 0.014)


def cape(m):
    def f(u, v): a = math.pi * (1.0 + u); r = 0.17 + 0.17 * v + 0.012 * math.sin(u * 40) * v; return r * 1.12 * math.cos(a), 1.075 - 0.82 * v, (0.13 + 0.17 * v + 0.014 * math.sin(u * 40 + 1) * v) * math.sin(a) - 0.02
    surface(m, "Velours", f, 72, 24, 0.008); m.tuyau(OR, [(-0.18, 1.07, -0.01), (-0.1, 1.045, 0.13), (0, 1.03, 0.165), (0.1, 1.045, 0.13), (0.18, 1.07, -0.01)], 0.01); m.cyl(OR, (0, 1.03, 0.17), 0.024, 0.014, "z", 24, biseau=0.004)


# ---------- Mobilier du magasin ----------

def portant(m, teintes=("ToileMarine", "ToileMoutarde", "ToileBlanche", "Corail", "Menthe", "ToileGrise"), graine=0):
    """Portant chargé de hauts sur cintres, 1,5 m de large."""
    for s in (-1, 1): m.tuyau("NoirMetal", [(s * 0.74, 0.02, -0.24), (s * 0.74, 0.03, 0.24)], 0.014); m.cyl("NoirMetal", (s * 0.74, 0.72, 0), 0.014, 1.42, "y", 16)
    m.cyl("NoirMetal", (0, 1.42, 0), 0.014, 1.5, "x", 16); m.cyl("NoirMetal", (0, 0.2, 0), 0.01, 1.48, "x", 12)
    for i in range(13):
        x = -0.62 + i * 0.103; t = teintes[(i * 5 // 2 + graine) % len(teintes)]; long = 0.62 + 0.05 * ((i * 7) % 3)
        m.tuyau("Acier", [(x, 1.455, 0), (x, 1.44, 0.016), (x, 1.4, 0.0), (x, 1.375, 0)], 0.003); m.tuyau("BoisClair", [(x, 1.325, -0.2), (x, 1.375, 0), (x, 1.325, 0.2)], 0.009)
        surface(m, t, lambda u, v, x=x: (lambda a: (x + (0.022 + 0.012 * v) * math.cos(a) + 0.006 * math.sin(a * 5 + i) * v, 1.35 - long * v - 0.05 * abs(math.sin(a)) ** 2 * (1 - v), (0.215 - 0.03 * math.sin(v * 3.14)) * math.sin(a)))(u * 6.28318), 28, 12, 0, True)
        for s in (-1, 1): m.tuyau(t, [(x, 1.31, s * 0.18), (x, 1.2, s * 0.25), (x + 0.008, 0.96, s * 0.255)], 0.03)


def comptoir(m):
    m.boite("Chene", (0, 0.5, 0), (2.0, 0.96, 0.6), 0.012, 3); m.boite("Laque", (0, 1.0, 0), (2.08, 0.05, 0.68), 0.012, 3); [m.boite("BoisClair", (-0.9 + i * 0.15, 0.5, 0.306), (0.05, 0.86, 0.02), 0.006) for i in range(13)]
    m.boite("Noir", (-0.55, 1.04, 0), (0.24, 0.02, 0.18), 0.008); m.boite("NoirMetal", (-0.55, 1.16, 0.02), (0.36, 0.24, 0.022), 0.01, 3); m.boite("Led", (-0.55, 1.16, 0.006), (0.32, 0.2, 0.002), 0.001); m.boite("Blanc", (0.5, 1.06, 0.05), (0.34, 0.07, 0.26), 0.01); m.boite("ToileMarine", (0.5, 1.11, 0.05), (0.32, 0.05, 0.24), 0.02, 3)


def miroir(m):
    m.boite("Chene", (0, 1.05, 0), (1.06, 2.1, 0.06), 0.015, 3); m.boite("Miroir", (0, 1.05, 0.031), (0.94, 1.98, 0.004), 0)


def etagere(m):
    for y in (0.35, 0.85, 1.35, 1.85): m.boite("Chene", (0, y, 0), (1.5, 0.035, 0.34), 0.006)
    for s in (-1, 1): m.boite("NoirMetal", (s * 0.74, 0.98, 0), (0.03, 1.94, 0.34), 0.005)
    for i, (t, y) in enumerate([("ToileMarine", 0.37), ("ToileRouille", 0.37), ("ToileGrise", 0.37), ("Menthe", 0.37)]):
        for j in range(4): m.boite(t, (-0.52 + i * 0.35, y + 0.03 + j * 0.05, 0.01), (0.27, 0.046, 0.26), 0.018, 3)


def socle(m): m.cyl("Blanc", (0, 0.06, 0), 0.42, 0.12, "y", 56, biseau=0.012); m.anneau("Led", (0, 0.015, 0), 0.4, 0.424, 0.01, "y", 56)


def enseigne(m):
    m.boite("Laque", (0, 0, 0.03), (4.6, 0.86, 0.06), 0.02, 3); m.texte("Lanterne", "FIL ROUGE", (0, 0.03, -0.004), 0.62, relief=0.02); m.tuyau("LedRouge", [(-2.1, -0.32, -0.01), (0, -0.36, -0.01), (2.1, -0.32, -0.01)], 0.012)


OBJETS = {
    "haut-tshirt": (tshirt, F()), "haut-sweat": (sweat, F()), "haut-gilet": (gilet, F()), "haut-costume": (costume, F()), "bas": (bas, F()),
    "tete-casquette": (casquette, F()), "tete-bonnet": (bonnet, F()), "tete-casque-audio": (casque_audio, F()), "tete-chantier": (casque_chantier, F()), "tete-haut-de-forme": (haut_de_forme, F()), "tete-couronne": (couronne, F()),
    "yeux-rondes": (lunettes_rondes, F()), "yeux-soleil": (lunettes_soleil, F()), "yeux-virtuel": (casque_virtuel, F()), "dos-sac": (sac, F()), "dos-cape": (cape, F()),
}
MOBILIER = {"magasin-portant-1": (portant, F()), "magasin-portant-2": (portant, F(teintes=("ToileRouille", "ToileBlanche", "Vert", "Nuit", "Rose"), graine=2)), "magasin-comptoir": (comptoir, F()), "magasin-miroir": (miroir, F()), "magasin-etagere": (etagere, F()), "magasin-socle": (socle, F()), "magasin-enseigne": (enseigne, F())}


def porte(noms):
    """Aperçu : le bonhomme habillé."""
    def f(m):
        P.ami(m); from mathutils import Matrix
        for n in noms:
            sous = C.Modele(); OBJETS[n][0](sous, **OBJETS[n][1])
            if n.startswith(("tete", "yeux")): [o.data.transform(Matrix.Translation((0, 0, P.COU[1]))) for o in sous.formes]
            m.formes += sous.formes; m.rotors += sous.rotors
    return f


C.COMPOSANTS.update(OBJETS); C.COMPOSANTS.update(MOBILIER)
C.VUES.update({f: (0.5, -1.0, 0.3) for f, _ in MOBILIER.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or [*OBJETS, *MOBILIER]: C.exporter(n)
        C.ecrire_materiaux()
    elif sys.argv[1] == "vignettes":   # une image par article du magasin, nommée comme dans AvatarCatalog
        C.PHOTOS = C.Path(__file__).resolve().parents[2] / "Assets/AIIndustry/UI/Images/Vetements"
        for n in OBJETS:
            C.VUES[OBJETS[n][0]] = (0.55, 1.0, 0.22) if "dos" not in n else (0.55, -1.0, 0.22)
            if n != "bas": C.photo(n); continue
            for nom, teinte in {"jean": (58, 84, 130), "noir": (36, 37, 42), "beige": (196, 172, 132), "rouge": (176, 40, 42)}.items():
                C.MATERIAUX["TissuBas"] = (teinte, 0.0, 0.88, 0); C.COMPOSANTS["bas-" + nom] = OBJETS[n]; C.photo("bas-" + nom)
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:]:   # « a+b » : plusieurs vêtements ensemble
            if n not in MOBILIER: C.COMPOSANTS[n] = (porte(n.split("+")), F()); C.VUES[C.COMPOSANTS[n][0]] = (0.6, 1.0, 0.18) if "dos" not in n else (0.6, -1.0, 0.2)
            C.photo(n)
