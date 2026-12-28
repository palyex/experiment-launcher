"""Véhicules que les joueurs conduisent. Avant vers +Z, comme les objets de Unity.

    python vehicules.py modeles [identifiant...]
    python vehicules.py apercu DOSSIER [identifiant...]

« PeintureVehicule », « JanteVehicule » et « NeonVehicule » prennent dans Unity la couleur choisie. Chaque roue est un « Rotor ».
"""
import math, sys
import bpy
from mathutils import Matrix
import composants as C  # charge Blender
from exterieur import bouts, roue, voiture
from mobilier import surface, tourner

F = dict
PEINTURE, JANTE = "PeintureVehicule", "JanteVehicule"


def galet(m, mat, c, t, q=0.45, n=40, k=24, creux=None):
    """Volume arrondi (superellipsoïde) de taille t. « creux » (y) : coupe plate en dessous."""
    p = lambda a, e: math.copysign(abs(a) ** e, a)
    def f(u, v):
        a, b = u * 2 * math.pi, (v - 0.5) * math.pi; y = c[1] + t[1] / 2 * p(math.sin(b), q)
        return c[0] + t[0] / 2 * p(math.cos(b), q) * p(math.cos(a), q), max(y, creux) if creux is not None else y, c[2] + t[2] / 2 * p(math.cos(b), q) * p(math.sin(a), q)
    return surface(m, mat, f, n, k, 0, True)


def neon(m, x, y, z0, z1):
    for s in (-1, 1): m.cyl("NeonVehicule", (s * x, y, (z0 + z1) / 2), 0.014, z1 - z0, "z", 12)


def garde_boue(m, c, r, l, a0=12, a1=168, e=0.02):
    """Aile en arc au-dessus d'une roue."""
    surface(m, PEINTURE, lambda u, v: (lambda a, x: (c[0] + x * l / 2, c[1] + math.sin(a) * (r - 0.03 * abs(x) ** 3), c[2] + math.cos(a) * r))(math.radians(a0 + (a1 - a0) * u), v * 2 - 1), 24, 8, e, False, (0, 1, 0))


def citadine(m):
    n = len(m.formes); voiture(m, PEINTURE, 7, roues=False)
    demi = Matrix.Rotation(math.pi, 4, "Z")
    for o in m.formes[n:]: o.data.transform(demi)
    for z in (1.27, -1.27):
        for s in (-1, 1): roue(m, (s * 0.78, 0.31, z), 0.31, 0.2, s, True, JANTE)
    neon(m, 0.72, 0.2, -0.85, 0.85)


