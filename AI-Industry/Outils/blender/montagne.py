"""Véhicules de la montagne : le Tout-terrain à benne et la Chenillette. Avant vers +Z."""
import math
from mathutils import Matrix, Vector
from carrosserie import *
import composants as C
from citadine import galet, P
import interieur as I
from camion import coffrage

C.MATERIAUX.setdefault("BandeJaune", ((246, 196, 44), 0, .5, 0))
lerp = lambda p, q: (lambda u: (p[0] + (q[0] - p[0]) * u, p[1] + (q[1] - p[1]) * u))


def nappe(H, a, b, c, d, nu=24, nv=8):
    """Grille prise directement sur une coque : une vitre."""
    return [[(Vector(H.point(a + (b - a) * i / nu, c + (d - c) * j / nv)), H.normale(a + (b - a) * i / nu, c + (d - c) * j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]


def habitacle(m, H, vitres, vs, anneaux=8, epais=.026, centre=(1.5, 0)):
    """Cabine ajourée de ses vitres (u0, u1, v0, v1), avec leurs joints."""
    n = len(H.boucle); us = sorted({round(u % 1, 6) for u in [i / n for i in range(n)] + [x for w in vitres for x in w[:2]]}); vs = sorted({*vs, *(x for w in vitres for x in w[2:])})
    dans = lambda u, a, b: any(a <= u + k <= b for k in (-1, 0, 1))
    bm = H.maillage(us, vs, anneaux, lambda u, v: not any(dans(u, a, b) and c < v < d for a, b, c, d in vitres), False)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=epais); I.garnir(m._objet(bm, P), (0, centre[0], centre[1]))
    for w in vitres: g = nappe(H, *w); plaque(m, "VerreAuto", g, -.008); tube(m, "Noir", bord_nappe(g, -.002), .011, True, 6)


def immat(m, z, y, sens):
    m.boite("Noir", (0, y, z), (.54, .125, .014), .006, 3); m.boite("Etiquette", (0, y, z + sens * .007), (.52, .11, .006), .004, 3); [m.boite("Bleu", (d * .241, y, z + sens * .0105), (.034, .106, .001), 0) for d in (-1, 1)]
    m.texte("Puce", "AI-740-MT", (0, y, z + sens * .0112), .088, "-z" if sens < 0 else "z")


def volant(m, c, r, angle):
    k = len(m.formes); m.anneau("Noir", (0, 0, 0), r - .025, r, .026, "z", 48); m.cyl("Noir", (0, 0, 0), .055, .03, "z", 32, biseau=.008); [m.boite("Alu", (d * r * .55, 0, 0), (r * .75, .026, .012), .004) for d in (-1, 1)]; m.boite("Alu", (0, -r * .5, 0), (.03, r * .8, .012), .004)
    for o in m.formes[k:]: o.data.transform(Matrix.Translation(V(c)) @ Matrix.Rotation(math.radians(-angle), 4, "X"))


def rampe(m, y, z, n, l):
    """Barre de projecteurs sur le toit."""
    m.boite("Noir", (0, y, z), (l, .085, .07), .018, 3)
    for i in range(n): x = (i - (n - 1) / 2) * l / n; m.boite("Chrome", (x, y, z + .034), (l / n - .016, .062, .006), .008, 3); m.boite("PhareFourgon", (x, y, z + .037), (l / n - .03, .046, .005), .006, 3)


# ---------- Tout-terrain ----------

RAYON, AV, AR, PLAT = .42, 1.46, -1.42, 1.17


def bas(cx, cz, v):
    f = courbe([(0, 2.13), (.1, 2.24), (.3, 2.29), (.6, 2.3), (.88, 2.27), (1, 2.17)], v) if cz > 0 else courbe([(0, 2.2), (.1, 2.27), (.5, 2.3), (.9, 2.29), (1, 2.26)], v)
    w = courbe([(0, .84), (.1, .885), (.32, .905), (.6, .92), (.7, .91), (.88, .9), (1, .86)], v); z = cz * f - (.12 * abs(cx) ** 2.6 * cz ** 3 if cz > 0 else 0)
    return cx * (w - .02 * cloche(z, .1, .8) * cloche(v, .35, .25)), .56 + .04 * max(0, z - 1.7) + (PLAT - .56) * v - .05 * max(0, z - 1.5) * v, z


def pont(s, cx, cz):
    x, y, z = bas(cx, cz, 1); x, z = x * s, z * s; q = abs(x) / .86; avant = max(0, min(1, (z - .95) / .25))
    return x, PLAT - .05 * max(0, z - 1.5) + avant * (.045 * (1 - s ** 4) + .03 * cloche(q, 0, .42) * (1 - s ** 8)), z


def haut(cx, cz, v):
    f = courbe([(0, 1.06), (.5, .8), (.88, .585), (.96, .52), (1, .42)], v); a = courbe([(0, .7), (.88, .63), (.96, .6), (1, .52)], v); w = courbe([(0, .85), (.5, .79), (.88, .725), (.96, .695), (1, .63)], v)
    return cx * w, PLAT - .01 + .71 * v, (cz * f if cz > 0 else cz * a) - (.1 * abs(cx) ** 2.4 * cz ** 3 if cz > 0 else 0)


def pavillon(s, cx, cz): x, y, z = haut(cx, cz, 1); return x * s, y + .035 * (1 - s ** 3), z * s


def toutterrain(m):
    A = Coque(bas, pont, .2, 200); bm = A.maillage([i / 200 for i in range(200)], [0, .04, .1, .18, .28, .4, .52, .62, .68, .72, .8, .88, .94, 1], 9); pose = Pose(bm); corps = m._objet(bm, P, []); trous = []
    def loger(vue, b, h, prof, nu=22, nv=6, mat="Noir"): g = pose.nappe(vue, (b, h), nu, nv); trous.append(poche(m, mat, g, prof)); return g
    calandre = loger("z+", lerp((-.5, .84), (.5, .84)), lerp((-.52, 1.06), (.52, 1.06)), .07)
    phares = {s: loger("z+", lerp((s * .55, .86), (s * .8, .86)), lerp((s * .55, 1.05), (s * .8, 1.05)), .08, 12) for s in (-1, 1)}
    feux = {s: loger("z-", lerp((s * .72, .8), (s * .85, .8)), lerp((s * .72, 1.1), (s * .84, 1.1)), .04, 6, 10) for s in (-1, 1)}
    for s in (-1, 1):
        for z in (AV, AR): t = []; m.cyl("Puce", (s * .92, RAYON + .03, z), RAYON + .09, .46, "x", 64, cible=t); trous.append(t[0])
    t = []; m.boite("NoirMetal", (0, 1.25, -1.46), (1.38, .98, 1.46), .03, 3, t); trous.append(t[0]); I.creux(m, trous, (0, .97, .08), (1.56, .72, 1.36)); creuser(corps, trous, True); m.formes.append(corps)
    # ---- Cabine ----
    H = Coque(haut, pavillon, .2, 128); pare = (H.u_de(.5, 0, .69, (.08, .25)), H.u_de(.5, 0, -.69, (.25, .42))); lunette = (H.u_de(.5, 0, -.6, (.58, .75)), H.u_de(.5, 0, .6, (.75, .92))); vitres = [(*pare, .07, .86), (*lunette, .16, .82)]
    for s, z in ((1, (-.2, .2)), (-1, (.3, .7))):
        for a, b in ((.62, -.02), (-.11, -.5)): vitres.append((*sorted((H.u_de(.4, 2, a, z), H.u_de(.4, 2, b, z))), .09, .84))
    habitacle(m, H, vitres, [0, .04, .15, .3, .45, .6, .75, .9, .94, .97, 1])
    # ---- Benne : bac nervuré, ridelles, hayon ----
    for i in range(9): m.boite("Noir", (-.56 + i * .14, .768, -1.46), (.05, .012, 1.4), .004)
    for s in (-1, 1):
        m.boite("Noir", (s * .775, PLAT + .012, -1.47), (.15, .03, 1.5), .012, 3); tube(m, "NoirMetal", [(s * .775, PLAT + .02, -2.12), (s * .775, PLAT + .08, -2.1), (s * .775, PLAT + .1, -2.06), (s * .775, PLAT + .1, -.95), (s * .775, PLAT + .08, -.9), (s * .775, PLAT + .02, -.88)], .02, False, 10)
        for z in (-2.0, -1.46, -.92): m.anneau("Acier", (s * .68, .98, z), .02, .028, .008, "x", 20)
    m.boite("Noir", (0, PLAT + .012, -2.24), (1.38, .03, .08), .012, 3)
    # Arceau et sa rampe, plaque de protection de la lunette
    m.tuyau("NoirMetal", [(-.74, PLAT, -.82), (-.72, 1.6, -.8), (-.66, 1.86, -.76), (-.55, 1.93, -.75), (.55, 1.93, -.75), (.66, 1.86, -.76), (.72, 1.6, -.8), (.74, PLAT, -.82)], .034)
    for s in (-1, 1): m.tuyau("NoirMetal", [(s * .72, 1.62, -.8), (s * .75, 1.4, -1.2), (s * .775, PLAT + .06, -1.6)], .026)
    # Galerie de toit, rampe de projecteurs, schnorchel
    for s in (-1, 1): m.tuyau("NoirMetal", [(s * .55, 1.9, .36), (s * .56, 1.965, .3), (s * .56, 1.965, -.42), (s * .55, 1.9, -.48)], .016)
    for i in range(6): m.boite("NoirMetal", (0, 1.965, -.4 + i * .135), (1.12, .018, .035), .006)
    rampe(m, 1.965, .42, 7, 1.02); m.tuyau("Noir", [(.89, 1.05, 1.1), (.9, 1.2, 1.0), (.87, 1.45, .84), (.79, 1.86, .6), (.77, 1.98, .55)], .032); galet(m, "Noir", (.77, 2.02, .57), (.1, .13, .13), .5); [m.boite("Puce", (.77, 1.985 + i * .018, .637), (.07, .006, .004), 0) for i in range(5)]
    for x0, x1 in ((-.62, -.06), (.06, .62)): tube(m, "Noir", [Vector(H.point(pare[0] + (pare[1] - pare[0]) * (.5 - (x0 + (x1 - x0) * i / 12) / 1.4), .1 + .1 * i / 12)) + Vector((0, .012, .02)) for i in range(13)], .009, False, 6)
    # ---- Côtés : portes, bas de caisse, élargisseurs, marchepieds ----
    trait = lambda vue, pts, r=.0045: tube(m, "Puce", pose.ligne(vue, pts, -.001), r, False, 6)
    for s in (-1, 1):
        vue = "x+" if s > 0 else "x-"
        trait(vue, arrondi([(.88, 1.15), (.92, .66), (.84, .6), (.0, .6), (-.05, .66), (-.05, 1.15)], .05)[1:-1]); trait(vue, arrondi([(-.05, 1.15), (-.05, .66), (-.1, .6), (-.52, .6), (-.66, .8), (-.66, 1.15)], .05)[1:-1]); trait(vue, [(-.71, 1.15), (-.71, .95)])
        for z in (.08, -.55): p, n = pose.sur(vue, z, 1.06); m.boite("Puce", (p.x, 1.06, z), (.006, .05, .15), .003); tube(m, "Noir", [p + n * .018 + Vector((0, 0, d)) for d in (.07, .035, 0, -.035, -.07)], .012, False, 10)
        for z0 in (AV, AR):
            arc = [(z0 + math.cos(a) * (RAYON + .1), RAYON + .03 + math.sin(a) * (RAYON + .1)) for a in [math.radians(4 + 172 * i / 40) for i in range(41)]]
            surface(m, "Noir", lambda u, v, arc=arc, s=s: (lambda q, k: (s * (.87 + .125 * math.sin(k * math.pi / 2) ** .7), RAYON + .03 + (q[1] - RAYON - .03) * (1.1 - .13 * k ** 3), z0 + (q[0] - z0) * (1.1 - .13 * k ** 3)))(arc[min(40, round(u * 40))], v), 40, 8, .012)
            for i in range(7): a = math.radians(16 + 148 * i / 6); m.cyl("Acier", (s * .945, RAYON + .03 + math.sin(a) * (RAYON + .135), z0 + math.cos(a) * (RAYON + .135)), .011, .02, "x", 6, biseau=.002)
        tube(m, "NoirMetal", [(s * .84, .5, .82), (s * .93, .455, .8), (s * .97, .44, .74), (s * .97, .44, -.62), (s * .93, .455, -.7), (s * .84, .5, -.72)], .034, False, 12); [m.boite("Alu", (s * .97, .476, .5 - i * .07), (.05, .006, .03), .002) for i in (0, 1, 2, 3, 9, 10, 11, 12)]
        m.tuyau("Noir", [(s * .83, 1.24, .82), (s * .98, 1.27, .84)], .022); galet(m, P, (s * 1.05, 1.32, .84), (.22, .19, .13), .5); m.boite("Miroir", (s * 1.05, 1.32, .773), (.18, .14, .006), .02, 4); m.boite("Clignotant", (s * 1.1, 1.29, .902), (.08, .014, .01), .004, 3)
        m.boite("Alu", (*pose.sur(vue, 1.02, .98, .004)[0],), (.006, .06, .12), .004, 3); m.boite("Caoutchouc", (s * .88, .32, AR - .56), (.26, .3, .012), .003)
    # ---- Face avant ----
    for s, g in phares.items():
        plaque(m, "VerrePhare", g, .002); tube(m, "Noir", bord_nappe(g, -.002), .009, True, 6); c = g[6][3][0] - Vector((0, 0, .045)); m.cyl("Chrome", tuple(c), .072, .04, "z", 40, biseau=.006); m.cyl("Puce", tuple(c + Vector((0, 0, .019))), .062, .006, "z", 36); galet(m, "PhareFourgon", tuple(c + Vector((0, 0, .018))), (.098, .098, .04), 1.0)
        m.anneau("PhareFourgon", tuple(c + Vector((0, 0, .03))), .068, .078, .008, "z", 48); m.boite("Clignotant", tuple(g[10][3][0] - Vector((0, 0, .02))), (.022, .13, .01), .004, 3)
    tube(m, "Noir", bord_nappe(calandre), .014, True, 8); [m.boite("Laque", (-.42 + i * .14, .95, pose.sur("z+", -.42 + i * .14, .95)[0].z - .02), (.05, .2, .03), .01, 3) for i in range(7)]
    p = pose.sur("z+", 0, .95)[0].z; m.boite("Alu", (0, .95, p + .006), (.36, .075, .014), .012, 4); m.texte("Puce", "ALPEN 4", (0, .95, p + .0132), .056, "z")
    # Pare-chocs d'expédition, treuil, crochets, arceau
    m.boite("NoirMetal", (0, .66, 2.32), (1.5, .17, .2), .035, 4); [m.boite("NoirMetal", (s * .83, .69, 2.17), (.24, .15, .26), .05, 4) for s in (-1, 1)]; m.boite("Alu", (0, .55, 2.27), (.9, .09, .06), .012, 3)
    m.tuyau("NoirMetal", [(-.42, .7, 2.38), (-.4, .92, 2.44), (-.34, 1.0, 2.45), (.34, 1.0, 2.45), (.4, .92, 2.44), (.42, .7, 2.38)], .026)
    m.cyl("Acier", (0, .775, 2.33), .045, .34, "x", 28); [m.anneau("Alu", (-.15 + i * .02, .775, 2.33), .044, .053, .014, "x", 28) for i in range(16)]; [m.cyl("Noir", (s * .21, .775, 2.33), .065, .08, "x", 28, biseau=.01) for s in (-1, 1)]; m.boite("Alu", (0, .68, 2.425), (.26, .055, .014), .008, 3)
    m.tuyau("Corail", [(0, .68, 2.43), (0, .65, 2.47), (0, .6, 2.46), (.02, .58, 2.44)], .012)
    for s in (-1, 1): m.anneau("Corail", (s * .52, .62, 2.44), .028, .045, .02, "x", 28); m.cyl("Chrome", (s * .62, .69, 2.42), .05, .03, "z", 32, biseau=.006); galet(m, "PhareFourgon", (s * .62, .69, 2.43), (.082, .082, .026), 1.0)
    immat(m, 2.422, .765 - .185, 1)
    # ---- Face arrière ----
    for s, g in feux.items(): plaque(m, "FeuRouge", g, -.006); tube(m, "Noir", bord_nappe(g, -.002), .008, True, 6); [m.boite("LedBlanche" if k else "Clignotant", tuple(g[3][3 + k * 2][0] + Vector((0, 0, .001))), (.075, .035, .008), .006, 3) for k in (0, 1)]
    trait("z-", arrondi([(-.68, 1.15), (-.68, .76), (.68, .76), (.68, 1.15)], .04)[1:-1]); z = pose.sur("z-", 0, 1.07)[0].z; m.boite("Puce", (0, 1.07, z), (.22, .06, .012), .01, 3); m.boite("Noir", (0, 1.085, z - .012), (.18, .022, .02), .008, 3); m.texte("Laque", "ALPEN", (0, .92, z - .003), .13, "-z", .004)
    m.boite("NoirMetal", (0, .62, -2.36), (1.66, .14, .18), .03, 4); immat(m, -2.455, .63, -1); [m.boite("Caoutchouc", (s * .56, .694, -2.36), (.42, .008, .14), .003) for s in (-1, 1)]; m.boite("NoirMetal", (0, .47, -2.36), (.09, .09, .22), .01, 3); m.cyl("Chrome", (0, .56, -2.5), .012, .08, "y", 16); m.cyl("NoirMetal", (0, .47, -2.45), .035, .16, "z", 20); galet(m, "Chrome", (0, .59, -2.5), (.055, .055, .055), 1.0)
    # ---- Dessous ----
    for s in (-1, 1): m.boite("NoirMetal", (s * .42, .5, 0), (.08, .14, 4.2), .01); [(m.cyl("Corail", (s * .55, .56, z + .12), .036, .32, "y", 20), m.cyl("Acier", (s * .55, .5, z + .12), .02, .42, "y", 16)) for z in (AV, AR)]
    for z in (AV, AR): m.cyl("NoirMetal", (0, RAYON, z), .06, 1.5, "x", 24); galet(m, "Fonte", (.12 if z > 0 else 0, RAYON, z), (.28, .27, .28), .8)
    m.cyl("Acier", (0, .46, 0), .032, 2.7, "z", 20); m.boite("Alu", (0, .47, .3), (.7, .05, .9), .02, 3); m.tuyau("Acier", [(.3, .46, .6), (.36, .45, -.8), (.5, .5, -1.6), (.62, .5, -2.3)], .032)
    for z in (AV, AR):
        for s in (-1, 1): roue(m, (s * .86, RAYON, z), RAYON, .28, s, "crampons", rayon=.56)
    for s in (-1, 1): m.cyl("NeonVehicule", (s * .8, .47, 0), .016, 1.4, "z", 12)
    # ---- Habitacle ----
    I.cabine(m, .77, .755, .625, .46, 1.235, -.58, cote=-.37, siege_z=.0, assise=.93, banquette=-.36, inclinaison=28, rayon=.19, ecran=(.28, .16), ceinture=1.15, metal="Alu"); m.points["Oeil"] = (-.37, 1.6, .02)
    surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * .8, 1.23 - .02 * v, .58 + .42 * v - .14 * v * (u * 2 - 1) ** 2), 24, 6, .012); galet(m, "Laque", (0, 1.74, .4), (.2, .06, .03), .6); m.boite("Miroir", (0, 1.74, .3835), (.18, .046, .003), .012, 3); m.cyl("Noir", (0, 1.79, .42), .008, .08, "y", 12)
    m.boite("NoirMetal", (.37, 1.28, .5), (.34, .02, .02), .009, 3); [m.boite("Garniture", (s * .34, 1.82, .34), (.42, .014, .15), .006, 3) for s in (-1, 1)]
    I.detacher(m, "Hayon", (0, .785, -2.24), [(-2.17, 1.25), (-2.17, .775), (-2.6, .775), (-2.6, 1.25)], .705, [corps], tranche="NoirMetal")


