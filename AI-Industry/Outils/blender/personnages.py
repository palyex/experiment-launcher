"""Personnage des amis en multijoueur. Même repère que composants.py, mais il regarde vers +Z, comme les objets de Unity.

    python personnages.py modeles
    python personnages.py apercu DOSSIER

Les membres sont des pièces à part (« Rotor ») dont l'origine est l'articulation : tête, bras gauche, bras droit, jambe gauche, jambe droite.
"""
import math, sys
import composants as C  # charge Blender
from mathutils import Vector, noise
from mobilier import surface

F = dict


def lisse(cles, y):
    """Courbe douce passant par les clés (hauteur, valeurs...)."""
    if y <= cles[0][0]: return cles[0][1:]
    for a, b in zip(cles, cles[1:]):
        if y <= b[0]: t = (y - a[0]) / (b[0] - a[0]); t = t * t * (3 - 2 * t); return tuple(p + (q - p) * t for p, q in zip(a[1:], b[1:]))
    return cles[-1][1:]


def volume(m, mat, cles, n=36, k=40, e=2.3, plis=0.0, graine=1, ferme=True):
    """Volume habillé : sections ovales (hauteur, centre x, centre z, demi-largeur, demi-profondeur), avec des plis de tissu."""
    bas, haut = cles[0][0], cles[-1][0]; sg = lambda t: math.copysign(abs(t) ** (2 / e), t); d = Vector((graine * 5.3, 0, graine * 2.1))
    def f(u, v):
        a = u * 2 * math.pi; y = bas + (haut - bas) * v; cx, cz, rx, rz = lisse(cles, y)
        bout = min(1, v * 14, (1 - v) * 14) if ferme else 1; bout = math.sqrt(max(0, 1 - (1 - bout) ** 2)) if ferme else 1
        p = plis * bout * (noise.noise(Vector((math.cos(a) * 1.6, y * 13, math.sin(a) * 1.6)) + d) + 0.5 * noise.noise(Vector((math.cos(a) * 3, y * 30, math.sin(a) * 3)) + d))
        return cx + (rx * bout + p) * sg(math.cos(a)), y, cz + (rz * bout + p) * sg(math.sin(a))
    return surface(m, mat, f, n, k, 0, True)


def boule(m, mat, c, r, n=28, k=18):
    def f(u, v): a, b = u * 2 * math.pi, (v - 0.5) * math.pi; return c[0] + r[0] * math.cos(b) * math.cos(a), c[1] + r[1] * math.sin(b), c[2] + r[2] * math.cos(b) * math.sin(a)
    return surface(m, mat, f, n, k, 0, True)