def quad(m):
    r = 0.29
    for z in (0.64, -0.6):
        for s in (-1, 1):
            roue(m, (s * 0.47, r, z), r, 0.25, s, True, JANTE); garde_boue(m, (s * 0.47, r, z), r + 0.085, 0.3)
            m.tuyau("Acier", [(s * 0.12, 0.4, z * 0.8), (s * 0.36, r, z)], 0.02); m.tuyau("Corail", [(s * 0.14, 0.62, z * 0.86), (s * 0.33, 0.34, z)], 0.026)
    m.boite("Noir", (0, 0.4, 0), (0.24, 0.12, 1.35), 0.03, 3); galet(m, "Fonte", (0, 0.46, 0.02), (0.34, 0.32, 0.46), 0.5); [m.boite("Alu", (0, 0.36 + i * 0.045, 0.02), (0.36, 0.012, 0.4), 0.004) for i in range(5)]
    # Capot, réservoir et flancs peints
    galet(m, PEINTURE, (0, 0.71, 0.56), (0.46, 0.26, 0.62), 0.62); galet(m, PEINTURE, (0, 0.76, 0.14), (0.34, 0.26, 0.5), 0.7); galet(m, PEINTURE, (0, 0.66, -0.56), (0.42, 0.16, 0.5), 0.6)
    for s in (-1, 1):
        galet(m, PEINTURE, (s * 0.2, 0.6, 0.3), (0.09, 0.2, 0.62), 0.6); m.boite("Noir", (s * 0.34, 0.3, 0.02), (0.24, 0.035, 0.56), 0.012, 3); [m.boite("Caoutchouc", (s * 0.34, 0.322, -0.18 + i * 0.08), (0.2, 0.012, 0.03), 0.004) for i in range(6)]
        galet(m, "Noir", (s * 0.13, 0.75, 0.84), (0.15, 0.11, 0.1), 0.7); galet(m, "PhareFourgon", (s * 0.13, 0.75, 0.862), (0.125, 0.085, 0.09), 0.7); galet(m, "FeuRouge", (s * 0.14, 0.66, -0.8), (0.1, 0.06, 0.05), 0.6)
    galet(m, "Cuir", (0, 0.84, -0.3), (0.33, 0.13, 0.74), 0.55); m.boite("Puce", (0, 0.795, -0.3), (0.3, 0.02, 0.7), 0.008)
    # Guidon, compteur, pare-chocs, porte-bagages et pot
    m.tuyau("Noir", [(0, 0.74, 0.42), (0, 0.95, 0.33), (0, 1.02, 0.3)], 0.028); m.tuyau("NoirMetal", [(-0.4, 1.02, 0.2), (-0.24, 1.05, 0.28), (0, 1.03, 0.31), (0.24, 1.05, 0.28), (0.4, 1.02, 0.2)], 0.014)
    for s in (-1, 1): m.cyl("Caoutchouc", (s * 0.36, 1.03, 0.215), 0.022, 0.13, "x", 16, biseau=0.004); m.tuyau("Alu", [(s * 0.29, 1.04, 0.28), (s * 0.38, 1.03, 0.275)], 0.006)
    m.boite("Puce", (0, 1.075, 0.29), (0.11, 0.05, 0.05), 0.014, 3); m.boite("Led", (0, 1.078, 0.264), (0.085, 0.03, 0.003), 0.001)
    m.tuyau("NoirMetal", [(-0.2, 0.46, 0.78), (-0.2, 0.52, 0.99), (0.2, 0.52, 0.99), (0.2, 0.46, 0.78)], 0.016); m.tuyau("NoirMetal", [(-0.17, 0.62, 0.8), (-0.17, 0.66, 0.98), (0.17, 0.66, 0.98), (0.17, 0.62, 0.8)], 0.013)
    for z in (-0.5, -0.63, -0.76): m.tuyau("NoirMetal", [(-0.24, 0.79, z), (0.24, 0.79, z)], 0.01)
    for s in (-1, 1): m.tuyau("NoirMetal", [(s * 0.24, 0.79, -0.44), (s * 0.24, 0.79, -0.82)], 0.012); m.tuyau("NoirMetal", [(s * 0.2, 0.68, -0.6), (s * 0.24, 0.79, -0.6)], 0.01)
    m.cyl("AluBrosse", (0.17, 0.5, -0.72), 0.048, 0.32, "z", 24, biseau=0.01); m.boite("Etiquette", (0, 0.58, -0.86), (0.26, 0.12, 0.012), 0.004); m.texte("Puce", "Q-77", (0, 0.58, -0.868), 0.075)
    neon(m, 0.13, 0.32, -0.55, 0.55)


