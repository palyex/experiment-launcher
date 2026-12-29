"""Ce qui roule dans la rue : un camion différent par livreur, ceux de l'électricien et du menuisier, et les véhicules des habitants.

    python flotte.py modeles [identifiant...]

Tout part des véhicules des joueurs, dans leur version allégée. Avant vers +Z ; chaque roue est un « Rotor ».
"""
import math, sys
import composants as C  # charge Blender
import carrosserie as K
import vehicules
from camion import camion, _caisse
from citadine import P
from montagne import toutterrain
from mobilier import surface
from pompiers import couler, echelle, rideau
from quad import quad

F = dict
Y0, Z0, Z1 = .72, -2.6, .9   # plancher, arrière et avant de la caisse


def teindre(m, peinture):
    """La peinture au choix des joueurs devient une couleur fixe."""
    for o in [*m.formes, *(o for _, _, formes in m.rotors for o in formes), *(o for _, formes in m.pieces.values() for o in formes)]:
        for i, x in enumerate(o.data.materials): o.data.materials[i] = C.materiau({P: peinture, "JanteVehicule": "Alu", "NeonVehicule": "Puce"}.get(x.name, x.name))
        alleger(o)


DEDANS = {"CuirSiege", "Alcantara", "Garniture", "PlastiqueBord", "PlastiqueNoir", "Tissu"}


def alleger(o):
    """Douze voitures roulent à la fois : l'habitacle se devine à peine derrière les vitres, le reste garde sa ligne."""
    import bpy
    n = sum(len(p.vertices) - 2 for p in o.data.polygons); noms = {x.name for x in o.data.materials}
    part = .1 if noms & DEDANS else 1 if n < 120 or "VerreAuto" in noms else .6 if any(x.startswith("Auto") for x in noms) else .45 if n < 1500 else .3
    if part == 1: return
    d = o.modifiers.new("Alleger", "DECIMATE"); d.ratio = part
    if o.name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update(); neuf = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = neuf


def leger(f, m, peinture, *a):
    K.LEGER = True; f(m, *a); K.LEGER = False; teindre(m, peinture)


def cabine(m, peinture): leger(camion, m, peinture, P, False)


def chassis(m, l=1.02):
    m.boite("NoirMetal", (0, Y0 - .045, (Z0 + Z1) / 2), (1.9, .07, Z1 - Z0 - .06), .006); m.boite("NoirMetal", (0, .58, -2.56), (1.7, .16, .06), .012)
    for s in (-1, 1): m.boite("FeuRouge", (s * .84, .58, -2.6), (.2, .11, .03), .01); m.boite("Clignotant", (s * .66, .58, -2.6), (.12, .11, .03), .01); m.boite("Caoutchouc", (s * .8, .3, -2.35), (.36, .34, .015), .003)
    m.boite("Etiquette", (0, .58, -2.596), (.5, .11, .01), .004); m.texte("Puce", "VY-24-IA", (0, .58, -2.603), .085, "-z", .004)


