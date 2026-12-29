"""Collection 0.23 : boîtiers Panda, Arcade et Hi-Fi pour tous ; Bambou, Hublot, Récif et Volcan pour les îles, avec leurs pièces assorties.

    python collection.py modeles [identifiant...]  -> Assets/AIIndustry/Art/Composants/*.fbx et materiaux.json
    python collection.py photos <dossier> [identifiant...]
"""
import math, random, sys
from pathlib import Path
import bpy  # noqa: F401  (avant mathutils)
from mathutils import Matrix
import composants as C
from bateaux import surface

F, pi = dict, math.pi
C.MATERIAUX.update({"LagonMetal": ((20, 146, 160), .7, .26, 0), "CorailMetal": ((236, 92, 78), .5, .3, 0), "Nacre": ((240, 230, 224), .3, .16, 0), "Basalte": ((40, 37, 41), .1, .62, 0), "BasalteClair": ((62, 57, 62), .1, .56, 0),
                    "LedLave": ((255, 84, 18), 0, .4, 5), "BleuMarine": ((20, 46, 84), 0, .46, 0), "BambouVernis": ((214, 180, 106), 0, .36, 0), "BambouNoeud": ((150, 112, 58), 0, .5, 0), "SableDore": ((232, 208, 158), 0, .95, 0), "EauProfonde": ((8, 58, 92), 0, .2, 0),
                    "Laiton": ((222, 172, 82), 1, .22, 0), "JauneVif": ((250, 200, 40), 0, .3, 0), "CableLagon": ((24, 168, 176), 0, .55, 0), "CableLave": ((240, 84, 24), 0, .5, 0)})


def ovale(cu, cv, ru, rv, t=0, n=40, a0=0, a1=2 * pi):
    """Points d'une ellipse tournée de t, dans le plan de la façade (u : largeur, v : hauteur)."""
    p = [(math.cos(a0 + (a1 - a0) * i / n) * ru, math.sin(a0 + (a1 - a0) * i / n) * rv) for i in range(n)]
    return [(cu + u * math.cos(t) - v * math.sin(t), cv + u * math.sin(t) + v * math.cos(t)) for u, v in p]


def dome(m, mat, x, cu, cv, ru, rv, e, t=0):
    """Demi-galet bombé, posé sur la façade."""
    def f(a, b):
        q, k = a * 2 * pi, math.sin(b * pi / 2); u, v = math.cos(q) * ru * k, math.sin(q) * rv * k
        return x + e * math.cos(b * pi / 2) ** .75, cv + u * math.sin(t) + v * math.cos(t), cu + u * math.cos(t) - v * math.sin(t)
    surface(m, mat, f, 48 if ru > .02 else 24, 12 if ru > .02 else 6, 0, True, (1, 0, 0))