def camion(m):
    """Petit camion à caisse : cabine arrondie devant, grande caisse derrière."""
    l = 2.0; r = 0.38
    for z, xs in ((1.62, (0.9,)), (-1.38, (0.9,))):
        for x in xs:
            for s in (-1, 1): roue(m, (s * x, r, z), r, 0.27, s, True, JANTE)
    for s in (-1, 1): m.boite("NoirMetal", (s * 0.4, 0.62, -0.3), (0.09, 0.16, 4.5), 0.01); m.boite("Noir", (s * 0.86, 0.52, 0.1), (0.1, 0.24, 1.7), 0.03, 3)
    m.cyl("Alu", (-0.68, 0.55, 0.05), 0.19, 0.8, "z", 32, biseau=0.03)
    # Cabine
    galet(m, PEINTURE, (0, 1.02, 1.82), (l, 1.0, 1.72), 0.2, 64, 32); galet(m, PEINTURE, (0, 1.66, 1.62), (l * 0.95, 1.24, 1.3), 0.24, 64, 32)
    def bombe(u, v): x = (u * 2 - 1); y = 1.55 + 0.54 * v; return x * (0.84 - 0.04 * v), y, 2.292 - 0.03 * v ** 3 - 0.05 * abs(x) ** 5
    surface(m, "Vitre", bombe, 20, 10, 0.02, False, (0, 0, 1)); m.tuyau("Noir", [(-0.6, 1.55, 2.3), (-0.2, 1.66, 2.31), (0.05, 1.6, 2.31)], 0.01); m.tuyau("Noir", [(0.1, 1.55, 2.31), (0.45, 1.67, 2.31), (0.66, 1.6, 2.3)], 0.01)
    for s in (-1, 1):
        x = s * (l / 2 - 0.028); surface(m, "Vitre", lambda u, v, s=s: (s * (l * 0.475 + 0.006), 1.42 + 0.6 * v, 1.26 + (0.78 - 0.14 * v) * u), 8, 6, 0.008, False, (s, 0, 0))
        for z in (1.18, 2.1): m.boite("Puce", (s * (l / 2 + 0.001), 0.98, z), (0.008, 0.74, 0.008), 0)
        m.boite("Noir", (s * (l / 2 + 0.012), 1.24, 1.32), (0.03, 0.04, 0.16), 0.01, 3); m.boite("Noir", (s * (l / 2 + 0.19), 1.62, 2.06), (0.22, 0.4, 0.1), 0.05, 4); m.tuyau("Noir", [(s * 0.92, 1.5, 2.06), (s * 1.12, 1.55, 2.06)], 0.018)
        galet(m, "Noir", (s * 0.7, 0.86, 2.63), (0.4, 0.26, 0.14), 0.45); galet(m, "PhareFourgon", (s * 0.7, 0.86, 2.655), (0.35, 0.2, 0.13), 0.45); m.boite("FeuRouge", (s * 0.86, 0.74, -2.62), (0.16, 0.2, 0.05), 0.015, 3)
        garde = [(s * (l / 2 - 0.005), r + math.sin(a) * (r + 0.07), 1.62 + math.cos(a) * (r + 0.07)) for a in [math.radians(4 + 172 * i / 10) for i in range(11)]]; m.tuyau("Noir", garde, 0.03)
        m.cyl("Puce", (s * (l / 2 - 0.09), r, 1.62), r + 0.055, 0.186, "x", 40)
    m.boite("Noir", (0, 0.86, 2.655), (0.92, 0.24, 0.07), 0.03, 3); [m.boite("Alu", (0, 0.78 + i * 0.055, 2.695), (0.86, 0.014, 0.012), 0.003) for i in range(4)]; m.boite("Noir", (0, 0.5, 2.62), (l * 0.97, 0.26, 0.2), 0.06, 4); m.boite("Etiquette", (0, 0.5, 2.728), (0.5, 0.11, 0.012), 0.004)
    # Caisse
    m.boite("AutoBlanche", (0, 1.76, -0.83), (l + 0.08, 2.1, 3.56), 0.05, 4)
    for s in (-1, 1):
        for y in (0.76, 2.76): m.boite("Alu", (s * (l / 2 + 0.035), y, -0.83), (0.03, 0.08, 3.52), 0.008)
        m.boite(PEINTURE, (s * (l / 2 + 0.036), 1.16, -0.83), (0.014, 0.42, 3.36), 0.003)
        for z in (-2.58, 0.92): m.boite("Alu", (s * (l / 2 + 0.03), 1.76, z), (0.04, 2.02, 0.06), 0.01)
    m.boite(PEINTURE, (0, 1.76, -2.615), (l - 0.1, 1.86, 0.02), 0.008); [m.boite("Alu", (0, 0.9 + i * 0.29, -2.63), (l - 0.14, 0.014, 0.012), 0.003) for i in range(7)]; m.boite("Noir", (0, 0.98, -2.645), (0.3, 0.05, 0.03), 0.01, 3)
    m.boite("Noir", (0, 0.5, -2.56), (l * 0.94, 0.14, 0.14), 0.03, 3); m.boite("Etiquette", (0, 0.61, -2.642), (0.5, 0.11, 0.012), 0.004); m.texte("Puce", "CB-204-AI", (0, 0.61, -2.65), 0.085)
    neon(m, 0.92, 0.4, -0.75, 1.0)


OBJETS = {"vehicule-voiture": (citadine, F()), "vehicule-quad": (quad, F()), "vehicule-camion": (camion, F())}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (0.85, 1.0, 0.42) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
