"""Quad des joueurs : châssis tubulaire apparent, moteur à ailettes, amortisseurs à ressort. Avant vers +Z."""
import math
from mathutils import Vector
from carrosserie import *
from citadine import galet, P

RAYON, AV, AR, VOIE = .29, .64, -.6, .47


def ressort(m, a, b, r=.036, tours=8):
    """Amortisseur : tige, corps et ressort coloré."""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); l = (b - a).length
    tube(m, "Chrome", [a, b], .011, False, 12); tube(m, "Noir", [a.lerp(b, .5), b], .021, False, 14); n = tours * 14
    tube(m, "Corail", [a + d * l * (.1 + .72 * i / n) + (u * math.cos(i * math.pi / 7) + w * math.sin(i * math.pi / 7)) * r for i in range(n + 1)], .0065, False, 6)
    for t in (.09, .83): c = a.lerp(b, t); tube(m, "Alu", [c - d * .005, c + d * .005], r + .008, False, 20)
    for p in (a, b): galet(m, "Acier", tuple(p), (.05, .05, .05), .9)


def aile(m, s, z, r, avant):
    """Garde-boue en arc, bord roulé, élargisseur noir."""
    a0, a1 = (6, 150) if avant else (30, 172); c = lambda u, x, k: (lambda a: (s * (VOIE + x), RAYON + math.sin(a) * k, z + math.cos(a) * k))(math.radians(a0 + (a1 - a0) * u))
    surface(m, P, lambda u, v: c(u, -.2 + .34 * v, r - .035 * max(0, v - .6) ** 2 * 6 + .02 * math.sin(v * math.pi)), 30, 12, .014)
    surface(m, "Noir", lambda u, v: c(u, .13 + .055 * v, r - .035 - .02 * v), 30, 4, .012); [m.cyl("Acier", c(u, .15, r - .032), .007, .02, "y", 6) for u in (.15, .4, .65, .9)]


