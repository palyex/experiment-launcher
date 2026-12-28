"""Personnage des amis en multijoueur. Même repère que composants.py, mais il regarde vers +Z, comme les objets de Unity.

    python personnages.py modeles
    python personnages.py apercu DOSSIER

Les membres sont des pièces à part (« Rotor ») dont l'origine est l'articulation : tête, bras gauche, bras droit, jambe gauche, jambe droite.
"""
import math, sys
import composants as C  # charge Blender
from mobilier import surface

F = dict


def boule(m, mat, c, r, n=28, k=18):
    def f(u, v): a, b = u * 2 * math.pi, (v - 0.5) * math.pi; return c[0] + r[0] * math.cos(b) * math.cos(a), c[1] + r[1] * math.sin(b), c[2] + r[2] * math.cos(b) * math.sin(a)
    return surface(m, mat, f, n, k, 0, True)


# Profils : hauteur, centre x, centre z, demi-largeur, demi-profondeur. Les vêtements (vetements.py) les suivent.
CORPS = [(0.40, 0, 0, 0.0, 0.0), (0.412, 0, 0, 0.10, 0.09), (0.45, 0, 0.002, 0.172, 0.15), (0.53, 0, 0.008, 0.222, 0.196), (0.64, 0, 0.012, 0.236, 0.21), (0.78, 0, 0.008, 0.218, 0.188), (0.92, 0, 0.002, 0.194, 0.156), (1.03, 0, 0, 0.166, 0.13), (1.10, 0, 0, 0.125, 0.105), (1.14, 0, 0, 0.06, 0.055), (1.15, 0, 0, 0.0, 0.0)]
JAMBE = [(-0.44, 0, 0, 0.055, 0.055), (-0.40, 0, 0, 0.078, 0.08), (-0.30, 0, 0, 0.079, 0.082), (-0.12, 0, 0, 0.09, 0.096), (0.02, 0, 0, 0.098, 0.105), (0.08, 0, 0, 0.0, 0.0)]
EPAULE, HANCHE, COU = (0.148, 0.985, 0), (0.105, 0.48, 0), (0, 1.085, 0)


def forme_bras(s): return [(-0.46, s * 0.115, 0.02, 0.0, 0.0), (-0.452, s * 0.115, 0.02, 0.036, 0.042), (-0.41, s * 0.112, 0.02, 0.06, 0.067), (-0.35, s * 0.1, 0.015, 0.06, 0.065), (-0.28, s * 0.084, 0.008, 0.052, 0.055), (-0.15, s * 0.046, 0, 0.053, 0.056), (-0.03, 0, 0, 0.056, 0.06), (0.03, -s * 0.034, 0, 0.034, 0.04), (0.045, -s * 0.045, 0, 0.0, 0.0)]


def goutte(m, cles, n=44, k=48):
    """Volume lisse fermé en dôme aux deux bouts : (hauteur, centre x, centre z, demi-largeur, demi-profondeur)."""
    bas, haut = cles[0][0], cles[-1][0]
    def f(u, v):
        a = u * 2 * math.pi; y = bas + (haut - bas) * (0.5 - 0.5 * math.cos(math.pi * v)); cx, cz, rx, rz = courbe(cles, y); return cx + rx * math.cos(a), y, cz + rz * math.sin(a)
    return surface(m, "PullAmi", f, n, k, 0, True)

def courbe(cles, y):
    # Catmull-Rom : pas de cassure entre deux clés, contrairement à des paliers
    i = max(0, min(len(cles) - 2, next((i for i in range(len(cles) - 1) if y <= cles[i + 1][0]), len(cles) - 2)))
    p = [cles[max(0, i - 1)], cles[i], cles[i + 1], cles[min(len(cles) - 1, i + 2)]]; t = max(0, min(1, (y - p[1][0]) / (p[2][0] - p[1][0]))); h = p[2][0] - p[1][0]; sortie = []
    for j in range(1, 5):
        pente = lambda q, r: (r[j] - q[j]) / (r[0] - q[0]) if r[0] != q[0] else 0
        m1, m2 = pente(p[0], p[2]) * h, pente(p[1], p[3]) * h; t2, t3 = t * t, t * t * t
        sortie.append(max(0.0, (2 * t3 - 3 * t2 + 1) * p[1][j] + (t3 - 2 * t2 + t) * m1 + (3 * t2 - 2 * t3) * p[2][j] + (t3 - t2) * m2) if j > 2 else (2 * t3 - 3 * t2 + 1) * p[1][j] + (t3 - 2 * t2 + t) * m1 + (3 * t2 - 2 * t3) * p[2][j] + (t3 - t2) * m2)
    return sortie


def ami(m):
    """Bonhomme tout rond, d'une seule couleur : celle du joueur. Grosse tête, corps en goutte, moufles et petits pieds."""
    goutte(m, CORPS, 56, 72)

    def piece(centre, dessine):
        avant = len(m.formes); dessine(); formes = m.formes[avant:]; del m.formes[avant:]; m.rotors.append((centre, "x", formes))

    def tete():
        # Plus large que haute, joues basses. Origine à la base du cou.
        def crane(u, v):
            a, b = u * 2 * math.pi, (v - 0.5) * math.pi; y = math.sin(b); joue = 1 + 0.45 * max(0, -y) ** 2 * (1 + y)
            return 0.292 * joue * math.cos(b) * math.cos(a), 0.262 + 0.268 * y, 0.262 * joue * math.cos(b) * math.sin(a)
        surface(m, "PullAmi", crane, 64, 44, 0, True)
        for s in (-1, 1):
            # Yeux posés sur la courbe du visage : deux galets hauts
            def oeil(u, v, s=s):
                a, r = u * 2 * math.pi, math.sin(v * math.pi / 2); x, y = s * 0.108 + 0.036 * r * math.cos(a), 0.262 + 0.043 * r * math.sin(a); dy = (y - 0.262) / 0.268
                return x, y, 0.262 * math.sqrt(max(0, 1 - dy * dy - (x / 0.292) ** 2)) + 0.0015 + 0.008 * math.cos(v * math.pi / 2)
            surface(m, "Oeil", oeil, 32, 10, vers=(0, 0, 1))
    piece((0, 1.085, 0), tete)

    def bras(s):
        # L'épaule est noyée dans le corps, la main s'arrondit en moufle avec son pouce
        def f():
            goutte(m, forme_bras(s), 32, 52)
            boule(m, "PullAmi", (s * 0.09, -0.365, 0.075), (0.023, 0.04, 0.027), 20, 14)
        return f
    piece((-0.148, 0.985, 0), bras(-1)); piece((0.148, 0.985, 0), bras(1))

    def jambe(s):
        def f():
            goutte(m, JAMBE, 36, 40)
            def pied(u, v): a, b = u * 2 * math.pi, (v - 0.5) * math.pi; y = math.sin(b); return 0.09 * math.cos(b) * math.cos(a), -0.448 + (0.072 * y if y > 0 else 0.032 * y), 0.042 + 0.136 * math.cos(b) * math.sin(a)
            surface(m, "PullAmi", pied, 40, 22, 0, True)
        return f
    piece((-0.105, 0.48, 0), jambe(-1)); piece((0.105, 0.48, 0), jambe(1))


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