def fourgon_caisse(m, peinture, caisse, bande, nom, haut=2.72, capucine=False):
    """Caisse rigide aux arêtes d'aluminium, portes battantes, grand nom sur les flancs. « capucine » : elle avance au-dessus de la cabine."""
    cabine(m, peinture); chassis(m); l = 1.03; y, z = (Y0 + haut) / 2, (Z0 + Z1) / 2; p = Z1 - Z0
    m.boite(caisse, (0, y, z), (l * 2, haut - Y0, p), .03, 3)
    for s in (-1, 1):
        for h in (Y0 + .04, haut - .03): m.boite("Alu", (s * (l + .004), h, z), (.03, .09, p + .02), .008)
        for d in (Z0 + .02, Z1 - .02): m.boite("Alu", (s * (l + .002), y, d), (.034, haut - Y0, .07), .01)
        m.boite(bande, (s * (l + .004), 1.08, z), (.01, .34, p - .16), .002); m.boite(bande, (s * (l + .004), 1.33, z), (.01, .05, p - .16), .002)
        couler(m, l + .01, s, z, 1.95, .46, nom, bande)
        for d in (-2.3, -1.0, .3): m.boite("Clignotant", (s * (l + .014), Y0 + .1, d), (.014, .03, .09), .006)
        m.boite(caisse, (s * .5, y + .02, Z0 - .016), (.98, haut - Y0 - .12, .03), .008); m.tuyau("Acier", [(s * .28, Y0 + .1, Z0 - .055), (s * .28, 1.7, Z0 - .055), (s * .28, haut - .06, Z0 - .055)], .014); m.boite("Corail", (s * .18, 1.32, Z0 - .066), (.2, .04, .024), .008)
        for h in (.98, 1.6, 2.3): m.boite("Alu", (s * .92, h, Z0 - .036), (.2, .05, .014), .005)
        m.boite("FeuRouge", (s * .93, haut - .1, Z0 - .03), (.09, .05, .02), .008)
    m.texte(bande, nom, (0, 2.25, Z0 - .034), .17, "-z", .006)
    if capucine:
        surface(m, caisse, lambda u, v: ((u * 2 - 1) * l * (1 - .05 * v ** 3), 2.34 + (haut - 2.35) * (1 - .55 * v ** 3), Z1 - .02 + 1.5 * v), 14, 14, .02); surface(m, caisse, lambda u, v: ((u * 2 - 1) * l * (1 - .05 * v ** 3), 2.33, Z1 - .02 + 1.5 * v), 14, 10, .01)
        for s in (-1, 1): surface(m, caisse, lambda u, v, s=s: (s * l * (1 - .05 * u ** 3), 2.33 + (haut - 2.34) * (1 - .55 * u ** 3) * v, Z1 - .02 + 1.5 * u), 14, 4, .01)
        m.boite(bande, (0, 2.33 + (haut - 2.34) * .225, Z1 + 1.46), (l * 1.88, (haut - 2.34) * .47, .05), .015)
    else: surface(m, peinture, lambda u, v: ((u * 2 - 1) * (.72 + .18 * v), 2.31 + (haut - 2.36) * math.sin(v * math.pi / 2) ** 1.4, 1.95 - .85 * v - .1 * abs(u * 2 - 1) ** 3 * (1 - v)), 18, 10, .02)


def bache(m, peinture, toile, nom, encre="AutoBlanche"):
    """Rideaux coulissants : toile à plis tendue par des sangles."""
    cabine(m, peinture); chassis(m); haut = 2.8; z, p = (Z0 + Z1) / 2, Z1 - Z0
    m.boite("Planches", (0, Y0 + .02, z), (2.06, .05, p), .004); m.boite(toile, (0, haut - .03, z), (2.0, .06, p), .03, 3); m.boite("Alu", (0, (Y0 + haut) / 2, Z1 - .03), (2.04, haut - Y0, .05), .01)
    for s in (-1, 1):
        surface(m, toile, lambda u, v, s=s: (s * (1.0 + .022 * abs(math.sin(u * math.pi * 11)) * math.sin(math.pi * v) ** .4 + .01), Y0 + .08 + (haut - Y0 - .16) * v, Z0 + .03 + (p - .06) * u), 88, 6, .012)
        m.boite("Alu", (s * 1.02, haut - .05, z), (.06, .11, p + .02), .01); m.boite("Alu", (s * 1.02, Y0 + .02, z), (.05, .12, p + .02), .01)
        for i in range(7): d = Z0 + .3 + i * .48; m.boite("Puce", (s * 1.034, (Y0 + haut) / 2, d), (.006, haut - Y0 - .2, .035), .001); m.boite("Acier", (s * 1.042, Y0 + .16, d), (.018, .12, .05), .005)
        couler(m, 1.042, s, z, 1.95, .5, nom, encre)
        m.boite("Alu", (s * .5, (Y0 + haut) / 2, Z0 - .01), (.98, haut - Y0 - .06, .03), .006); m.tuyau("Acier", [(s * .3, Y0 + .1, Z0 - .05), (s * .3, 1.7, Z0 - .05), (s * .3, haut - .1, Z0 - .05)], .014)
    surface(m, peinture, lambda u, v: ((u * 2 - 1) * (.72 + .18 * v), 2.31 + .44 * math.sin(v * math.pi / 2) ** 1.4, 1.95 - .85 * v), 18, 10, .02)


def carton(m, x, y, z, l, h, p, angle=0):
    k = len(m.formes); m.boite("Carton", (0, h / 2, 0), (l, h, p), .008); m.boite("AutoCreme", (0, h / 2, 0), (.05, h + .004, p + .004), .001); m.boite("Etiquette", (l * .28, h * .6, -p / 2 - .002), (l * .26, h * .26, .003), 0)
    for o in m.formes[k:]: o.data.transform(K.Matrix.Translation(K.V((x, y, z))) @ K.Matrix.Rotation(angle, 4, "Z"))