def ami(m):
    # Buste : sweat à capuche, un peu ample
    volume(m, "PullAmi", [(0.86, 0, 0, 0.158, 0.112), (0.90, 0, 0, 0.172, 0.124), (1.02, 0, 0.004, 0.168, 0.122), (1.22, 0, 0.006, 0.186, 0.126), (1.34, 0, 0, 0.184, 0.112), (1.385, 0, 0, 0.158, 0.1), (1.43, 0, -0.004, 0.11, 0.08), (1.465, 0, -0.004, 0.07, 0.062)], 52, 64, 2.35, 0.006)
    volume(m, "PullAmi", [(0.845, 0, 0, 0.152, 0.108), (0.875, 0, 0, 0.162, 0.115), (0.905, 0, 0, 0.158, 0.112)], 52, 12, 2.35)
    def capuche(u, v): a, b = u * 2 * math.pi, v * 2 * math.pi; r = 0.026 + 0.018 * max(0, -math.sin(a)); R = 0.082 + 0.012 * max(0, -math.sin(a)); return (R + r * math.cos(b)) * math.cos(a), 1.452 + r * 0.95 * math.sin(b) - 0.022 * math.sin(a), -0.008 + (R * 0.92 + r * math.cos(b)) * math.sin(a)
    surface(m, "PullAmi", capuche, 48, 16, 0, True)
    # Poche, cordons, tee-shirt
    def poche(u, v): x = (u - 0.5) * (0.2 - 0.05 * v); return x, 0.93 + v * 0.115, 0.1335 + 0.006 * math.sin(math.pi * u) * math.sin(math.pi * v) - x * x * 1.35 - 0.004 * (1 - v)
    surface(m, "PullAmi", poche, 20, 10, vers=(0, 0, 1)); m.tuyau("PullAmi", [poche(0, 0.02), poche(0, 0.5), poche(0, 1), poche(0.5, 1), poche(1, 1), poche(1, 0.5), poche(1, 0.02)], 0.0032)
    for s in (-1, 1): m.tuyau("Blanc", [(s * 0.03, 1.44, 0.088), (s * 0.034, 1.39, 0.108), (s * 0.03, 1.33, 0.127), (s * 0.034, 1.285, 0.134)], 0.0034); m.cyl("Alu", (s * 0.034, 1.279, 0.1345), 0.0045, 0.016, "y", 14)
    volume(m, "Blanc", [(1.44, 0, 0.004, 0.066, 0.062), (1.478, 0, 0.002, 0.058, 0.055)], 32, 6, 2, 0, 1, False)
    volume(m, "Peau", [(1.42, 0, 0, 0.05, 0.05), (1.56, 0, 0.004, 0.047, 0.05)], 28, 8, 2, 0, 1, False)
    volume(m, "Jean", [(0.80, 0, 0, 0.13, 0.095), (0.84, 0, 0, 0.15, 0.106), (0.875, 0, 0, 0.15, 0.106)], 44, 12, 2.3)

    def piece(centre, dessine):
        avant = len(m.formes); dessine(); formes = m.formes[avant:]; del m.formes[avant:]; m.rotors.append((centre, "x", formes))

    def tete():
        # Origine à la base du crâne. Visage simple et doux, sans chercher à imiter une vraie personne.
        def crane(u, v):
            a, b = u * 2 * math.pi, (v - 0.5) * math.pi; x, y, z = math.cos(b) * math.cos(a), math.sin(b), math.cos(b) * math.sin(a)
            bas = max(0, -y); l = 0.092 * (1 - 0.24 * bas ** 1.5); p = 0.104 * (1 - 0.1 * bas); return x * l, 0.105 + y * 0.128, 0.012 + z * p + 0.012 * bas * max(0, z)
        surface(m, "Peau", crane, 48, 36, 0, True)
        boule(m, "Peau", (0, 0.082, 0.119), (0.0135, 0.0165, 0.017), 20, 14)
        for s in (-1, 1):
            boule(m, "Peau", (s * 0.092, 0.092, 0.004), (0.012, 0.026, 0.018), 18, 14); boule(m, "Oeil", (s * 0.034, 0.112, 0.1035), (0.0105, 0.0145, 0.007), 20, 14); boule(m, "Blanc", (s * 0.034 + 0.0035, 0.1175, 0.1098), (0.0028, 0.0032, 0.0014), 10, 8)
            m.tuyau("Cheveux", [(s * 0.02, 0.1385, 0.1075), (s * 0.034, 0.1425, 0.1045), (s * 0.05, 0.1385, 0.096)], 0.0036)
        m.tuyau("Levre", [(-0.023, 0.052, 0.1035), (-0.011, 0.0465, 0.1095), (0, 0.045, 0.1112), (0.011, 0.0465, 0.1095), (0.023, 0.052, 0.1035)], 0.0024)
        # Cheveux : une coque épaisse et des mèches qui partent sur le côté
        def coque(u, v):
            a = u * 2 * math.pi; devant = max(0, math.sin(a)); lim = -0.42 + 0.95 * devant ** 0.7 + 0.1 * abs(math.cos(a)) ** 6
            b = lim + (math.pi / 2 - lim) * v; q = 1.075 + 0.05 * math.sin(math.pi * min(1, v * 1.4)) + 0.018 * noise.noise(Vector((math.cos(a) * 5, b * 2, math.sin(a) * 5)))
            return math.cos(b) * math.cos(a) * 0.092 * q, 0.105 + math.sin(b) * 0.128 * q, 0.01 + math.cos(b) * math.sin(a) * 0.104 * q
        calotte = surface(m, "Cheveux", coque, 64, 26, 0, True); haut = max(calotte.data.polygons, key=lambda p: p.center.z)
        if haut.normal.z < 0: calotte.data.flip_normals()
        for i in range(11):
            t = i / 10; x = -0.07 + t * 0.135; h = 0.2 + 0.018 * math.sin(math.pi * t); ln = 0.056 + 0.012 * math.sin(i * 2.3)
            def meche(u, v, x=x, h=h, ln=ln, t=t):
                a = u * 2 * math.pi; r = 0.0175 * math.sin(math.pi * min(1, 0.22 + 0.78 * v)) ** 0.7 * (1 - 0.35 * v)
                return x + 0.034 * v * v + r * math.cos(a), h + 0.014 * math.sin(math.pi * v) - ln * v * v + r * 0.55 * math.sin(a), 0.045 + 0.074 * math.sin(v * math.pi / 2) * (1 - 0.22 * abs(t - 0.5)) + r * 0.6 * math.sin(a)
            surface(m, "Cheveux", meche, 14, 14, 0, True)
    piece((0, 1.505, 0.002), tete)

    def bras(s):
        def f():
            volume(m, "PullAmi", [(-0.50, s * 0.03, 0.022, 0.04, 0.042), (-0.44, s * 0.028, 0.016, 0.047, 0.05), (-0.26, s * 0.02, 0, 0.051, 0.055), (-0.12, s * 0.008, 0, 0.055, 0.059), (-0.03, -s * 0.004, 0, 0.056, 0.06), (0.012, -s * 0.026, 0, 0.044, 0.054), (0.036, -s * 0.05, 0, 0.026, 0.04)], 32, 54, 2.1, 0.006, 3 + s)
            volume(m, "PullAmi", [(-0.53, s * 0.031, 0.026, 0.034, 0.037), (-0.51, s * 0.031, 0.024, 0.037, 0.04), (-0.485, s * 0.03, 0.021, 0.035, 0.038)], 28, 8, 2.1)
            boule(m, "Peau", (s * 0.031, -0.575, 0.034), (0.026, 0.05, 0.036), 22, 16)
            for i in range(4): m.tuyau("Peau", [(s * 0.034, -0.6, 0.058 - i * 0.0165), (s * 0.03, -0.63, 0.062 - i * 0.0165), (s * 0.014, -0.651, 0.06 - i * 0.0155)], 0.0088)
            m.tuyau("Peau", [(s * 0.024, -0.565, 0.062), (s * 0.012, -0.59, 0.078), (s * 0.004, -0.615, 0.078)], 0.0098)
        return f
    piece((-0.196, 1.352, 0), bras(-1)); piece((0.196, 1.352, 0), bras(1))

    def jambe(s):
        def f():
            volume(m, "Jean", [(-0.775, 0, 0.004, 0.056, 0.064), (-0.7, 0, 0, 0.058, 0.066), (-0.42, 0, 0.008, 0.063, 0.068), (-0.14, 0, 0.002, 0.079, 0.088), (0.0, 0, 0, 0.082, 0.098), (0.045, 0, 0, 0.074, 0.09)], 36, 60, 2.2, 0.006, 8 + s)
            volume(m, "Jean", [(-0.79, 0, 0.004, 0.058, 0.066), (-0.765, 0, 0.004, 0.0615, 0.0695), (-0.74, 0, 0.004, 0.0595, 0.0675)], 36, 8, 2.2)
            # Basket
            def tige(u, v): a = u * 2 * math.pi; q = 1 - v; L = 0.066 + 0.068 * q ** 0.6; avance = 0.05 * q ** 0.8; return (0.044 + 0.006 * q) * math.cos(a) * (1 - 0.12 * max(0, math.sin(a)) * q), -0.852 + 0.09 * v ** 0.9, avance + L * math.sin(a)
            surface(m, "Blanc", tige, 40, 14, 0, True)
            def semelle(u, v): a, b = u * 2 * math.pi, (v - 0.5) * math.pi; c = max(0, math.cos(b)) ** 0.2; return 0.053 * c * math.cos(a) * (1 - 0.1 * max(0, math.sin(a))), -0.862 + 0.017 * math.sin(b), 0.05 + 0.139 * c * math.sin(a)
            surface(m, "Etiquette", semelle, 44, 12, 0, True)
            m.boite("PullAmi", (0, -0.815, -0.064), (0.02, 0.034, 0.012), 0.004, 3)
            for i in range(4): m.tuyau("Etiquette", [(-0.026, -0.806 - i * 0.011, 0.075 + i * 0.017), (0, -0.79 - i * 0.0115, 0.079 + i * 0.0175), (0.026, -0.806 - i * 0.011, 0.075 + i * 0.017)], 0.0034)
        return f
    piece((-0.082, 0.88, 0), jambe(-1)); piece((0.082, 0.88, 0), jambe(1))


OBJETS = {"ami": (ami, F())}
C.COMPOSANTS.update(OBJETS)
C.VUES[ami] = (0.5, 1.0, 0.18)

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in OBJETS: C.photo(n)