# ---------- Chenillette ----------

SOL = .74   # dessus des chenilles


def nez(cx, cz, v):
    f = courbe([(0, 2.42), (.12, 2.52), (.4, 2.56), (.7, 2.52), (1, 2.38)], v); w = courbe([(0, .9), (.12, .955), (.5, .975), (.85, .965), (1, .94)], v)
    return cx * w, SOL + .06 + .52 * v, .55 + (cz * (f - .55) if cz > 0 else cz * .3) - (.16 * abs(cx) ** 2.6 * cz ** 3 if cz > 0 else 0)


def plat(s, cx, cz): x, y, z = nez(cx, cz, 1); return x * s, y + .02 * (1 - s * s), .55 + (z - .55) * s


def bulle(cx, cz, v):
    f = courbe([(0, 2.36), (.3, 2.33), (.7, 2.1), (.9, 1.9), (.96, 1.8), (1, 1.64)], v); w = courbe([(0, .935), (.4, .92), (.88, .84), (.96, .8), (1, .7)], v)
    return cx * w, SOL + .57 + 1.0 * v, .55 + (cz * (f - .55) if cz > 0 else cz * (.3 - .04 * v)) - (.2 * abs(cx) ** 2.4 * cz ** 3 if cz > 0 else 0)


def dome(s, cx, cz): x, y, z = bulle(cx, cz, 1); return x * s, y + .04 * (1 - s ** 3), .95 + (z - .95) * s