def quad(m):
    for z in (AV, AR):
        for s in (-1, 1):
            roue(m, (s * VOIE, RAYON, z), RAYON, .25, s, "crampons", rayon=.5); aile(m, s, z, RAYON + .1, z > 0)
            # Triangles de suspension, amortisseur, étrier
            for y0, y1 in ((.33, .25), (.46, .36)): [tube(m, "NoirMetal", [(s * .13, y0, z + d), (s * (VOIE - .1), y1, z)], .012, False, 10) for d in (-.12, .12)]
            ressort(m, (s * (VOIE - .14), .3, z), (s * .17, .66, z * .9)); tube(m, "Acier", [(s * .08, .3, z), (s * (VOIE - .05), RAYON, z)], .015, False, 12); m.boite("Corail", (s * (VOIE - .1), RAYON + .1, z), (.05, .06, .09), .012, 3)
            tube(m, "Caoutchouc", [(s * .14, .5, z), (s * .24, .46, z + .03), (s * (VOIE - .11), .4, z + .01)], .005, False, 6)
    # ---- Cadre ----
    for s in (-1, 1):
        tube(m, "NoirMetal", [Vector(p) for p in arc_lisse([(s * .15, .32, .82), (s * .15, .28, .4), (s * .17, .26, 0), (s * .15, .28, -.45), (s * .15, .36, -.8)])], .019, False, 12); tube(m, "NoirMetal", arc_lisse([(s * .15, .32, .82), (s * .13, .6, .74), (s * .11, .72, .4), (s * .12, .68, -.1), (s * .13, .66, -.72)]), .017, False, 12)
        tube(m, "NoirMetal", [(s * .15, .29, -.3), (s * .125, .67, -.3)], .014, False, 10); tube(m, "NoirMetal", [(s * .16, .27, .28), (s * .115, .7, .3)], .014, False, 10)
        # Repose-pied à dents, plancher, protection
        m.boite("Noir", (s * .35, .27, .03), (.27, .026, .6), .012, 3); [m.boite("Alu", (s * .35, .293, -.2 + i * .066), (.2, .02, .008), .002) for i in range(8)]; tube(m, "NoirMetal", arc_lisse([(s * .17, .27, .3), (s * .46, .28, .33), (s * .49, .28, .03), (s * .46, .28, -.27), (s * .17, .27, -.24)]), .013, False, 10)
        # Flancs, ouïes, carénage de réservoir
        surface(m, P, lambda u, v, s=s: (s * (.13 + .075 * math.sin(math.pi * min(1, u * 1.1)) ** .7 + .03 * v), .52 + .1 * u + (.2 - .05 * u) * v, .5 - .62 * u - .08 * v), 20, 10, .012); [m.boite("Puce", (s * .222, .64 + i * .03, .22 - i * .03), (.012, .009, .12), .003) for i in range(3)]
        m.texte("Etiquette", "Q-77", (s * .226, .575, .12), .06, "x") if s > 0 else None
        # Phares, clignotants, feux
        galet(m, "Noir", (s * .135, .765, .84), (.19, .125, .12), .6); m.cyl("Chrome", (s * .135, .765, .89), .05, .03, "z", 40, biseau=.004); galet(m, "PhareFourgon", (s * .135, .765, .9), (.08, .08, .03), 1.0); m.anneau("PhareFourgon", (s * .135, .765, .908), .044, .05, .006, "z", 40); galet(m, "VerrePhare", (s * .135, .765, .898), (.16, .1, .05), .6)
        galet(m, "Clignotant", (s * .27, .73, .83), (.06, .035, .05), .6); galet(m, "Noir", (s * .15, .69, -.86), (.13, .07, .05), .6); galet(m, "FeuRouge", (s * .15, .69, -.875), (.11, .05, .05), .6)
    # ---- Moteur ----
    galet(m, "Fonte", (0, .39, .0), (.3, .26, .42), .4); m.cyl("AluBrosse", (.165, .38, -.04), .1, .05, "x", 48, biseau=.012); m.cyl("AluBrosse", (-.165, .38, -.04), .085, .05, "x", 48, biseau=.012); [m.cyl("Acier", (s * .19, .38 + math.sin(a) * .08, -.04 + math.cos(a) * .08), .007, .012, "x", 6) for s in (-1, 1) for a in [i * math.pi / 3 for i in range(6)]]
    for i in range(9): m.boite("Alu", (0, .5 + i * .017, .06), (.21, .006, .2), .002)
    m.boite("Fonte", (0, .57, .06), (.15, .17, .14), .01); m.boite("AluBrosse", (0, .665, .06), (.19, .035, .17), .01, 3); m.cyl("Corail", (.06, .7, .06), .014, .05, "y", 12)
    tube(m, "Acier", arc_lisse([(.06, .56, .15), (.12, .5, .24), (.2, .42, .16), (.21, .42, -.2), (.19, .5, -.5), (.18, .53, -.62)]), .021, False, 14); m.cyl("AluBrosse", (.185, .54, -.72), .055, .3, "z", 40, biseau=.012); m.cyl("Puce", (.185, .54, -.873), .03, .01, "z", 28); m.anneau("Noir", (.185, .54, -.86), .036, .056, .02, "z", 36); [m.boite("Puce", (.185, .597, -.66 - i * .03), (.03, .002, .012), 0) for i in range(5)]
    for i in range(7): m.boite("NoirMetal", (0, .41 + i * .026, .79), (.2, .006, .05), .001)   # radiateur
    # ---- Capot, réservoir, selle ----
    galet(m, P, (0, .75, .58), (.4, .23, .56), .55, 36, 20); galet(m, "Noir", (0, .835, .62), (.17, .1, .36), .5); [m.boite("Puce", (0, .888, .5 + i * .05), (.12, .006, .016), .002) for i in range(5)]; galet(m, P, (0, .8, .2), (.3, .25, .48), .65, 36, 20); m.cyl("Noir", (0, .93, .24), .04, .03, "y", 32, biseau=.008); m.anneau("Alu", (0, .945, .24), .03, .036, .006, "y", 32)
    galet(m, P, (0, .69, -.6), (.36, .14, .46), .55); surface(m, "CuirSiege", lambda u, v: ((v * 2 - 1) * (.105 + .055 * u), .905 - .055 * math.sin(math.pi * u) ** 1.2 - .02 * u - .06 * abs(v * 2 - 1) ** 2.6, .06 - .72 * u), 26, 12, .05); [tube(m, "Etiquette", [((v / 8 - 1) * (.1 + .055 * u), .909 - .055 * math.sin(math.pi * u) ** 1.2 - .02 * u - .06 * abs(v / 8 - 1) ** 2.6, .06 - .72 * u) for v in range(1, 16)], .0022, False, 5) for u in (.3, .62)]
    m.boite("Noir", (0, .8, -.32), (.24, .1, .66), .03, 3)
    # ---- Guidon ----
    k = len(m.formes)
    tube(m, "NoirMetal", [(0, .74, .46), (0, 1.0, .32)], .024, False, 16); barre = arc_lisse([(-.41, 1.03, .2), (-.24, 1.075, .28), (-.09, 1.01, .32), (.09, 1.01, .32), (.24, 1.075, .28), (.41, 1.03, .2)]); tube(m, "Alu", barre, .0125, False, 12); tube(m, "Corail", [(-.13, 1.055, .3), (.13, 1.055, .3)], .02, False, 16)
    for s in (-1, 1):
        tube(m, "Caoutchouc", [(s * .3, 1.062, .255), (s * .42, 1.028, .196)], .0195, False, 16); [m.anneau("Caoutchouc", (s * (.31 + i * .02), 1.059 - i * .0055, .25 - i * .0095), .015, .0225, .006, "x", 16) for i in range(5)]
        tube(m, "Alu", arc_lisse([(s * .27, 1.06, .3), (s * .33, 1.05, .3), (s * .42, 1.03, .255)]), .006, False, 8); m.boite("Noir", (s * .265, 1.075, .275), (.05, .045, .05), .01, 3); surface(m, "Noir", lambda u, v, s=s: (s * (.28 + .17 * u), 1.0 + .12 * v - .03 * u, .325 - .11 * u ** 2), 10, 6, .01)
        tube(m, "Caoutchouc", arc_lisse([(s * .25, 1.07, .28), (s * .16, 1.1, .36), (s * .06, .95, .44)]), .005, False, 6); m.tuyau("Noir", [(s * .27, 1.08, .27), (s * .33, 1.2, .25), (s * .35, 1.24, .25)], .007); galet(m, "Noir", (s * .36, 1.28, .25), (.13, .085, .03), .6); m.boite("Miroir", (s * .36, 1.28, .2335), (.11, .068, .003), .012, 3)
    import interieur as I
    I.compteurs(m, (0, 1.115, .31), 30, .17, .085, False); c, n = (0, .9, .375), Vector((0, .26, -.14)).normalized(); m.points["Volant"] = c; m.points["VolantAxe"] = tuple(Vector(c) + n * .1); m.points["Oeil"] = (0, 1.5, -.2)
    I.piece(m, "Volant", c, m.formes[k:])
    # ---- Pare-chocs, porte-bagages, treuil, bas ----
    for y, l in ((.46, .2), (.63, .17)): tube(m, "NoirMetal", arc_lisse([(-l, y - .04, .8), (-l, y, 1.0), (l, y, 1.0), (l, y - .04, .8)]), .016, False, 12)
    for x in (-.12, .12): tube(m, "NoirMetal", [(x, .46, 1.0), (x, .63, 1.0)], .012, False, 10)
    m.boite("AluBrosse", (0, .37, .86), (.34, .13, .02), .01, 3); m.cyl("NoirMetal", (0, .5, .93), .035, .16, "x", 28, biseau=.006); m.cyl("Acier", (0, .5, .93), .037, .09, "x", 28); m.boite("Corail", (0, .5, 1.0), (.03, .05, .02), .006, 3)
    for z0, z1, y, l in ((-.42, -.9, .82, .27), (.42, .86, .9, .22)):
        tube(m, "NoirMetal", arc_lisse([(-l, y, z0), (-l, y, z1), (l, y, z1), (l, y, z0)], ferme=True), .012, True, 10); [tube(m, "NoirMetal", [(-l, y, z0 + (z1 - z0) * i / 5), (l, y, z0 + (z1 - z0) * i / 5)], .008, False, 8) for i in range(1, 5)]
        for s in (-1, 1): tube(m, "NoirMetal", [(s * l * .6, y - .16, (z0 + z1) / 2), (s * l * .9, y, (z0 + z1) / 2)], .01, False, 8)
    m.boite("Noir", (0, .55, -.9), (.3, .15, .014), .006, 3); m.boite("Etiquette", (0, .55, -.909), (.26, .11, .006), .004, 3); m.texte("Puce", "Q-77", (0, .55, -.9128), .08); m.boite("AluBrosse", (0, .245, 0), (.3, .012, 1.0), .004)
    for s in (-1, 1): m.cyl("NeonVehicule", (s * .13, .24, 0), .012, 1.0, "z", 12)


def arc_lisse(pts, n=7, ferme=False):
    """Courbe souple qui passe par des points (Catmull-Rom)."""
    p = [Vector(q) for q in pts]; k = len(p); r = []; at = (lambda i: p[i % k]) if ferme else (lambda i: p[max(0, min(k - 1, i))])
    for i in range(k if ferme else k - 1):
        a, b, c, d = at(i - 1), at(i), at(i + 1), at(i + 2)
        for j in range(n): t = j / n; r.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return r if ferme else r + [p[-1]]
