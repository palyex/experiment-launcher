"""Images de la caisse du jour : python bonus.py  -> UI/Images/Bonus/{Caisse,CaisseOuverte}.png"""
import math
import bpy
import composants as C  # charge Blender

F = dict
C.MATERIAUX["CaisseBleue"] = ((36, 66, 190), 0.0, 0.32, 0)
C.MATERIAUX["CaisseSombre"] = ((18, 26, 64), 0.0, 0.45, 0)
C.MATERIAUX["LueurCaisse"] = ((255, 196, 96), 0.0, 0.4, 9)


def cadre(m, y0, h, l=0.62, p=0.44):
    """Coque bleue, angles de métal doré et rivets."""
    m.boite("CaisseBleue", (0, y0 + h / 2, 0), (l, h, p), 0.02, 4)
    for x in (-1, 1):
        for z in (-1, 1):
            m.boite("Or", (x * (l / 2 - 0.028), y0 + h / 2, z * (p / 2 - 0.028)), (0.075, h + 0.012, 0.075), 0.012, 3)
            for y in (0.05, h - 0.05): m.cyl("Alu", (x * (l / 2 - 0.028), y0 + y, z * (p / 2 + 0.012)), 0.009, 0.01, "z", 20, biseau=0.003)


def fond(m):
    cadre(m, 0.0, 0.3)
    for x in (-0.13, 0.13): m.boite("CaisseSombre", (x, 0.15, 0.221), (0.2, 0.2, 0.012), 0.006, 3)
    m.boite("CaisseSombre", (0, 0.012, 0), (0.6, 0.03, 0.42), 0.006, 2)


def fermee(m):
    fond(m); cadre(m, 0.312, 0.13); m.boite("Or", (0, 0.306, 0.225), (0.1, 0.13, 0.03), 0.012, 4); m.cyl("CaisseSombre", (0, 0.31, 0.242), 0.016, 0.008, "z", 32); m.boite("CaisseSombre", (0, 0.285, 0.242), (0.011, 0.04, 0.008), 0.002, 2)


def ouverte(m):
    fond(m); m.boite("LueurCaisse", (0, 0.297, 0), (0.5, 0.012, 0.33), 0.004, 2)
    m.boite("CaisseBleue", (0, 0.51, -0.25), (0.62, 0.44, 0.11), 0.02, 4); m.boite("CaisseSombre", (0, 0.51, -0.19), (0.5, 0.33, 0.012), 0.006, 2)
    for x in (-1, 1):
        for y in (0.32, 0.70): m.boite("Or", (x * 0.282, y, -0.25), (0.075, 0.075, 0.122), 0.012, 3)
    for i, (x, z, r) in enumerate([(-0.15, 0.02, 0.05), (0.02, 0.06, 0.05), (0.16, -0.01, 0.05), (-0.06, -0.07, 0.05), (0.09, -0.08, 0.05)]): m.cyl("Or", (x, 0.325 + i % 3 * 0.012, z), r, 0.014, "y", 48, biseau=0.003)


C.COMPOSANTS.update({"Caisse": (fermee, F()), "CaisseOuverte": (ouverte, F())})
C.VUES[fermee] = C.VUES[ouverte] = (0.55, 1.0, 0.5)
C.PHOTOS = C.Path(__file__).resolve().parents[2] / "Assets/AIIndustry/UI/Images/Bonus"
for nom in ("Caisse", "CaisseOuverte"): C.photo(nom)
