"""L'avion des lignes VYRA Air : bimoteur à hélices et aile haute, train fixe. Avant vers +Z, roues posées à y = 0.

    python avion.py modeles [identifiant...]
"""
import math, sys
import composants as C
import tropiques  # matières du port
from bateaux import surface
from exterieur import interp, V
from mathutils import Matrix

F = dict
C.MATERIAUX.update({"AvionBlanc": ((242, 244, 246), 0, .28, 0), "AvionLagon": ((18, 140, 158), 0, .3, 0), "AvionCorail": ((240, 104, 76), 0, .3, 0), "AvionVitre": ((18, 26, 34), 0, .06, 0), "FeuVertAvion": ((60, 230, 120), 0, .4, 2.5), "FeuRougeAvion": ((255, 50, 40), 0, .4, 2.5)})

L0, L1 = -7.6, 7.2                                    # queue et nez
RAYON = [(-7.6, .1), (-6.8, .34), (-5, .72), (-2.6, 1.08), (-1, 1.16), (4.2, 1.16), (5.4, 1.06), (6.3, .8), (6.9, .46), (7.2, .06)]
AXE = [(-7.6, 2.95), (-5, 2.6), (-2.6, 2.2), (-1, 2.08), (4.2, 2.08), (5.4, 2.0), (6.3, 1.84), (7.2, 1.7)]


def lisse(prof, z):
    return sum(interp(prof, max(L0, min(L1, z + d))) for d in (-.36, -.18, 0, .18, .36)) / 5 if L0 + .4 < z < L1 - .4 else interp(prof, z)


def peau(a, z, k=1.0):
    """Un point du fuselage : a = 0 en haut, tourne vers +X."""
    r = lisse(RAYON, z) * k; return (math.sin(a) * r, lisse(AXE, z) + math.cos(a) * r * 1.04, z)


def aile(m, x0, x1, z0, corde0, corde1, y0, y1, epais, mat, fleche=0.0, debout=False, seg=24):
    """Profil d'aile de x0 à x1. « debout » : dérive, x devient la hauteur."""
    def f(u, v):
        c = corde0 + (corde1 - corde0) * v; a = u * 2 * math.pi; zc = math.cos(a) * .5; e = epais * c * math.sin(a) * (1 - .55 * (.5 - zc)) * .5; x = x0 + (x1 - x0) * v; z = z0 - fleche * v + zc * c; y = y0 + (y1 - y0) * v
        return (e, x, z) if debout else (x, y + e + epais * c * .12 * (.25 - zc * zc) * 4, z)
    surface(m, mat, f, 36, seg, 0, True); surface(m, mat, lambda u, v: (lambda p, q: tuple(p[i] + (q[i] - p[i]) * v for i in range(3)))(f(u, 1), f(.5, 1)), 36, 2, 0, True)