def panda(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """La tête d'un panda qui dort debout, une pousse de bambou à la main."""
    m.boite("Menthe", (xf + .002, hy / 2, mz), (.012, hy - .008, pz - .004), .005, 4); x = xf + .008; cy = hy * .66; r = pz * .43
    dome(m, "Blanc", x - .001, mz, cy, r, r * .86, .017)
    for a in (-1, 1):
        dome(m, "Noir", x + .008, mz + a * r * .44, cy + r * .06, r * .235, r * .30, .011, a * -.5); dome(m, "Blanc", x + .0186, mz + a * r * .40, cy + r * .09, r * .10, r * .10, .003); dome(m, "Laque", x + .0214, mz + a * r * .39, cy + r * .09, r * .062, r * .066, .002)
        m.decoupe("LedBlanche", ovale(mz + a * r * .39 + r * .025, cy + r * .115, r * .018, r * .018, 0, 16), "x", x + .0232, x + .0240); dome(m, "Rose", x + .0105, mz + a * r * .66, cy - r * .26, r * .12, r * .075, .004)
        # oreilles posées sur le dessus, pattes en bas
        m.cyl("Noir", (lx + av * .35, hy + .012, mz + a * pz * .33), .031, .030, "x", 40, biseau=.008); m.cyl("Rose", (lx + av * .35 + .0154, hy + .013, mz + a * pz * .33), .017, .003, "x", 32, biseau=.001)
        dome(m, "Noir", x - .001, mz + a * pz * .30, hy * .085, pz * .14, hy * .060, .020); [dome(m, "Rose", x + .0170, mz + a * pz * .30 + u, hy * .085 + v, q, q, .003) for u, v, q in ((0, -.004, .009), (-.011, .011, .0042), (0, .014, .0042), (.011, .011, .0042))]
    dome(m, "Laque", x + .0150, mz, cy - r * .20, r * .095, r * .065, .005); m.tuyau("Laque", [(x + .0165, cy - r * .26, mz), (x + .0165, cy - r * .33, mz)], .0012)
    for a in (-1, 1): m.tuyau("Laque", [(x + .0163, cy - r * .33, mz), (x + .0163, cy - r * .385, mz + a * r * .06), (x + .0158, cy - r * .37, mz + a * r * .13), (x + .0150, cy - r * .32, mz + a * r * .17)], .0012)
    # bras noir qui tient la pousse de bambou, et lueur sur le ventre
    m.boite("Noir", (x + .002, hy * .355, mz), (.012, hy * .085, pz - .006), .005, 4); u = mz - pz * .16
    m.cyl("Vert", (x + .016, hy * .345, u), .0072, hy * .30, "y", 20, biseau=.001); [m.anneau("Sapin", (x + .016, hy * (.23 + .075 * i), u), .0068, .0082, .003, "y", 24) for i in range(4)]
    for i, (v, s, t) in enumerate(((.50, 1, .5), (.485, -1, .7), (.44, 1, .2), (.27, -1, .4))): m.decoupe("Vert" if i % 2 else "Menthe", ovale(u + s * .021, hy * v + .008, .021, .0062, s * t), "x", x + .0170, x + .0182)
    dome(m, "Noir", x + .006, u, hy * .355, .021, .018, .021); m.anneau(m.led, (x + .001, hy * .20, mz + pz * .16), .0165, .0190, .003, "x", 48); m.texte("Puce", "KOLM", (x + .0004, hy * .20, mz + pz * .16), .0088, "x", .0004)


FUSEE = ("....#....", "...###...", "..##.##..", "..##.##..", "..#####..", ".#######.", "##.###.##", "#..###..#")


def arcade(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Borne d'arcade : fronton lumineux, écran à gros pixels, manette, boutons et monnayeur."""
    m.boite("Nuit", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016); y1 = hy - .010
    m.boite("Violet", (xf + .010, y1 - .028, mz), (.026, .056, pz - .004), .006, 4); m.boite("LedRose", (xf + .0232, y1 - .028, mz), (.0010, .042, pz - .026), .0004); m.texte("Laque", "ARCADE", (xf + .0240, y1 - .028, mz), .034, "x", .0006)
    for a in (-1, 1): m.boite("LedCyan", (xf + .0060, hy * .52, mz + a * (pz / 2 - .006)), (.0030, hy * .68, .0030), .0006)
    # écran
    ey, eh = hy * .655, hy * .30; m.boite("Laque", (xf + .004, ey, mz), (.012, eh, pz - .030), .004, 3); m.boite("Puce", (xf + .0102, ey, mz), (.0010, eh - .020, pz - .050), .0003); pas = (pz - .072) / 15
    def pixel(c, l, mat): m.boite(mat, (xf + .0110, ey - eh / 2 + .020 + l * pas, mz + (c - 7) * -pas), (.0010, pas * .88, pas * .88), 0)
    for j, ligne in enumerate(FUSEE): [pixel(3 + i, 10.5 - j, "LedRose" if j in (2, 3) and 3 <= i <= 5 else "LedCyan") for i, q in enumerate(ligne) if q == "#"]
    for c, l, mat in ((6, 2.5, "LedAmbre"), (7, 2.5, "LedAmbre"), (8, 2.5, "LedAmbre"), (6.5, 1.5, "LedRouge"), (7.5, 1.5, "LedRouge"), (7, .5, "LedRouge")): pixel(c, l, mat)   # une fusée qui décolle
    for c, l in ((0, 9), (13, 4), (1, 3), (14, 10), (12, 1), (13, 7), (2, 6), (0, 0)): pixel(c, l, "LedBlanche")
    # pupitre incliné
    py = hy * .395; m.decoupe("Violet", [(xf, py - .030), (xf + .046, py - .022), (xf + .046, py - .012), (xf + .006, py + .032), (xf, py + .032)], "z", mz - pz / 2 + .004, mz + pz / 2 - .004); inc = Matrix.Rotation(-.74, 3, "Y")
    def pose(t, z): return xf + .046 - .040 * t, py - .012 + .044 * t, z
    bx, by, bz = pose(.42, mz - pz * .27); m.cyl("Laque", (bx, by + .002, bz), .0155, .006, "x", 36, biseau=.002); m.tuyau("Chrome", [(bx, by, bz), (bx + .016, by + .018, bz)], .0034); m.cyl("LedRouge", (bx + .019, by + .021, bz), .0105, .019, "y", 32, biseau=.0085)
    for i, (t, u, mat) in enumerate(((.62, .02, "JauneVif"), (.62, .19, "LedCyan"), (.62, .36, "LedVerte"), (.24, .06, "LedRose"), (.24, .23, "Corail"), (.24, .40, "LedAmbre"))): x, y, z = pose(t, mz + pz * u); m.cyl("Laque", (x + .001, y + .001, z), .0112, .006, "x", 32, biseau=.001); m.cyl(mat, (x + .004, y + .003, z), .0088, .008, "x", 32, biseau=.002)
    # bas : haut-parleur et monnayeur
    m.boite("NoirMetal", (xf + .004, hy * .185, mz), (.010, hy * .25, pz - .028), .003, 3); m.maille("Gris", (xf + .0096, hy * .225, mz - pz * .16), (pz * .40, hy * .13), .0070, .0014, .0012, "x", True)
    m.boite("AluBrosse", (xf + .0098, hy * .195, mz + pz * .22), (.004, hy * .19, pz * .27), .0012); [m.boite("Laque", (xf + .0120, hy * .245, mz + pz * (.22 + a * .06)), (.0010, .022, .0032), .0002) for a in (-1, 1)]
    m.boite("LedRouge", (xf + .0120, hy * .200, mz + pz * .22), (.0010, .010, .030), .0004); m.texte("Puce", "1 PIÈCE", (xf + .0127, hy * .200, mz + pz * .22), .0068, "x", .0002); m.boite("Puce", (xf + .0118, hy * .135, mz + pz * .22), (.0012, .022, .028), .0010)


def hifi(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Chaîne hi-fi des années 70 : noyer, aiguilles éclairées, gros bouton cranté et enceinte."""
    m.boite("Meleze", (xf - .001, hy / 2, mz), (.010, hy - .004, pz), .003, 3); x = xf + .004; l = pz - .024
    m.boite("AluBrosse", (x + .002, hy * .715, mz), (.007, hy * .50, l), .0015); x2 = x + .0056
    for a in (-1, 1):   # deux vumètres
        u, v = mz + a * l * .245, hy * .885; m.boite("Laque", (x2, v, u), (.004, hy * .115, l * .45), .002, 3); m.boite("LedAmbre", (x2 + .0020, v, u), (.0006, hy * .092, l * .40), .0004); bas = v - hy * .038
        for i in range(9): an = pi * (.22 + .56 * i / 8); m.decoupe("Laque" if i > 2 else "LedRouge", [(u + math.cos(an) * r + s * .0006 * math.sin(an), bas + math.sin(an) * r - s * .0006 * math.cos(an)) for r, s in ((.026, -1), (.031 + .002 * (i % 2 == 0), -1), (.031 + .002 * (i % 2 == 0), 1), (.026, 1))], "x", x2 + .0022, x2 + .0028)
        an = pi * (.42 if a < 0 else .52); m.tuyau("Laque", [(x2 + .0032, bas, u), (x2 + .0032, bas + math.sin(an) * .030, u + math.cos(an) * .030)], .0006); m.cyl("Laque", (x2 + .0030, bas, u), .0042, .002, "x", 24)
    # gros bouton de volume et ses crans
    v = hy * .690; m.cyl("NoirMetal", (x2 + .001, v, mz), .0400, .003, "x", 72); [m.cyl("LedAmbre" if i < 15 else "Gris", (x2 + .0028, v + math.sin(q) * .0360, mz + math.cos(q) * .0360), .0011, .001, "x", 10) for i, q in enumerate(pi * (-.25 + 1.5 * k / 24) for k in range(25))]
    m.cyl("AluBrosse", (x2 + .013, v, mz), .0310, .024, "x", 72, biseau=.0016); [m.boite("Acier", (x2 + .012, v + math.sin(q) * .0310, mz + math.cos(q) * .0310), (.018, .0012, .0012), 0, rot=Matrix.Rotation(q, 3, "X")) for q in (k * pi / 24 for k in range(48))]; m.boite("Laque", (x2 + .0254, v + .018, mz), (.0008, .016, .0024), .0003)
    for a in (-1, 1): m.cyl("AluBrosse", (x2 + .006, v + .022, mz + a * l * .40), .0095, .012, "x", 36, biseau=.001); m.cyl("AluBrosse", (x2 + .006, v - .022, mz + a * l * .40), .0095, .012, "x", 36, biseau=.001); [m.boite("Laque", (x2 + .0124, v + b * .022 + .005, mz + a * l * .40), (.0006, .007, .0014), 0) for b in (-1, 1)]
    for i in range(7): u = mz + (i - 3) * l * .125; m.boite("Laque", (x2, hy * .525, u), (.0016, hy * .068, .0030), .0004); m.boite("Gris", (x2 + .004, hy * (.525 + .024 * math.sin(i * 1.9)), u), (.008, .0065, .0125), .0012)   # égaliseur
    # enceinte derrière sa grille
    v = hy * .235; r = min(l * .40, hy * .185); m.boite("Laque", (x + .001, v, mz), (.004, hy * .42, l), .002, 3); m.cyl("NoirMetal", (x + .004, v, mz), r, .004, "x", 72); m.anneau("AluBrosse", (x + .006, v, mz), r - .003, r + .003, .008, "x", 96)
    m.cyl("CuirCognac" if "CuirCognac" in C.MATERIAUX else "Cuir", (x + .0065, v, mz), r * .80, .004, "x", 72, r2=r * .55); m.anneau("Caoutchouc", (x + .0070, v, mz), r * .80, r * .92, .006, "x", 72); m.cyl("Laque", (x + .010, v, mz), r * .30, .007, "x", 48, biseau=.003)
    for a in (-1, 1): m.cyl("Laiton", (x + .006, v + hy * .175, mz + a * l * .40), .004, .003, "x", 6); m.cyl("Laiton", (x + .006, v - hy * .175, mz + a * l * .40), .004, .003, "x", 6)
    m.texte("Laiton", "KOLM STÉRÉO", (x + .0034, hy * .036, mz), .0090, "x", .0005)


def bambou(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Tiges de bambou serrées par des liens de corde, et une petite lanterne."""
    g = random.Random(5); n = 9; d = (pz - .004) / n; m.boite("LedAmbre", (xf - .0005, hy / 2, mz), (.0020, hy - .030, pz - .016), .0004)
    for i in range(n):
        u = mz - pz / 2 + .002 + d * (i + .5); h = hy - .004 - g.uniform(0, .010); m.cyl("BambouVernis", (xf + .008, h / 2 + .002, u), d * .465, h, "y", 24, biseau=.0008); v = g.uniform(.02, .07)
        while v < h - .02: m.anneau("BambouNoeud", (xf + .008, v, u), d * .43, d * .505, .0036, "y", 28); m.anneau("BambouVernis", (xf + .008, v + .0034, u), d * .43, d * .490, .0024, "y", 28); v += g.uniform(.085, .125)
    for v in (.16, .84):
        for k in range(4): m.boite("BambouNoeud", (xf + .0205, hy * v + (k - 1.5) * .0052, mz), (.0042, .0046, pz + .002), .0018, 3)
        for a in (-1, 1): m.boite("BambouNoeud", (xf + .0215, hy * v, mz + a * pz * .22), (.0050, .030, .0050), .0020, 3, rot=Matrix.Rotation(.6 * a, 3, "X"))
    # lanterne ronde et feuilles
    y, u = hy * .60, mz + pz * .10; m.tuyau("BambouNoeud", [(xf + .024, hy * .83, u), (xf + .030, y + .045, u)], .0012)
    for i in range(7): t = (i - 3) / 3.2; r = .031 * math.sqrt(1 - t * t * .72); m.cyl("LedAmbre" if i % 2 == 0 else "BambouNoeud", (xf + .030, y + t * .036, u), r if i % 2 == 0 else r + .0012, .0104 if i % 2 == 0 else .0016, "y", 40, biseau=.0004)
    for a in (-1, 1): m.cyl("Laque", (xf + .030, y + a * .040, u), .015, .005, "y", 32, biseau=.001)
    for i, (v, s, t) in enumerate(((.42, -1, .5), (.39, -1, -.3), (.36, -1, .1), (.34, -1, .9), (.30, 1, .4), (.27, 1, -.2))): m.decoupe("Feuille" if i % 2 else "FeuilleClaire", ovale(mz - pz * .12 + s * .030, hy * v, .034, .0085, s * t), "x", xf + .0215 + i * .0008, xf + .0225 + i * .0008)
    m.boite("Meleze", (xf + .0225, hy * .075, mz), (.006, .026, .078), .003, 3); m.texte("Laiton", "KOLM", (xf + .0256, hy * .075, mz), .0150, "x", .0006)


def poisson(m, mat, bande, x, u, v, t, s=1):
    m.decoupe(mat, ovale(u, v, t, t * .56), "x", x, x + .0024); m.decoupe(mat, [(u - s * t * .8, v), (u - s * t * 1.55, v + t * .55), (u - s * t * 1.35, v), (u - s * t * 1.55, v - t * .55)][::s], "x", x, x + .0018); m.decoupe(mat, [(u - t * .4, v + t * .42), (u + t * .3, v + t * .46), (u - s * t * .35, v + t * .92)], "x", x, x + .0016)
    m.boite(bande, (x + .0026, v, u + s * t * .22), (.0006, t * 1.02, t * .20), 0); m.cyl("Laque", (x + .0027, v + t * .12, u + s * t * .62), t * .11, .0008, "x", 14)


def hublot(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Porte de bateau bleu marine : grand hublot de laiton ouvert sur le fond de l'eau, ancre et cordage."""
    m.boite("BleuMarine", (xf + .002, hy / 2, mz), (.010, hy - .006, pz - .002), .004, 3); x = xf + .007; cy = hy * .62; r = pz * .385
    for i in range(1, 6): m.boite("Puce", (x + .0001, hy / 2, mz - pz / 2 + pz * i / 6), (.0006, hy - .016, .0012), 0)
    m.cyl("EauProfonde", (x + .001, cy, mz), r, .004, "x", 80); m.cyl("LedCyan", (x + .0016, cy, mz), r * .985, .0030, "x", 80); m.cyl("EauProfonde", (x + .0024, cy, mz), r * .93, .0030, "x", 80)
    for k in range(3): m.decoupe(("LagonMetal", "LedCyan", "EauProfonde")[k], [(mz + r * .9 * t, cy - r * (.30 + .18 * k) + r * .05 * math.sin(t * 7 + k * 1.7)) for t in [-1 + i / 14 for i in range(29)] if t * t * .81 + (.30 + .18 * k) ** 2 < .80] + [(mz + r * .55, cy - r * .72), (mz - r * .55, cy - r * .72)], "x", x + .0036 + k * .0006, x + .0044 + k * .0006)
    poisson(m, "Corail", "Blanc", x + .0040, mz - r * .22, cy + r * .28, .0165); poisson(m, "JauneVif", "Laque", x + .0046, mz + r * .36, cy + r * .02, .0115, -1); [m.anneau("LedBlanche", (x + .0046, cy + r * q, mz + r * p), .0016, .0026 + .0008 * i, .0006, "x", 20) for i, (p, q) in enumerate(((.10, .42), (.14, .56), (.08, .68)))]
    m.anneau("Laiton", (x + .006, cy, mz), r - .004, r + .017, .014, "x", 96); m.anneau("Laiton", (x + .0135, cy, mz), r + .001, r + .008, .004, "x", 96)
    for i in range(12): an = i * pi / 6; m.cyl("Laiton", (x + .0142, cy + math.sin(an) * (r + .0125), mz + math.cos(an) * (r + .0125)), .0040, .004, "x", 6)
    m.boite("Laiton", (x + .006, cy, mz + r + .018), (.012, .040, .012), .003, 3); [m.cyl("Laiton", (x + .012, cy + a * .015, mz + r + .018), .0052, .012, "y", 20, biseau=.001) for a in (-1, 1)]
    # ancre, dans une boucle de cordage
    v = hy * .200; m.boite("Laiton", (x + .003, v + .002, mz), (.006, .068, .0068), .002, 3); m.anneau("Laiton", (x + .003, v + .041, mz), .0050, .0086, .005, "x", 32); m.boite("Laiton", (x + .003, v + .024, mz), (.006, .0058, .034), .002, 3)
    m.decoupe("Laiton", ovale(mz, v - .004, .0340, .0320, 0, 28, pi, 2 * pi) + [(mz + .034, v - .004)] + ovale(mz, v - .004, .0255, .0225, 0, 28, 2 * pi, pi), "x", x, x + .006)
    for a in (-1, 1): m.decoupe("Laiton", [(mz + a * .0190, v - .006), (mz + a * .0400, v - .004), (mz + a * .0345, v + .015)][::a], "x", x, x + .0064)
    m.tuyau("BambouVernis", [(x + .004, v + .012 + math.sin(q) * .058, mz + math.cos(q) * pz * .40) for q in (i * 2 * pi / 40 for i in range(41))], .0042); m.texte("Laiton", "KOLM", (x + .0004, hy * .036, mz), .0110, "x", .0006)


def recif(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Un morceau de récif derrière une vitre épaisse : coraux, anémones, poissons et bulles."""
    g = random.Random(12); m.boite("EauProfonde", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .001); u0, u1 = mz - pz / 2 + .012, mz + pz / 2 - .012
    for i in range(6): u = mz + (i - 2.5) * pz * .15; m.decoupe("LedCyan", [(u, hy - .016), (u + .0035, hy - .016), (u - .010 + .004 * (i % 3), hy * (.50 + .05 * (i % 3))), (u - .012, hy * (.50 + .05 * (i % 3)))], "x", xf + .0012, xf + .0018)   # rayons de lumière
    m.decoupe("SableDore", [(u0, .010)] + [(u1 - (u1 - u0) * (1 - i / 20), .034 + .008 * math.sin(i * .9)) for i in range(21)] + [(u1, .010)], "x", xf + .001, xf + .022)
    def branche(x, y, u, a, l, r, mat, n):
        y2, u2 = y + math.cos(a) * l, u + math.sin(a) * l
        if not u0 + .004 < u2 < u1 - .004: return
        m.tuyau(mat, [(x, y, u), (x + .0010, (y + y2) / 2 + .002, (u + u2) / 2), (x + .002, y2, u2)], r)
        if n: [branche(x + .001, y2, u2, a + s * g.uniform(.28, .62), l * g.uniform(.66, .86), r * .80, mat, n - 1) for s in (-1, 1)]
        else: m.cyl("Blanc" if mat != "LedRose" else mat, (x + .002, y2, u2), r * 1.10, r * 2, "y", 10, biseau=r * .7)
    for u, a, l, r, mat, n, x in ((-.33, .10, .058, .0062, "Corail", 4, .008), (.30, -.12, .050, .0054, "LedRose", 4, .007), (.02, .05, .036, .0050, "Violet", 3, .013), (-.12, -.25, .028, .0044, "JauneVif", 3, .017), (.40, .05, .026, .0040, "Menthe", 3, .017)): branche(xf + x, .030, mz + pz * u, a, l, r, mat, n)
    for u, v, r, mat in ((.16, .036, .020, "Rose"), (-.24, .034, .016, "Menthe")):   # anémones
        for i in range(17): t = (i / 16 - .5) * 2.4; m.tuyau(mat, [(xf + .018, v, mz + pz * u), (xf + .020, v + r * math.cos(t) * .9, mz + pz * u + r * math.sin(t) * .8), (xf + .022, v + r * math.cos(t) * 1.5, mz + pz * u + r * math.sin(t) * 1.25 + .003 * math.sin(i * 2.3))], .0017)
    for mat, b, u, v, t, s in (("Corail", "Blanc", -.10, .64, .017, 1), ("JauneVif", "Laque", .22, .72, .013, -1), ("Bleu", "JauneVif", .06, .84, .015, 1), ("JauneVif", "Laque", -.26, .80, .010, 1), ("Corail", "Blanc", .28, .53, .011, -1)): poisson(m, mat, b, xf + .010, mz + pz * u, hy * v, t, s)
    for i in range(14): m.anneau("LedBlanche", (xf + .012, hy * g.uniform(.45, .95), g.uniform(u0, u1)), .0012, g.uniform(.0020, .0040), .0006, "x", 18)
    for a in (-1, 1): m.boite(fin, (xf + .012, hy / 2, mz + a * (pz / 2 - .005)), (.030, hy - .006, .010), .003, 3); m.boite(fin, (xf + .012, hy / 2 + a * (hy / 2 - .007), mz), (.030, .014, pz), .003, 3)
    m.boite("VerrePhare", (xf + .0245, hy / 2, mz), (.0024, hy - .026, pz - .018), .0004); m.texte("Puce", "KOLM", (xf + .0272, .0078, mz), .0090, "x", .0003)



def volcan(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Orgues de basalte : la lave brille entre les colonnes, de plus en plus vive vers le bas."""
    g = random.Random(3); m.boite("LedLave", (xf - .001, hy / 2, mz), (.004, hy - .010, pz - .008), .001); r = pz / 9.2; dx, dy = r * math.sqrt(3), r * 1.5; lignes = int((hy - .006) / dy) + 2; b0, b1 = mz - pz / 2 + .002, mz + pz / 2 - .002
    for j in range(lignes):
        for i in range(-6, 7):
            u, v = mz + (i + .5 * (j % 2)) * dx, .004 + j * dy; t = v / hy; k = .84 + .13 * min(1, t * 1.25); e = .010 + .014 * g.random() + .010 * (1 - abs(2 * t - 1))
            p = [(min(b1, max(b0, u + math.sin(q * pi / 3) * r * k)), min(hy - .004, max(.004, v + math.cos(q * pi / 3) * r * k))) for q in range(6)]
            if max(a for a, _ in p) - min(a for a, _ in p) < .008 or max(b for _, b in p) - min(b for _, b in p) < .008: continue
            propre = [q for n, q in enumerate(p) if math.dist(q, p[n - 1]) > 1e-4]
            if len(propre) < 3: continue
            m.decoupe("BasalteClair" if g.random() < .28 else "Basalte", propre, "x", xf, xf + e)
            if g.random() < .16 and t < .55: c = (sum(a for a, _ in propre) / len(propre), sum(b for _, b in propre) / len(propre)); m.decoupe("LedLave", [(c[0] + (a - c[0]) * .42, c[1] + (b - c[1]) * .42) for a, b in propre], "x", xf + e, xf + e + .0008)
    for i in range(4):   # coulées qui débordent du bord supérieur
        u = mz + (i - 1.5) * pz * .23; l = hy * (.10 + .07 * ((i * 5) % 3)); m.tuyau("LedLave", [(xf + .004, hy + .003, u), (xf + .034, hy + .001, u + .002), (xf + .037, hy - l * .5, u - .003), (xf + .036, hy - l, u + .002)], .0042); m.cyl("LedLave", (xf + .036, hy - l, u + .002), .0056, .010, "y", 20, biseau=.004)
    m.boite("Basalte", (lx * .52, hy + .004, mz), (lx * .30, .010, pz * .5), .004, 2); m.boite("LedLave", (lx * .52, hy + .0094, mz), (lx * .24, .0012, pz * .38), .0004)
    m.boite("Laque", (xf + .036, .040, mz), (.004, .026, .084), .002, 3); m.texte("LedLave", "KOLM", (xf + .0382, .040, mz), .0160, "x", .0006)


C.FACADES.update(panda=panda, arcade=arcade, hifi=hifi, bambou=bambou, hublot=hublot, recif=recif, volcan=volcan)
petit, moyen, grand = F(lx=.42, hy=.46), F(lx=.42, hy=.46), F(lx=.45, hy=.48)
PIECES = {
    "boitier-panda": (C.boitier, F(corps="Blanc", cadre="Blanc", facade="panda", fin="Noir", pale="Blanc", led="LedRose", **petit)),
    "boitier-arcade": (C.boitier, F(corps="Nuit", cadre="Violet", facade="arcade", fin="Violet", pale="Gris", led="LedRose", **moyen)),
    "boitier-hifi": (C.boitier, F(corps="NoirMetal", cadre="Meleze", facade="hifi", fin="Laiton", pale="Gris", led="LedAmbre", **moyen)),
    "boitier-bambou": (C.boitier, F(corps="Blanc", cadre="BambouVernis", facade="bambou", fin="BambouNoeud", pale="Blanc", led="LedAmbre", **moyen)),
    "boitier-hublot": (C.boitier, F(corps="Blanc", cadre="BleuMarine", facade="hublot", fin="Laiton", pale="Gris", led="LedCyan", **grand)),
    "boitier-recif": (C.boitier, F(corps="Nacre", cadre="Nacre", facade="recif", fin="Nacre", pale="Blanc", led="LedCyan", **grand)),
    "boitier-volcan": (C.boitier, F(corps="Basalte", cadre="Basalte", facade="volcan", fin="BasalteClair", pale="Gris", led="LedLave", **grand)),
    "carte-mere-b5-panda": (C.carte_mere, F(grand=True, pcb="CircuitNoir", acc="Blanc", gamme=2, nom="B5 PANDA", led="LedRose")), "carte-mere-b5-arcade": (C.carte_mere, F(grand=True, pcb="CircuitViolet", acc="Violet", gamme=3, nom="B5 ARCADE", led="LedCyan")),
    "carte-mere-b5-lagon": (C.carte_mere, F(grand=True, pcb="CircuitNoir", acc="LagonMetal", gamme=3, nom="B5 LAGON", led="LedCyan")), "carte-mere-c6-volcan": (C.carte_mere, F(grand=True, pcb="CircuitNoir", acc="Basalte", gamme=3, nom="C6 VOLCAN", led="LedLave")),
    "processeur-18": (C.processeur, F(nom="18X", support="B5", ligne="Rose")), "processeur-24": (C.processeur, F(nom="24X", support="B5", ligne="Violet")), "processeur-36": (C.processeur, F(nom="36X", support="B5", ligne="LagonMetal")),
    "processeur-pro-48": (C.processeur, F(nom="PRO 48", support="C6", ligne="Or", large=True)), "processeur-pro-160": (C.processeur, F(nom="PRO 160", support="C6", ligne="CorailMetal", large=True)),
    "refroidisseur-panda": (C.refroidisseur, F(tours=1, ailettes="Blanc", sommet="Noir", pale="Noir", eclaire=True, led="LedRose")), "refroidisseur-alize": (C.refroidisseur, F(tours=2, ailettes="LagonMetal", sommet="Nacre", pale="Blanc", eclaire=True, led="LedCyan")),
    "watercooling-arcade": (C.watercooling, F(corps="Nuit", tuyaux="CableViolet", pale="Violet", led="LedRose", acc="Violet", ecran="GO!")), "watercooling-lagon": (C.watercooling, F(corps="Nacre", tuyaux="CableLagon", pale="LagonMetal", led="LedCyan", acc="LagonMetal", ecran="26°")),
    "watercooling-volcan": (C.watercooling, F(corps="Basalte", tuyaux="CableLave", pale="Gris", led="LedLave", acc="Laiton", ecran="39°")),
    "memoire-ddr5-32-panda": (C.memoire, F(n=2, h=.045, coque="Blanc", acc="Noir", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedRose")), "memoire-ddr5-72": (C.memoire, F(n=2, h=.046, coque="Violet", acc="JauneVif", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedCyan")),
    "memoire-ddr5-160": (C.memoire, F(n=2, h=.048, coque="LagonMetal", acc="Nacre", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedCyan")), "memoire-ddr5-768": (C.memoire, F(n=2, h=.050, coque="Basalte", acc="Laiton", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedLave")),
    "stockage-1500": (C.stockage, F(go=1500, radiateur="Blanc", acc="Noir")), "stockage-2500": (C.stockage, F(go=2500, radiateur="Violet", acc="JauneVif")), "stockage-12000": (C.stockage, F(go=12000, radiateur="LagonMetal", acc="Nacre")), "stockage-64000": (C.stockage, F(go=64000, radiateur="Basalte", acc="CorailMetal")),
    "alimentation-800": (C.alimentation, F(watts=800, coque="Blanc", acc="Rose", prises=5)), "alimentation-1100": (C.alimentation, F(watts=1100, coque="Nuit", acc="JauneVif", prises=5, fond="Violet", encre="Etiquette")),
    "alimentation-1800": (C.alimentation, F(watts=1800, coque="Nacre", acc="LagonMetal", prises=6)), "alimentation-3200": (C.alimentation, F(watts=3200, coque="Basalte", acc="CorailMetal", prises=6, fond="Laque", encre="Etiquette")),
    "graphique-11": (C.carte_graphique, F(nom="11 PANDA", L=.23, ep=.042, P=.112, n=2, coque="Blanc", acc="Noir", led="LedRose", style="epure")), "graphique-18": (C.carte_graphique, F(nom="18 ARCADE", L=.285, ep=.050, P=.122, n=3, coque="Nuit", acc="JauneVif", rang=2, led="LedRose", style="facettes")),
    "graphique-36": (C.carte_graphique, F(nom="36 CORAIL", L=.330, ep=.060, P=.130, n=3, coque="CorailMetal", acc="Nacre", rang=2, led="LedAmbre", style="facettes")), "graphique-72": (C.carte_graphique, F(nom="72 LAGON", L=.340, ep=.064, P=.134, n=3, coque="LagonMetal", acc="Nacre", rang=2, led="LedCyan", style="ecran")),
    "graphique-pro-384": (C.carte_graphique, F(nom="PRO 384", L=.335, ep=.064, P=.134, n=2, coque="Basalte", acc="Laiton", rang=2, led="LedLave", style="facettes")),
    "cables-lagon": (C.cables, F(couleur="CableLagon")), "cables-lave": (C.cables, F(couleur="CableLave")), "cordon-lagon-12": (C.cordon, F(metres=12, couleur="CableLagon")), "reseau-lagon-20": (C.reseau, F(metres=20, couleur="CableLagon")),
}
C.COMPOSANTS.update(PIECES); C.VUES.update({n: (1.0, -.9, .26) for n in PIECES if n.startswith("boitier-")})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or PIECES: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = Path(sys.argv[2])
        for n in sys.argv[3:] or PIECES: C.photo(n)
