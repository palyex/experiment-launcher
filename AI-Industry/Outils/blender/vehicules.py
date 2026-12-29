"""Véhicules que les joueurs conduisent. Avant vers +Z, comme les objets de Unity.

    python vehicules.py modeles [identifiant...]
    python vehicules.py apercu DOSSIER [identifiant...]

« PeintureVehicule », « JanteVehicule » et « NeonVehicule » prennent dans Unity la couleur choisie. Chaque roue est un « Rotor ».
"""
import math, sys
sys.modules.setdefault("vehicules", sys.modules[__name__])
import bpy
import composants as C  # charge Blender
from mobilier import surface

F = dict


def galet(m, mat, c, t, q=0.45, n=40, k=24, creux=None):
    """Volume arrondi (superellipsoïde) de taille t. « creux » (y) : coupe plate en dessous."""
    p = lambda a, e: math.copysign(abs(a) ** e, a)
    def f(u, v):
        a, b = u * 2 * math.pi, (v - 0.5) * math.pi; y = c[1] + t[1] / 2 * p(math.sin(b), q)
        return c[0] + t[0] / 2 * p(math.cos(b), q) * p(math.cos(a), q), max(y, creux) if creux is not None else y, c[2] + t[2] / 2 * p(math.cos(b), q) * p(math.sin(a), q)
    return surface(m, mat, f, n, k, 0, True)


from camion import camion
from citadine import citadine
from montagne import chenillette, patin, toutterrain
from quad import quad
import bateaux

OBJETS = {"vehicule-voiture": (citadine, F()), "vehicule-quad": (quad, F()), "vehicule-camion": (camion, F()),
          "vehicule-montagne": (toutterrain, F()), "vehicule-chenillette": (chenillette, F()), "vehicule-patin": (patin, F()), **bateaux.OBJETS}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({f: (0.85, 1.0, 0.42) for f, _ in OBJETS.values()}); C.VUES.update({f: (1.0, .85, .62) for f, _ in bateaux.OBJETS.values()})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