def avion(m):
    bande = lambda z: -.14 + .05 * z
    surface(m, "AvionBlanc", lambda u, v: peau(u * 2 * math.pi, L0 + (L1 - L0) * v), 56, 90, 0, True)
    for s in (-1, 1):
        # Deux filets le long du fuselage, qui remontent vers la dérive
        for mat, h, e in (("AvionLagon", 1.92, .13), ("AvionCorail", 2.13, .045)): surface(m, mat, lambda u, v: peau(s * (h + e * (u * 2 - 1) - .55 * max(0, v - .62) ** 1.4), L1 - .5 - (L1 - L0 - 1) * v, 1.006), 3, 70)
        for i in range(7):
            z = 3.3 - i * .86
            if s < 0 and i == 5: continue
            surface(m, "AvionVitre", lambda u, v: peau(s * (1.32 + .17 * math.sin(2 * math.pi * u) * v), z + .2 * math.cos(2 * math.pi * u) * v, 1.008), 28, 4, 0, True)
            surface(m, "Alu", lambda u, v: peau(s * (1.32 + (.17 + .03 * v) * math.sin(2 * math.pi * u)), z + (.2 + .035 * v) * math.cos(2 * math.pi * u), 1.01), 28, 1, 0, True)
        # Pare-brise en trois panneaux de chaque côté
        for a0, a1, z0, z1 in ((.05, .52, 5.12, 5.95), (.6, 1.0, 5.0, 5.86), (1.08, 1.42, 4.62, 5.5)): surface(m, "AvionVitre", lambda u, v: peau(s * (a0 + (a1 - a0) * u), z0 + (z1 - z0) * v, 1.012), 10, 10)
    # Porte avec son escalier, à gauche derrière l'aile
    z = -1.35
    for (u0, v0), (u1, v1) in (((.72, -.42), (.72, .42)), ((2.0, -.42), (2.0, .42)), ((.72, -.42), (2.0, -.42)), ((.72, .42), (2.0, .42))): m.tuyau("Alu", [peau(-(u0 + (u1 - u0) * t / 8), z + v0 + (v1 - v0) * t / 8, 1.012) for t in range(9)], .022)
    surface(m, "AvionVitre", lambda u, v: peau(-(.8 + 1.12 * u), z - .36 + .72 * v, 1.006), 12, 6)
    for i in range(5): m.boite("Alu", (-1.34 - i * .26, 1.12 - i * .235, z), (.27, .04, .68), .01)
    for d in (-.36, .36): m.tuyau("Alu", [(-1.2, 1.2, z + d), (-2.5, .04, z + d)], .028); m.tuyau("Alu", [(-1.15, 1.95, z + d), (-2.35, 1.0, z + d), (-2.5, .1, z + d)], .016)
    # Aile haute, d'un seul tenant, haubans, moteurs
    y = 3.3; m.boite("AvionBlanc", (0, y - .1, 1.0), (1.5, .34, 2.4), .12, 4)
    for s in (-1, 1):
        aile(m, 0, s * 8.9, 1.0, 2.1, 1.5, y, y + .28, .16, "AvionBlanc", .1); aile(m, s * 8.9, s * 9.5, .9, 1.52, .9, y + .28, y + .62, .14, "AvionCorail", .25, seg=8)
        m.boite("Alu", (s * 5.6, y + .12, .1), (5.4, .02, .03), .004); m.tuyau("AvionBlanc", [(s * 1.02, 1.35, 1.1), (s * 4.3, y + .02, 1.1)], .055)
        x = s * 2.75; n = [(-.9, .12), (-.3, .36), (.6, .47), (1.9, .46), (2.5, .36), (2.72, .22)]
        surface(m, "AvionBlanc", lambda u, v: (x + math.sin(u * 6.28318) * interp(n, -.9 + 3.62 * v), y + .02 + math.cos(u * 6.28318) * interp(n, -.9 + 3.62 * v) * 1.08, .2 + 3.62 * v - .2), 32, 30, 0, True)
        surface(m, "AvionLagon", lambda u, v: (x + math.sin(u * 6.28318) * interp(n, 2.0 + .5 * v) * 1.012, y + .02 + math.cos(u * 6.28318) * interp(n, 2.0 + .5 * v) * 1.093, 2.9 + .5 * v), 32, 6, 0, True)
        m.boite("Puce", (x, y - .36, 3.36), (.36, .14, .1), .04); [m.tuyau("Fonte", [(x + d * .4, y - .05, 2.2), (x + d * .56, y - .1, 2.0), (x + d * .58, y - .12, 1.6)], .06) for d in (-1, 1)]
        # Hélice à quatre pales jaunes au bout
        c = (x, y + .02, 3.74); k = len(m.formes)
        surface(m, "Chrome", lambda u, v: (c[0] + math.sin(u * 6.28318) * .23 * math.sqrt(1 - v * v), c[1] + math.cos(u * 6.28318) * .23 * math.sqrt(1 - v * v), c[2] - .1 + .46 * v), 28, 12, 0, True); m.cyl("Alu", (c[0], c[1], c[2] - .1), .23, .1, "z", 28)
        for p in range(4):
            a = p * math.pi / 2 + .4
            for mat, r0, r1 in (("Noir", .16, 1.12), ("BandeFerry", 1.12, 1.28)):
                def pale(u, v):
                    r = r0 + (r1 - r0) * v; w = .17 * math.sin(math.pi * min(1, .22 + .62 * r / 1.28)) * (u - .5); q = 1.0 - .6 * r; tx, tz = w * math.cos(q) * 2 / 2, w * math.sin(q); return (c[0] + math.cos(a) * r - math.sin(a) * tx, c[1] + math.sin(a) * r + math.cos(a) * tx, c[2] + tz)
                surface(m, mat, pale, 6, 14, .018)
        f = m.formes[k:]; del m.formes[k:]; [o.data.transform(Matrix.Translation(-V(*c))) for o in f]; m.rotors.append((c, "z", f))
        m.boite("FeuVertAvion" if s > 0 else "FeuRougeAvion", (s * 9.45, y + .6, 1.0), (.1, .07, .2), .03); m.boite("LampeSodium" if "LampeSodium" in C.MATERIAUX else "Blanc", (s * 7.4, y + .2, 1.96), (.34, .1, .05), .02)
        # Empennage et train
        aile(m, 0, s * 2.9, -6.7, 1.45, .95, 5.0, 5.05, .12, "AvionBlanc", .25, seg=10)
        m.tuyau("AvionBlanc", [(s * .7, 1.2, .1), (s * 1.75, .62, .1)], .1); m.boite("AvionBlanc", (s * 1.78, .62, .1), (.18, .2, .5), .07, 3)
        roue(m, (s * 1.95, .42, .1), .42, .26)
    aile(m, 2.9, 5.25, -6.2, 2.4, 1.35, 0, 0, .1, "AvionLagon", .75, True, 16); surface(m, "AvionLagon", lambda u, v: (0.0 + (u - .5) * .1 * (1 - v), 2.75 + 1.1 * v * v, -3.2 - 2.0 * v), 4, 14, .05); aile(m, 5.25, 5.5, -6.95, 1.35, .9, 0, 0, .1, "AvionCorail", .1, True, 4)
    m.tuyau("Alu", [(0, 1.0, 5.3), (0, .4, 5.45)], .07); roue(m, (0, .33, 5.45), .33, .2); m.cyl("FeuRougeAvion", (0, 5.58, -7.1), .06, .1, "y", 14, biseau=.03); m.tuyau("Alu", [(0, 3.2, 3.4), (0, 3.62, 3.2)], .015)
    for s in (-1, 1): m.texte("AvionLagon", "VYRA AIR", (s * 1.185, 2.42, 1.7), .36, "x" if s > 0 else "-x", .012)