def pickup_colis(m, peinture, nom):
    """Tout-terrain dont la benne déborde de cartons sanglés."""
    leger(toutterrain, m, peinture)
    for x, y, z, l, h, p, a in ((-.32, .92, -1.2, .6, .45, .5, .04), (.34, .92, -1.25, .55, .6, .55, -.05), (-.3, .92, -1.8, .56, .38, .46, .1), (.32, .92, -1.85, .5, .42, .5, 0), (-.25, 1.37, -1.25, .46, .34, .4, -.12), (-.2, 1.3, -1.8, .4, .3, .36, .2)): carton(m, x, y, z, l, h, p, a)


def quad_colis(m, peinture, nom):
    """Quad de coursier : gros coffre isotherme à l'arrière, sacoches."""
    leger(quad, m, peinture)
    m.boite(peinture, (0, 1.12, -.68), (.62, .54, .52), .05, 4); m.boite("Noir", (0, 1.4, -.68), (.65, .05, .55), .02, 3); m.boite("Etiquette", (0, 1.12, -.945), (.5, .2, .006), .004); m.texte("Puce", nom, (0, 1.12, -.95), .1, "-z", .004)
    for s in (-1, 1): couler(m, .314, s, -.68, 1.14, .11, nom, "Etiquette"); m.boite("Acier", (s * .2, 1.36, -.95), (.05, .09, .02), .005); m.boite("FeuRouge", (s * .25, .92, -.95), (.08, .04, .02), .008)


def electricien(m):
    """Camion-atelier : casiers à rideaux d'aluminium, échelles et tourets sur le toit."""
    cabine(m, "AutoBleue"); chassis(m); haut = 2.36; z, p = (Z0 + Z1) / 2, Z1 - Z0; m.boite("AutoBleue", (0, (Y0 + haut) / 2, z), (2.04, haut - Y0, p), .035, 4)
    for s in (-1, 1):
        for a, b in ((-2.46, -1.7), (-1.55, -.55), (-.4, .75)): rideau(m, s, a, b, .95, 1.85)
        m.boite("AutoJaune", (s * 1.024, 2.12, z), (.01, .3, p - .1), .002); couler(m, 1.032, s, z, 2.12, .22, "VOLT & FILS", "Puce")
        m.tuyau("Alu", [(s * .92, haut, Z0 + .1), (s * .92, haut + .14, Z0 + .14), (s * .92, haut + .14, Z1 - .14), (s * .92, haut, Z1 - .1)], .02); m.boite("Alu", (s * .5, 1.5, Z0 - .012), (.96, 1.36, .025), .008); m.boite("Noir", (s * .08, 1.45, Z0 - .035), (.05, .22, .03), .01)
    echelle(m, .52, haut + .16, Z0 - .15, Z1 + .3); echelle(m, .52, haut + .24, Z0, Z1 + .1, .3)
    for d, c in ((-1.9, "Corail"), (-1.2, "AutoJaune")): m.cyl(c, (-.42, haut + .3, d), .2, .34, "x", 28); [m.cyl("Planches", (-.42 + k * .19, haut + .3, d), .28, .03, "x", 28) for k in (-1, 1)]
    m.boite("Clignotant", (0, 2.36, 1.7), (.5, .1, .16), .03, 4); m.texte("AutoJaune", "VOLT & FILS", (0, 2.2, Z0 - .02), .15, "-z", .01)


def menuisier(m):
    """Plateau à ridelles de bois, chargé de planches et de panneaux sanglés, avec son coffre à outils."""
    cabine(m, "AutoVerte"); chassis(m); z, p = (Z0 + Z1) / 2, Z1 - Z0; m.boite("Planches", (0, Y0 + .02, z), (2.06, .06, p), .004)
    for s in (-1, 1):
        for h in (.88, 1.04, 1.2): m.boite("Chene", (s * 1.01, h, z), (.035, .13, p - .02), .006)
        for i in range(5): m.boite("NoirMetal", (s * 1.034, 1.0, Z0 + .12 + i * (p - .24) / 4), (.02, .56, .06), .004)
        couler(m, 1.034, s, z, 1.04, .2, "ÉMILE BOIS", "AutoCreme"); m.boite("NoirMetal", (s * .7, 1.62, Z1 - .06), (.06, 1.7, .06), .006)
    for h in (.88, 1.04, 1.2): m.boite("Chene", (0, h, Z0 + .02), (2.0, .13, .035), .006)
    for h in (1.7, 2.1, 2.45): m.boite("NoirMetal", (0, h, Z1 - .06), (1.46, .05, .05), .006)
    for r in range(4):
        for i in range(4): m.boite(("Chene", "Planches", "ChenePlaqueB")[(i + r) % 3] if "ChenePlaqueB" in C.MATERIAUX else ("Chene", "Planches")[(i + r) % 2], (-.72 + i * .23, .8 + r * .075, -.95 + .06 * ((i * 7 + r * 3) % 4)), (.21, .06, 2.9), .006)
    for i in range(5): m.boite("Chene" if i % 2 else "Planches", (.6, .79 + i * .045, -1.0), (.7, .035, 2.3), .004)
    m.boite("Alu", (0, 1.24, .6), (1.7, .42, .4), .03, 3); m.boite("Puce", (0, 1.28, .395), (.2, .08, .02), .006)
    for d in (-1.9, -.4): m.tuyau("Corail", [(-1.0, .84, d), (-.86, 1.13, d), (0, 1.12, d), (.98, 1.04, d), (1.0, .84, d)], .014)