def chenillette(m):
    A = Coque(nez, plat, .2, 180); bm = A.maillage([i / 180 for i in range(180)], [0, .05, .12, .22, .35, .5, .65, .78, .88, .95, 1], 5); pose = Pose(bm); corps = m._objet(bm, P, []); trous = []
    def loger(b, h, prof, nu=22, nv=6): g = pose.nappe("z+", (b, h), nu, nv); trous.append(poche(m, "Noir", g, prof)); return g
    phares = {s: loger(lerp((s * .46, .98), (s * .84, .99)), lerp((s * .44, 1.13), (s * .84, 1.16)), .08) for s in (-1, 1)}; calandre = loger(lerp((-.36, .96), (.36, .96)), lerp((-.38, 1.16), (.38, 1.16)), .06); I.creux(m, trous, (0, 1.2, 1.2), (1.74, .56, 1.5)); creuser(corps, trous, True); m.formes.append(corps)
    H = Coque(bulle, dome, .2, 128); vitres = [(H.u_de(.5, 0, .8, (.08, .25)), H.u_de(.5, 0, -.8, (.25, .42)), .05, .86)]
    for s, z in ((1, (-.2, .2)), (-1, (.3, .7))): vitres.append((*sorted((H.u_de(.4, 2, 1.86, z), H.u_de(.4, 2, .75, z))), .06, .84))
    habitacle(m, H, vitres, [0, .04, .15, .3, .45, .6, .75, .9, .93, .96, .98, 1], centre=(1.8, 1.2))
    # ---- Optiques et calandre ----
    for s, g in phares.items():
        plaque(m, "VerrePhare", g, .002); tube(m, "Noir", bord_nappe(g, -.002), .009, True, 6)
        for i in (6, 15): c = g[i][3][0] - Vector((0, 0, .045)); m.cyl("Chrome", tuple(c), .06, .04, "z", 40, biseau=.006); m.cyl("Puce", tuple(c + Vector((0, 0, .019))), .05, .006, "z", 36); galet(m, "PhareFourgon", tuple(c + Vector((0, 0, .018))), (.086, .086, .036), 1.0)
        tube(m, "PhareFourgon", [g[i][-1][0].lerp(g[i][0][0], .1) - Vector((0, 0, .012)) for i in range(1, 22)], .008, False, 8)
    tube(m, "Noir", bord_nappe(calandre), .012, True, 8); [tube(m, "Laque", [pose.sur("z+", x / 12 * .35, .99 + i * .036, -.02)[0] for x in range(-12, 13)], .01, False, 8, 1.5) for i in range(5)]
    z = pose.sur("z+", 0, .87)[0].z; m.texte("Laque", "FIRN 600", (0, .885, z + .004), .075, "z", .004)
    # ---- Lame à neige ----
    def lame(u, v): x = (u * 2 - 1) * (1.22 + .03 * v); return x, .16 + .62 * v, 3.0 - .13 * math.sin(v * math.pi) + .1 * v ** 3 - .22 * max(0, abs(x) - .85) ** 1.5
    surface(m, P, lame, 40, 14, .024); surface(m, "Acier", lambda u, v: tuple(Vector(lame(u, v * .12)) + Vector((0, -.012, .016))), 40, 2, .014)
    for i in range(9): x = -1.0 + i * .25; m.tuyau("NoirMetal", [tuple(Vector(lame((x / 1.24 + 1) / 2, v)) - Vector((0, 0, .03))) for v in (.05, .3, .5, .7, .95)], .016)
    for s in (-1, 1):
        m.boite("BandeJaune", (s * 1.14, .74, 2.94), (.05, .05, .012), .004); m.tuyau("NoirMetal", [(s * .38, .5, 2.2), (s * .42, .4, 2.6), (s * .42, .42, 2.86)], .05); m.cyl("Chrome", (s * .2, .62, 2.68), .022, .36, "z", 20); m.cyl("NoirMetal", (s * .2, .62, 2.46), .04, .3, "z", 24); m.tuyau("Corail", [(s * 1.18, .78, 2.95), (s * 1.18, 1.22, 2.95)], .01)
    # ---- Châssis, garde-neige et passerelles ----
    m.boite("NoirMetal", (0, .56, 0), (.94, .44, 4.6), .05, 4); m.boite("Alu", (0, .33, .1), (.8, .02, 4.0), .008)
    for s in (-1, 1):
        m.boite("Noir", (s * .87, SOL + .045, -.06), (.7, .04, 4.7), .014, 3); m.boite("BandeReflet", (s * 1.222, SOL + .045, -.06), (.002, .024, 4.4), 0)
        for i in range(24): m.boite("Alu", (s * 1.09, SOL + .068, -.95 + i * .11), (.2, .006, .03), .002)
        m.boite("NoirMetal", (s * 1.12, .5, 1.2), (.2, .03, .34), .01, 3); [m.tuyau("NoirMetal", [(s * 1.12, .5, z0), (s * 1.12, SOL + .04, z0)], .014) for z0 in (1.06, 1.34)]
        m.boite("Caoutchouc", (s * .87, .56, -2.42), (.62, .34, .014), .004)
    # ---- Portes, poignées, rétroviseurs ----
    trait = lambda vue, pts, r=.0045: tube(m, "Puce", pose.ligne(vue, pts, -.001), r, False, 6)
    for s in (-1, 1):
        vue = "x+" if s > 0 else "x-"; trait(vue, arrondi([(.68, 1.3), (.68, .84), (1.8, .84), (1.9, 1.3)], .06)[1:-1]); p, n = pose.sur(vue, .82, 1.2); m.boite("Puce", (p.x, 1.2, .82), (.006, .05, .15), .003); tube(m, "Noir", [p + n * .018 + Vector((0, 0, d)) for d in (.07, .035, 0, -.035, -.07)], .012, False, 10)
        m.tuyau("Noir", [(s * .9, 1.4, 2.1), (s * 1.1, 1.46, 2.2), (s * 1.16, 1.62, 2.2)], .015); m.tuyau("Noir", [(s * .84, 2.1, 1.75), (s * 1.08, 2.06, 2.1), (s * 1.16, 1.94, 2.2)], .015); galet(m, "Noir", (s * 1.17, 1.78, 2.21), (.23, .4, .13), .5); m.boite("Miroir", (s * 1.17, 1.78, 2.143), (.18, .32, .006), .02, 4)
        m.tuyau("Alu", [(s * .97, 1.36, .62), (s * 1.02, 1.42, .62), (s * .98, 2.0, .62), (s * .91, 2.06, .62)], .014)
    for x0, x1 in ((-.62, -.04), (.04, .62)): tube(m, "Noir", [Vector((x0 + (x1 - x0) * i / 12, 1.37 + .06 * i / 12, 2.375 - .2 * abs((x0 + (x1 - x0) * i / 12) / .93) ** 2.4)) for i in range(13)], .009, False, 6)
    # Toit : rampe, gyrophares, antenne, trappe
    rampe(m, 2.4, 1.72, 8, 1.24); [m.tuyau("NoirMetal", [(s * .5, 2.3, 1.62), (s * .5, 2.38, 1.7)], .014) for s in (-1, 1)]; m.boite("Noir", (0, 2.355, 1.0), (.6, .03, .5), .012, 3)
    for s in (-1, 1): m.cyl("Noir", (s * .56, 2.36, .72), .06, .04, "y", 32); m.cyl("LedAmbre", (s * .56, 2.42, .72), .05, .09, "y", 32, biseau=.02)
    m.cyl("Noir", (.3, 2.36, .52), .016, .05, "y", 16); m.tuyau("Noir", [(.3, 2.38, .52), (.3, 2.8, .46), (.3, 3.15, .36)], .004)
    # ---- Soute : caisse isotherme, porte arrière, échelle ----
    l, y0, y1, z0, z1 = 1.02, SOL + .09, 2.5, -2.42, .18; coffrage(m, l, y0, y1, z0, z1)
    for s in (-1, 1):
        for y in (y0 + .05, y1 - .05): m.boite("Alu", (s * l, y, (z0 + z1) / 2), (.03, .09, z1 - z0 - .06), .008, 3)
        for z in (z0 + .05, z1 - .05): m.boite("Alu", (s * l, (y0 + y1) / 2, z), (.03, y1 - y0 - .06, .09), .012, 3)
        m.boite(P, (s * (l + .004), 1.16, (z0 + z1) / 2), (.01, .3, z1 - z0 - .2), .002); m.boite("Laque", (s * (l + .004), 1.35, (z0 + z1) / 2), (.01, .04, z1 - z0 - .2), .002); [m.boite("Clignotant", (s * (l + .012), .9, z), (.014, .03, .09), .006, 3) for z in (-2.2, -1.1, 0)]
        k = len(m.formes); m.texte("Laque", "LIVRAISON DES CIMES", (0, 0, 0), .2, "-z", .002)
        for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((s * (l + .008), 1.72, (z0 + z1) / 2))) @ Matrix.Rotation(math.pi / 2 * (1 if s > 0 else -1), 4, "Z"))
        k = len(m.formes); m.boite("AutoBlanche", (s * .49, (y0 + y1) / 2, z0 - .016), (.97, 1.6, .032), .01, 3); m.tuyau("Acier", [(s * .2, y0 + .12, z0 - .055), (s * .2, y1 - .12, z0 - .055)], .014); [m.boite("Alu", (s * .2, y, z0 - .042), (.07, .06, .03), .008, 3) for y in (y0 + .2, 1.55, y1 - .2)]
        for y in (1.0, 1.65, 2.3): m.boite("Alu", (s * .9, y, z0 - .036), (.17, .05, .014), .005, 3)
        m.boite("Corail", (s * .1, 1.4, z0 - .06), (.1, .04, .026), .01, 3); m.boite("Caoutchouc", (s * .006, (y0 + y1) / 2, z0 - .018), (.01, 1.56, .034), .002); I.piece(m, "PorteG" if s < 0 else "PorteD", (s * .99, (y0 + y1) / 2, z0 - .03), m.formes[k:])
        m.boite("Noir", (s * .9, .78, -2.46), (.3, .13, .05), .02, 3); m.boite("FeuRouge", (s * .95, .78, -2.49), (.13, .09, .02), .01, 3); m.boite("Clignotant", (s * .84, .78, -2.49), (.07, .09, .02), .008, 3); m.boite("FeuRouge", (s * .9, y1 - .07, z0 - .01), (.12, .04, .02), .008, 3)
    m.boite("NoirMetal", (0, .7, -2.52), (1.3, .05, .22), .012, 3); [m.boite("Alu", (0, .728, -2.45 - i * .045), (1.2, .006, .018), .002) for i in range(4)]; immat(m, -2.64, .7, -1); m.cyl("NoirMetal", (0, .5, -2.45), .04, .26, "z", 20)
    # Skis et pelle sur le toit de la soute
    for s in (-1, 1): tube(m, "NoirMetal", [(s * .8, y1, .02), (s * .81, y1 + .075, .0), (s * .82, y1 + .1, -.06), (s * .82, y1 + .1, -2.2), (s * .81, y1 + .075, -2.27), (s * .8, y1, -2.3)], .017, False, 10)
    for z in (-.3, -1.15, -2.0): m.boite("NoirMetal", (0, y1 + .1, z), (1.64, .022, .04), .006)
    for i, x in enumerate((-.6, -.48)): surface(m, "Corail" if i == 0 else "Corail", lambda u, v, x=x: (x + (u - .5) * .085 * (1 - .5 * max(0, abs(v - .5) - .42) / .08), y1 + .13 + .13 * max(0, v - .88) ** 1.4 * 9, -2.15 + 1.95 * v), 4, 30, .014); m.boite("Noir", (x, y1 + .16, -1.2), (.05, .05, .26), .014, 3)
    # ---- Trains de roulement : les patins de la chenille sont posés et animés dans le jeu ----
    for s in (-1, 1):
        m.boite("NoirMetal", (s * .56, .42, 0), (.1, .16, 3.5), .02, 3)
        for z, r in ((1.95, .27), (.98, .27), (.0, .27), (-.98, .27), (-1.95, .27)): roue(m, (s * .87, .33 if abs(z) < 1.9 else .4, z), r, .2, s, "tole", "Alu", .72, True); m.cyl("NoirMetal", (s * .68, .33 if abs(z) < 1.9 else .4, z), .05, .3, "x", 20)
        m.cyl("NeonVehicule", (s * .5, .3, 0), .016, 3.4, "z", 12)
    # ---- Cabine ----
    I.cabine(m, .865, 1.93, .935, 1.62, 1.46, .47, cote=-.44, siege_z=1.0, assise=1.2, inclinaison=34, rayon=.19, ecran=(.36, .22), ceinture=1.3, metal="Alu"); m.points["Oeil"] = (-.44, 1.88, 1.02)
    surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * .89, 1.455 - .09 * v, 1.74 + .52 * v - .2 * v * (u * 2 - 1) ** 2), 24, 8, .012)
    [m.boite("Garniture", (s * .4, 2.2, 1.5), (.46, .014, .16), .006, 3) for s in (-1, 1)]; m.tuyau("Noir", [(.5, 1.5, 1.7), (.56, 1.56, 1.5), (.62, 1.5, 1.4)], .012)


def patin(m):
    """Un patin de chenille, centré, sa face au sol vers -Y."""
    m.boite("Caoutchouc", (0, 0, 0), (.44, .022, .15), .006, 2); m.boite("Alu", (0, -.02, 0), (.46, .03, .03), .006, 2)
    for x in (-.14, .14): m.boite("NoirMetal", (x, .024, 0), (.035, .035, .08), .008, 2)
