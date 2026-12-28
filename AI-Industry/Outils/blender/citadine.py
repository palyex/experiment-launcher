"""La citadine des joueurs : carrosserie d'une seule coque, optiques creusées, habitacle visible. Avant vers +Z."""
import math
from mathutils import Vector
import composants as C
import carrosserie as K
from carrosserie import *
import interieur as I

P = "PeintureVehicule"
LARGEUR, EMPATTEMENT, RAYON = 0.885, 1.29, 0.325
CEINTURE = [(-2.1, .95), (-1.9, .985), (-1.4, 1.0), (-.4, .965), (.6, .925), (1.1, .905), (1.55, .845), (1.85, .765), (2.06, .69)]


def bas_de_caisse(z): return .2 + .05 * max(0, (z - 1.55) / .5) ** 2 + .1 * max(0, (-z - 1.6) / .45) ** 1.5


FLANC = [(0, .84), (.05, .872), (.2, .884), (.38, .872), (.56, .884), (.71, .9), (.77, .893), (.9, .872), (1, .832)]
AVANT = [(0, 1.93), (.05, 1.985), (.16, 2.05), (.3, 2.062), (.45, 2.045), (.62, 2.05), (.8, 2.03), (.92, 1.975), (1, 1.86)]
ARRIERE = [(0, 1.9), (.06, 1.95), (.2, 2.03), (.38, 2.045), (.44, 2.01), (.6, 1.985), (.85, 1.955), (.94, 1.94), (1, 1.875)]


def caisse(cx, cz, v):
    f = courbe(AVANT, v) if cz > 0 else courbe(ARRIERE, v); w = courbe(FLANC, v)
    z = cz * f - (.13 if cz > 0 else .07) * abs(cx) ** 2.2 * abs(cz) ** 3
    bosse = math.sin(math.pi * min(1, max(0, (v - .05) / .9))) ** .7
    x = cx * (w + (.034 * cloche(z, EMPATTEMENT, .4) + .04 * cloche(z, -EMPATTEMENT, .44)) * bosse * abs(cx) ** 4 - .016 * cloche(z, 0, .75) * cloche(v, .36, .2))
    y0 = bas_de_caisse(z); return x, y0 + (courbe(CEINTURE, z) - y0) * v, z


def dessus(s, cx, cz):
    x, y, z = caisse(cx, cz, 1); x, z = x * s, z * s + (1 - s) * .0; h = courbe(CEINTURE, z); avant = max(0, min(1, (z - .6) / .6))
    q = abs(x) / .84; nervure = .011 * avant * (cloche(q, .56, .07) - .6 * cloche(q, .42, .14))
    return x, h + (.062 - .02 * max(0, (z - 1.6) / .3)) * (1 - s ** 2.4) * (1 if z > 0 else .5) + nervure * (1 - s ** 6), z


CAPOT = 1.02
MONTANTS = [(0, 1.05, 1.83, .8), (.3, .8, 1.77, .765), (.6, .53, 1.66, .705), (.85, .295, 1.545, .648), (.95, .2, 1.47, .615), (1, .13, 1.4, .575)]   # hauteur, avant, arrière, demi-largeur
def _m(k, v): return courbe([(q[0], q[k]) for q in MONTANTS], v)


def habitacle(cx, cz, v):
    f = _m(1, v) if cz > 0 else _m(2, v); x = cx * _m(3, v); z = cz * f - (.15 if cz > 0 else .09) * abs(cx) ** 2.2 * abs(cz) ** 3 * (1 - .35 * v)
    bas = courbe(CEINTURE, z) + .02 * (1 - abs(cx) ** 8); return x, bas + (1.405 + .03 * (1 - ((z + .45) / 1.1) ** 2) - bas) * v, z


def toit(s, cx, cz):
    x, y, z = habitacle(cx, cz, 1); x, z = x * s, -.62 + (z + .62) * s
    return x, 1.405 + .03 * (1 - ((z + .45) / 1.1) ** 2) + .05 * max(0, 1 - abs(x / .575) ** 2.4) * max(0, 1 - abs((z + .62) / .78) ** 4), z


def lisser(m, ob): m.formes.append(ob)