def benne(m, peinture):
    """Camion-benne du chantier voisin, chargé de sable."""
    cabine(m, peinture); chassis(m); z, p = (Z0 + Z1) / 2, Z1 - Z0; m.boite("NoirMetal", (0, Y0 + .06, z), (1.6, .12, p), .01)
    for s in (-1, 1): surface(m, "Zinc", lambda u, v, s=s: (s * (.92 + .14 * v), .84 + .72 * v, Z0 + p * u), 4, 3, .04); [m.boite("Zinc", (s * (1.02 + .02), 1.2, Z0 + .1 + i * .47), (.06, .74, .07), .008) for i in range(8)]; m.boite("Zinc", (s * 1.07, 1.57, z), (.08, .08, p), .015)
    m.boite("Zinc", (0, 1.2, Z0 + .02), (1.98, .74, .05), .01); m.boite("Zinc", (0, 1.38, Z1 - .04), (2.04, 1.1, .06), .01); m.boite("Zinc", (0, 1.94, Z1 + .3), (1.9, .05, .75), .02)
    from exterieur import V; surface(m, "Paille" if "Paille" in C.MATERIAUX else "Planches", lambda u, v: ((u * 2 - 1) * .98, 1.36 + .42 * math.sin(math.pi * u) ** .8 * math.sin(math.pi * v) ** .8 + .03 * math.sin(u * 23) * math.sin(v * 31), Z0 + .06 + (p - .14) * v), 26, 34, .01)
    m.boite("Clignotant", (0, 2.36, 1.7), (.4, .09, .14), .03, 4)


OBJETS = {
    "rue-livreur-1": (fourgon_caisse, F(peinture="AutoJaune", caisse="AutoJaune", bande="Puce", nom="FLASH COLIS")),
    "rue-livreur-2": (bache, F(peinture="AutoRouge", toile="AutoRouge", nom="CARGO 24")),
    "rue-livreur-3": (pickup_colis, F(peinture="AutoVerte", nom="COLIS VERTS")),
    "rue-livreur-4": (fourgon_caisse, F(peinture="AutoViolette", caisse="AutoBlanche", bande="AutoViolette", nom="PIXEL EXPRESS", haut=2.95, capucine=True)),
    "rue-livreur-5": (quad_colis, F(peinture="AutoOrange", nom="VROUM")),
    "rue-fourgon-electricien": (electricien, F()), "rue-fourgon-menuisier": (menuisier, F()),
    "rue-pickup": (lambda m: leger(toutterrain, m, "AutoBleue"), F()), "rue-quad": (lambda m: leger(quad, m, "AutoBleue"), F()),
    "rue-camion-caisse": (fourgon_caisse, F(peinture="AutoBleue", caisse="AutoBlanche", bande="AutoBleue", nom="FRAIS DU JOUR")),
    "rue-camion-benne": (benne, F(peinture="AutoBleue")), "rue-camion-bache": (bache, F(peinture="AutoBleue", toile="AutoGrise", nom="TRANSVY", encre="AutoBleue")),
}
C.MATERIAUX.update({k: v for k, v in {"AutoViolette": ((104, 58, 176), .1, .28, 0)}.items() if k not in C.MATERIAUX})
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.85, 1.0, .42) for f, _ in OBJETS.values()})

if __name__ == "__main__":
    for n in sys.argv[2:] or OBJETS: C.exporter(n)
    C.ecrire_materiaux()