def roue(m, c, r, l):
    k = len(m.formes)
    m.anneau("Pneu", c, r * .55, r, l, "x", 40); m.cyl("Alu", c, r * .56, l * .7, "x", 32, biseau=.015); m.cyl("Chrome", c, r * .16, l * .86, "x", 16, biseau=.01)
    f = m.formes[k:]; del m.formes[k:]; [o.data.transform(Matrix.Translation(-V(*c))) for o in f]; m.rotors.append((c, "x", f))


def manche(m):
    """Manche à air rayée, sur son mât. Elle flotte vers +X."""
    m.cyl("AvionBlanc", (0, 2.6, 0), .05, 5.2, "y", 16); m.cyl("Soubassement", (0, .08, 0), .3, .16, "y", 24, biseau=.03); m.anneau("Alu", (.12, 5.1, 0), .3, .33, .04, "x", 28)
    for i in range(5): surface(m, "AvionCorail" if i % 2 == 0 else "AvionBlanc", lambda u, v: (lambda t: (.12 + 2.1 * t, 5.1 - .42 * t * t + math.sin(u * 6.28318) * (.31 - .15 * t), math.cos(u * 6.28318) * (.31 - .15 * t) + .05 * math.sin(t * 6)))((i + v) / 5), 24, 5, .006, True)


def feu_piste(m, couleur="LampeSodium"):
    m.cyl("Fonte", (0, .03, 0), .13, .06, "y", 20, biseau=.015); m.cyl(couleur if couleur in C.MATERIAUX else "Lanterne", (0, .12, 0), .07, .14, "y", 18, biseau=.03)


def aerogare(m):
    """Petite aérogare : salle vitrée, toit débordant et grande enseigne. Façade vers -Z."""
    l, p, h = 9.0, 5.0, 3.3
    m.boite("Soubassement", (0, .06, -.4), (l + 1.4, .12, p + 1.8), .02); m.boite("AvionBlanc", (0, h / 2 + .1, p / 2 - .1), (l, h, .2), .02)
    for s in (-1, 1): m.boite("AvionBlanc", (s * (l / 2 - .1), h / 2 + .1, .3), (.2, h, p - .6), .02); m.boite("AvionLagon", (s * (l / 2 - .1), h / 2 + .1, -p / 2 + .2), (.34, h, .34), .03)
    m.boite("AvionVitre", (0, 1.55, -p / 2 + .25), (l - .5, 2.7, .04), 0); m.boite("AvionVitre", (0, 1.6, .3), (l - .3, 2.9, .02), 0)
    for i in range(8): m.boite("Alu", (-l / 2 + .5 + i * (l - 1) / 7, 1.55, -p / 2 + .2), (.07, 2.8, .1), .01)
    for y in (.2, 2.2, 2.92): m.boite("Alu", (0, y, -p / 2 + .2), (l - .4, .07, .1), .01)
    m.boite("AvionLagon", (0, h + .22, -.35), (l + 1.2, .26, p + 1.6), .04); m.boite("AvionCorail", (0, h + .22, -p / 2 - 1.17), (l + 1.22, .07, .03), 0); m.boite("AvionBlanc", (0, h + .37, -.35), (l + .9, .06, p + 1.3), .02)
    for x in (-1.9, 1.9): m.boite("Alu", (x, h + .6, -p / 2 - .5), (.06, .5, .06), .01)
    m.texte("AvionLagon", "VYRA AIR", (0, h + 1.02, -p / 2 - .5), .8, "-z", .08)
    for s in (-1, 1): banc(m, s * 2.7, -p / 2 - .35)


def banc(m, x, z):
    m.boite("Alu", (x, .46, z), (1.8, .04, .44), .012); m.boite("Alu", (x, .78, z + .2), (1.8, .34, .03), .012, rot=None); [m.boite("Fonte", (x + d, .29, z), (.05, .34, .4), .01) for d in (-.7, .7)]


OBJETS = {"rue-aerogare": (aerogare, F()), "rue-avion": (avion, F()), "rue-manche-air": (manche, F()), "rue-feu-piste": (feu_piste, F())}
C.COMPOSANTS.update(OBJETS); C.VUES.update({f: (.8, .9, .35) for f, _ in OBJETS.values()}); C.VUES[aerogare] = (.6, -1, .3)

if __name__ == "__main__":
    for n in sys.argv[2:] or OBJETS: C.exporter(n)
    C.ecrire_materiaux()