def citadine(m, simple=False):
    """« simple » : la même, allégée, pour les voitures garées dans la rue."""
    tours = 120 if simple else 200
    C1 = Coque(caisse, dessus, .27, tours); us = [i / tours for i in range(tours)]; vs = [0, .02, .05, .1, .16] + [.2 + i * .04 for i in range(12)] + [.68, .7, .72, .74, .77, .8, .84, .88, .92, .95, .975, 1]
    bm = C1.maillage(us, vs[::2] + vs[-1:] if simple else vs, 12 if simple else 22); pose = Pose(bm); corps = m._objet(bm, P, []); m.formes.append(corps); m.formes.pop()

    # ---- Dessin des optiques et des prises d'air, vus de face (x, y) ----
    outils, poches = [], []
    def loger(vue, bas, haut, prof, mat="Noir", nu=28, nv=6):
        g = pose.nappe(vue, (bas, haut), nu, nv); outils.append(poche(m, mat, g, prof)); return g
    lerp = lambda p, q: (lambda u: (p[0] + (q[0] - p[0]) * u, p[1] + (q[1] - p[1]) * u))
    phares, feux = {}, {}
    for s in (-1, 1):
        phares[s] = loger("z+", lambda u, s=s: (s * (.47 + .37 * u), .578 + .012 * u + .03 * u * u), lambda u, s=s: (s * (.4 + .455 * u), .652 + .038 * math.sin(u * 1.5)), .085)
        feux[s] = loger("z-", lambda u, s=s: (s * (.33 + .53 * u), .735 + .012 * u), lambda u, s=s: (s * (.31 + .55 * u), .815 + .055 * u ** 1.6), .05)
        poches.append((s, loger("z+", lambda u, s=s: (s * (.62 + .2 * u), .325 + .03 * u), lambda u, s=s: (s * (.6 + .215 * u), .455 + .01 * u), .06, nu=12)))
    calandre = loger("z+", lambda u: ((u * 2 - 1) * .4, .578), lambda u: ((u * 2 - 1) * .355, .635), .05)
    bouche = loger("z+", lambda u: ((u * 2 - 1) * .47, .315), lambda u: ((u * 2 - 1) * .53, .49), .1)
    plaque_ar = loger("z-", lambda u: ((u * 2 - 1) * .29, .575), lambda u: ((u * 2 - 1) * .27, .705), .03, P)
    for z in (EMPATTEMENT, -EMPATTEMENT):
        for s in (-1, 1):
            t = []; m.cyl("Puce", (s * .82, RAYON, z), RAYON + .052, .5, "x", 72, cible=t); outils.append(t[0])
    if not simple:   # l'habitacle et le coffre sont de vrais vides
        I.creux(m, outils, (0, .74, -.24), (1.44, .84, 1.6)); I.creux(m, outils, (0, .8, -1.41), (1.13, .6, .84), biseau=.012); I.creux(m, outils, (0, .94, -1.41), (1.36, .34, .84), biseau=.012)
    creuser(corps, outils, not simple); m.formes.append(corps)

    # ---- Passages de roue ----
    for z in (EMPATTEMENT, -EMPATTEMENT):
        for s in (-1, 1):
            arc = [pose.sur("x+" if s > 0 else "x-", z + math.cos(a) * (RAYON + .054), RAYON + math.sin(a) * (RAYON + .054), .0)[0] for a in [math.radians(-14 + 208 * i / 44) for i in range(45)]]
            tube(m, "Noir", arc, .011, False, 8)
            m.boite("Fonte", (s * .69, RAYON + .005, z + (.115 if z > 0 else -.115)), (.05, .19, .085), .018, 3); m.boite("Corail", (s * .705, RAYON + .005, z + (.128 if z > 0 else -.128)), (.055, .15, .07), .016, 3)   # étrier de frein
            roue(m, (s * .765, RAYON, z), RAYON, .215, s, simple=simple)

    # ---- Habitacle ----
    fin = 72 if simple else 132; H = Coque(habitacle, toit, .2, fin)
    lim = {}
    for s, (dr, ga) in {1: (.0, .25), -1: (.5, .25)}.items():   # u du côté droit puis gauche
        for nom, z in (("b0", -.33), ("b1", -.42), ("c", -1.27)):
            zone = (-.25, .24) if s > 0 else (.26, .75); lim[(s, nom)] = H.u_de(.5, 2, z, zone)
        lim[(s, "a")] = H.u_de(.5, 2, .5, (.02, .2) if s > 0 else (.3, .48))
    pare = (H.u_de(.5, 0, .655, (.1, .25)), H.u_de(.5, 0, -.655, (.25, .4))); lun = (H.u_de(.5, 0, -.6, (.6, .75)), H.u_de(.5, 0, .6, (.75, .9)))
    vitres = [(pare[0], pare[1], .04, .93, "pare"), (lun[0], lun[1], .13, .87, "lunette")]
    for s in (-1, 1):
        for a, b in (("a", "b0"), ("b1", "c")): q = sorted((lim[(s, a)], lim[(s, b)])); vitres.append((q[0], q[1], .07, .87, "cote"))
    norm = lambda u: u % 1
    us = sorted({round(norm(u), 6) for u in [i / fin for i in range(fin)] + [x for w in vitres for x in w[:2]]}); us = [u for i, u in enumerate(us) if i == 0 or u - us[i - 1] > 4e-4 or any(abs(norm(x) - u) < 1e-6 for w in vitres for x in w[:2])]
    vs = sorted({0, .04, .07, .13, .2, .3, .4, .5, .6, .7, .8, .87, .9, .93, .965, 1}); dans = lambda u, a, b: a <= u <= b or a <= u - 1 <= b or a <= u + 1 <= b
    trou = lambda u, v: any(dans(u, a, b) and c < v < d for a, b, c, d, _ in vitres)
    bm = H.maillage(us, vs, 12, lambda u, v: not trou(u, v), False); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.022); peau = m._objet(bm, P)
    if not simple: I.garnir(peau, (0, 1.1, -.4))
    def nappe(a, b, c, d, nu, nv): return [[(Vector(H.point(a + (b - a) * i / nu, c + (d - c) * j / nv)), H.normale(a + (b - a) * i / nu, c + (d - c) * j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]
    for a, b, c, d, nom in vitres:
        g = nappe(a, b, c, d, 30, 10); plaque(m, "VerreAuto", g, -.007); tube(m, "Noir", bord_nappe(g, -.002), .0085, True, 6)
        if nom == "pare": plaque(m, "Puce", nappe(a, b, d - .055, d, 30, 2), -.006); plaque(m, "Puce", nappe(a, b, c, c + .05, 30, 2), -.006)
    for s in (-1, 1):   # montants centraux noir brillant et baguette de ceinture
        q = sorted((lim[(s, "b0")], lim[(s, "b1")])); plaque(m, "Laque", nappe(q[0], q[1], .05, .89, 4, 10), .003)
        q = sorted((lim[(s, "a")], lim[(s, "c")])); tube(m, "Chrome", [Vector(H.point(q[0] + (q[1] - q[0]) * i / 40, .035)) + H.normale(q[0] + (q[1] - q[0]) * i / 40, .035) * .004 for i in range(41)], .0055)

    # ---- Jeux de carrosserie ----
    trait = lambda vue, pts, ferme=False, r=.0036: tube(m, "Puce", pose.ligne(vue, pts, -.0012), r, ferme, 6)
    for s in (-1, 1):
        vue = "x+" if s > 0 else "x-"
        trait(vue, arrondi([(.66, .27), (.74, .6), (.62, .925), (-.36, .962), (-.4, .27)], .09)[:]); trait(vue, arrondi([(-.4, .27), (-.38, .963), (-1.14, .99), (-.99, .7), (-.87, .5), (-.84, .27)], .06))
        for z0, z1 in ((.62, -.36),): trait(vue, [(.66, .27), (-.84, .27)])
        trait(vue, [(.76, .6), (1.02, .74), (1.0, .9)], r=.003)
        # Poignées, trappe à carburant, bas de caisse, répétiteur
        for z, y in ((-.24, .795), (-1.0, .82)):
            p, n = pose.sur(vue, z, y); g = pose.nappe(vue, (lambda u, z=z, y=y: (z + .085 - .17 * u, y - .021), lambda u, z=z, y=y: (z + .085 - .17 * u, y + .021)), 10, 4); plaque(m, "Puce", g, .001)
            tube(m, P, [p + n * .012 + Vector((0, .004, d)) for d in (.085, .05, 0, -.05, -.085)], .0125, False, 12, .8); m.cyl("Alu", tuple(p + n * .014 + Vector((0, 0, -.072))), .006, .012, "x", 16)
        tube(m, "Noir", pose.ligne(vue, [(.86, .235), (-.84, .235)], .004), .022, False, 10)
        p, n = pose.sur(vue, .93, .73); m.boite("Clignotant", tuple(p + n * .002), (.008, .018, .07), .003, 3)
        if s > 0: c = [(-1.36 + math.cos(a) * .075, .845 + math.sin(a) * .068) for a in [i * math.pi / 16 for i in range(33)]]; trait(vue, c, r=.0026)
        # Rétroviseur : pied, coque, glace, clignotant
        x0 = .8; m.tuyau("Noir", [(s * (x0 + .0), .955, .56), (s * (x0 + .08), .985, .56), (s * (x0 + .12), 1.0, .57)], .017)
        galet(m, P, (s * (x0 + .185), 1.03, .575), (.2, .135, .13), .62); galet(m, "Laque", (s * (x0 + .185), 1.03, .53), (.185, .12, .06), .5); m.boite("Miroir", (s * (x0 + .185), 1.03, .499), (.15, .092, .004), .012, 4); m.boite("Clignotant", (s * (x0 + .225), 1.03, .6385), (.09, .012, .006), .003, 3)

    # ---- Capot, hayon, pare-chocs ----
    trait("y", arrondi([(-.70, 1.02), (-.73, 1.45), (-.64, 1.8), (0, 1.89), (.64, 1.8), (.73, 1.45), (.7, 1.02)], .22, 8)[5:-5])
    trait("z-", [(-.72, .96), (-.735, .87)]); trait("z-", [(.72, .96), (.735, .87)]); trait("z-", arrondi([(-.31, .735), (-.36, .545), (.36, .545), (.31, .735)], .05)); trait("z-", [(-.31, .82), (-.31, .735)]); trait("z-", [(.31, .82), (.31, .735)])
    for s in (-1, 1): trait("x+" if s > 0 else "x-", [(1.55, .66), (1.68, .6)] , r=.003); trait("x+" if s > 0 else "x-", [(-1.66, .5), (-1.78, .72)], r=.003)

    # ---- Phares ----
    for s, g in phares.items():
        fond = lambda u, v, e: (lambda a, b: (a[0].lerp(b[0], v) + a[1].lerp(b[1], v) * e))(*(lambda i, t: ((g[i][0][0].lerp(g[i + 1][0][0], t), g[i][0][1]), (g[i][-1][0].lerp(g[i + 1][-1][0], t), g[i][-1][1])))(min(27, int(u * 28)), u * 28 - min(27, int(u * 28))))
        plaque(m, "VerrePhare", g, .0015); tube(m, "Noir", bord_nappe(g, -.002), .0055, True, 6)
        for u, r in ((.2, .03), (.43, .032)):   # projecteurs
            c = fond(u, .46, -.045); m.cyl("Chrome", tuple(c), r + .007, .03, "z", 40, biseau=.004); m.cyl("Puce", tuple(c + Vector((0, 0, .014))), r + .001, .006, "z", 40); galet(m, "PhareFourgon", tuple(c + Vector((0, 0, .012))), (r * 1.8, r * 1.8, .04), 1.0)
        tube(m, "PhareFourgon", [fond(.05 + .9 * i / 24, .9, -.012) for i in range(25)], .0065, False, 8); tube(m, "PhareFourgon", [fond(.95, .9 - .72 * i / 8, -.012) for i in range(9)], .0065, False, 8)
        for k in range(6): c = fond(.6 + .055 * k, .3, -.02); m.boite("Clignotant", tuple(c), (.012, .024, .01), .002, 2)
        tube(m, "Chrome", [fond(.04 + .9 * i / 24, .06, -.016) for i in range(25)], .004, False, 6)
    # ---- Feux arrière, reliés par une bande ----
    for s, g in feux.items():
        plaque(m, "VerreRouge", g, .0015); tube(m, "Noir", bord_nappe(g, -.002), .005, True, 6); at = lambda u, v, e: (lambda i: g[i][0][0].lerp(g[i][-1][0], v) + g[i][3][1] * e)(round(u * 28))
        for v in (.22, .5, .78): tube(m, "FeuRouge", [at(.06 + .86 * i / 20, v, -.014) for i in range(21)], .0075, False, 8)
        for k in range(5): m.boite("Clignotant", tuple(at(.12 + .08 * k, .36, -.012)), (.02, .012, .008), .002, 2)
        m.boite("LedBlanche", tuple(at(.1, .64, -.01)), (.05, .014, .008), .003, 2)
    tube(m, "Laque", pose.ligne("z-", [(-.33, .772), (.33, .772)], .001), .011, False, 8); tube(m, "FeuRouge", pose.ligne("z-", [(-.3, .772), (.3, .772)], .009), .0045, False, 8)

    # ---- Calandre, prises d'air, plaques ----
    tube(m, "Chrome", bord_nappe(calandre, .001), .006, True, 8)
    def nid(y0, y1, l0, l1, z, pas=.03):   # nid d'abeille
        ny = int((y1 - y0) / (pas * .75)) + 1
        for j in range(ny):
            y = y0 + (j + .5) * (y1 - y0) / ny; demi = l0 + (l1 - l0) * (y - y0) / (y1 - y0) - pas * .4; k = int(demi * 2 / (pas * .87))
            for i in range(k): x = -demi + (i + .5) * 2 * demi / k + (pas * .2 if j % 2 else -pas * .2); m.anneau("Noir", (x, y, pose.sur("z+", x, y)[0].z - z), pas * .4, pas * .5, .014, "z", 6)
    if not simple: nid(.318, .488, .47, .53, .03, .036); [tube(m, "Laque", [pose.sur("z+", x / 20 * .37, y, -.014)[0] for x in range(-20, 21)], .0045, False, 6) for y in (.592, .607, .622)]
    tube(m, "Laque", [pose.sur("z+", x / 20 * .5, .402, -.008)[0] for x in range(-20, 21)], .012, False, 8); tube(m, "Alu", bord_nappe(bouche, .0), .005, True, 6)
    for s, g in poches:
        tube(m, "Noir", bord_nappe(g, .0), .007, True, 6); c = sum((r[3][0] for r in g), Vector()) / len(g); m.cyl("Chrome", (c.x, c.y, c.z - .02), .034, .03, "z", 32, biseau=.004); galet(m, "PhareFourgon", (c.x, c.y, c.z - .006), (.054, .054, .02), 1.0)
    p, n = pose.sur("z+", 0, .645); m.cyl("Laque", (0, .645, p.z + .002), .036, .012, "z", 48, biseau=.003); m.anneau("Chrome", (0, .645, p.z + .009), .029, .034, .004, "z", 48); m.boite("Chrome", (0, .645, p.z + .0095), (.034, .006, .004), .001); m.boite("Chrome", (0, .645, p.z + .0095), (.006, .034, .004), .001)
    def immat(z, y, sens):
        m.boite("Noir", (0, y, z), (.54, .125, .012), .006, 3); m.boite("Etiquette", (0, y, z + sens * .006), (.52, .11, .006), .004, 3)
        for s in (-1, 1): m.boite("Bleu", (s * .241, y, z + sens * .0095), (.034, .106, .001), 0)
        m.texte("Puce", "CT-747-IA", (0, y, z + sens * .0098), .088, "-z" if sens < 0 else "z")
    immat(pose.sur("z+", 0, .53)[0].z + .012, .53, 1); immat(pose.sur("z-", 0, .64)[0].z + .012, .64, -1)
    for s in (-1, 1): m.boite("PhareFourgon", (s * .13, .712, pose.sur("z-", 0, .712)[0].z + .008), (.05, .008, .02), .002)
    # ---- Bas de pare-chocs, diffuseur, échappement ----
    m.boite("Puce", (0, .24, 0), (1.3, .08, 3.4), .02, 2)
    g = pose.nappe("z-", (lambda u: ((u * 2 - 1) * .66, .33), lambda u: ((u * 2 - 1) * .6, .455)), 24, 4); plaque(m, "Noir", g, .006, .012); [m.boite("Noir", (x, .35, -1.98), (.012, .1, .16), .003) for x in (-.3, -.15, 0, .15, .3)]
    for s in (-1, 1):
        z = pose.sur("z-", s * .47, .365)[0].z; m.anneau("Chrome", (s * .47, .365, z - .012), .034, .042, .09, "z", 40); m.cyl("Puce", (s * .47, .365, z + .02), .035, .02, "z", 32); p, n = pose.sur("z-", s * .73, .47); g2 = pose.nappe("z-", (lambda u, s=s: (s * (.63 + .16 * u), .478), lambda u, s=s: (s * (.63 + .16 * u), .5)), 8, 2); plaque(m, "FeuRouge", g2, .004)
    lame = [pose.sur("z+", x / 24 * .8, .235, 0)[0] + Vector((0, -.02, .012)) for x in range(-24, 25)]; tube(m, "Noir", lame, .018, False, 8, 1.0)
    # ---- Toit : aileron, troisième feu, antenne, balais ----
    ail = lambda u, v: ((u * 2 - 1) * (.6 - .02 * v), 1.432 - .028 * abs(u * 2 - 1) ** 2.5 - .012 * v, -1.33 - .24 * v + .05 * abs(u * 2 - 1) ** 3); surface(m, P, ail, 30, 8, .02); m.boite("FeuRouge", (0, 1.4, -1.555), (.3, .012, .012), .003); [m.boite("Laque", (s * .592, 1.385, -1.46), (.012, .06, .2), .005, 3) for s in (-1, 1)]
    galet(m, P, (0, 1.45, -1.12), (.045, .11, .17), .8)
    y = lambda u: courbe(CEINTURE, u)
    for x0, x1 in ((-.6, -.02), (.02, .56)):
        a, b = H.point(H.u_de(.05, 0, x0, (.1, .4)), .05), H.point(H.u_de(.085, 0, x1, (.1, .4)), .085); a, b = Vector(a) + Vector((0, .012, .02)), Vector(b) + Vector((0, .014, .02)); tube(m, "Noir", [a.lerp(b, i / 12) + Vector((0, 0, .05 * math.sin(math.pi * i / 12))) for i in range(13)], .0075, False, 6); m.cyl("Noir", (x1, y(1.05) + .03, 1.03), .016, .03, "y", 20, biseau=.004)
    a = pose.ligne("y", [(-.66, 1.0), (.66, 1.0)], .004); surface(m, "Noir", lambda u, v: (lambda p: (p.x, p.y + .003, p.z - .02 - .09 * abs(u * 2 - 1) ** 2 + .07 * v))(pose.sur("y", (u * 2 - 1) * .68, 1.0)[0]), 24, 3, .006)
    if simple:
        m.boite("Puce", (0, 1.0, -.4), (1.4, .1, 2.3), .01); [galet(m, "Puce", (x, 1.1, z), (.42, .4, .12), .5) for x in (-.36, .36) for z in (-.32, -1.1)]
        return
    # ---- Habitacle ----
    I.cabine(m, .715, .54, .325, .3, .955, -1.02, cote=-.36, siege_z=-.2, assise=.58, banquette=-.72, ceinture=.93)
    surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * .74, .95 - .02 * v, .42 + .6 * v - .2 * v * (u * 2 - 1) ** 2), 24, 8, .012); m.points["Oeil"] = (-.36, 1.2, -.24)
    galet(m, "Laque", (0, 1.315, .16), (.2, .055, .03), .6); m.boite("Miroir", (0, 1.315, .1435), (.18, .042, .003), .012, 3); m.cyl("Noir", (0, 1.35, .19), .008, .07, "y", 12)
    for s in (-1, 1): m.boite("Garniture", (s * .32, 1.372, .06), (.4, .014, .15), .006, 3)
    # ---- Coffre : tapis, éclairage, crochets, sangle ----
    m.boite("MoquetteAuto", (0, .508, -1.4), (1.12, .016, .8), .004); m.boite("Alu", (0, .55, -1.795), (1.0, .012, .03), .004, 3); m.boite("LedBlanche", (.55, .86, -1.5), (.006, .02, .07), .002); m.boite("MoquetteAuto", (0, .76, -1.03), (1.36, .52, .03), .01)
    for s in (-1, 1): [m.anneau("Chrome", (s * .5, .526, z), .014, .02, .005, "y", 20) for z in (-1.12, -1.7)]
    # ---- Hayon ----
    I.detacher(m, "Hayon", (0, 1.4, -1.235), [(-1.235, 1.6), (-1.24, 1.4), (-1.44, 1.29), (-1.56, 1.2), (-1.68, 1.08), (-1.745, .97), (-1.78, .9), (-1.8, .545), (-2.4, .545), (-2.4, 1.6)], .68, [corps], [peau])
    # ---- Dessous ----
    m.tuyau("Acier", [(.3, .22, 1.0), (.3, .2, 0), (.42, .24, -1.0), (.47, .33, -1.85)], .026); m.cyl("Acier", (.1, .25, -1.62), .09, .5, "x", 32, biseau=.02)
    for s in (-1, 1): m.cyl("NeonVehicule", (s * .7, .195, 0), .014, 1.6, "z", 12)


def galet(m, mat, c, t, q=.45, n=26, k=14, creux=None):
    from vehicules import galet as g
    return g(m, mat, c, t, q, *((16, 9) if K.LEGER else (n, k)), creux)


def circule(m, peinture):
    """Voiture des habitants, avant vers +Z : la citadine allégée. Ses roues restent à part pour tourner."""
    K.LEGER = True; citadine(m, True); K.LEGER = False
    for o in [*m.formes, *(o for _, _, formes in m.rotors for o in formes)]:
        for i, x in enumerate(o.data.materials): o.data.materials[i] = C.materiau({P: peinture, "JanteVehicule": "Alu", "NeonVehicule": "Puce"}.get(x.name, x.name))
