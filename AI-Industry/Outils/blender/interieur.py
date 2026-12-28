"""Postes de conduite : planche de bord, compteurs, volant, sièges, console, pédales. Et ce qui s'ouvre : hayons et portes.

Le volant et ce qui s'ouvre sont des objets à part (« Piece_... ») que le jeu fait tourner. Les points « Oeil », « Compteur », « Volant »
et « VolantAxe » lui disent où regarder, où afficher les compteurs et autour de quoi tourner.
"""
import math
import bpy, bmesh
from mathutils import Matrix, Vector
import composants as C
from carrosserie import *

for n, v in {"MoquetteAuto": ((24, 25, 28), 0, .98, 0), "Garniture": ((150, 150, 148), 0, .95, 0), "PlastiqueBord": ((58, 60, 66), 0, .74, 0), "Ecran": ((6, 7, 10), 0, .12, 0), "PlancherBois": ((150, 112, 74), 0, .7, 0)}.items(): C.MATERIAUX.setdefault(n, v)


def galet(*a, **k):
    from vehicules import galet as g
    return g(*a, **k)


def tourner(formes, c, angle):
    """Couche des formes dessinées à l'origine, face au conducteur, puis les pose en c."""
    for o in formes: o.data.transform(Matrix.Translation(V(c)) @ Matrix.Rotation(math.radians(-angle), 4, "X"))


def creux(m, outils, c, t, mat="MoquetteAuto", biseau=.03):
    """Vide à creuser dans la carrosserie : l'habitacle ou le coffre."""
    r = []; m.boite(mat, c, t, biseau, 3, r); outils.append(r[0])


def garnir(ob, centre, mat="Garniture"):
    """L'intérieur d'une cabine n'a pas la couleur de la carrosserie."""
    me = ob.data; me.materials.append(C.materiau(mat)); c = V(centre)
    for f in me.polygons:
        if f.normal.dot(c - f.center) > 0: f.material_index = 1


def piece(m, nom, centre, formes):
    for f in formes: m.formes.remove(f)
    m.pieces[nom] = (centre, formes)


def _volume(profil, demi):
    """Prisme : profil (z, y) étiré de -demi à demi."""
    bm = bmesh.new(); a, b = [[bm.verts.new(V((x, y, z))) for z, y in profil] for x in (-demi, demi)]; n = len(profil)
    bm.faces.new(a); bm.faces.new(b[::-1])
    for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return bm


def _dedans(p, profil, demi):
    if abs(p.x) > demi: return False
    z, y, r, n = p.y, p.z, False, len(profil)
    for i in range(n):
        (z0, y0), (z1, y1) = profil[i], profil[(i + 1) % n]
        if (y0 > y) != (y1 > y) and z < (z1 - z0) * (y - y0) / (y1 - y0) + z0: r = not r
    return r


def _entailler(ob, profil, demi):
    """Trace les bords du volume sur une tôle, sans rien retirer."""
    bm = bmesh.new(); bm.from_mesh(ob.data); n = len(profil)
    plans = [(Vector((x, 0, 0)), Vector((1, 0, 0))) for x in (-demi, demi)] + [(V((0, a[1], a[0])), Vector((0, b[1] - a[1], a[0] - b[0])).normalized()) for a, b in ((profil[i], profil[(i + 1) % n]) for i in range(n))]
    for c, d in plans: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=c, plane_no=d)
    bm.to_mesh(ob.data); bm.free()


def _boole(ob, outil, operation):
    x = ob.modifiers.new("coupe", "BOOLEAN"); x.object = outil; x.operation = operation; x.solver = "EXACT"; x.material_mode = "TRANSFER"
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier="coupe")
    me = ob.data; me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(32))


def detacher(m, nom, centre, profil, demi, pleins, peaux=(), tranche="MoquetteAuto"):
    """Sépare un hayon de la carrosserie : tout ce qui est dans le volume part avec lui. « pleins » : les coques fermées, coupées net ; « peaux » : les tôles minces."""
    bm = _volume(profil, demi); me = bpy.data.meshes.new("volume"); bm.to_mesh(me); bm.free(); me.materials.append(C.materiau(tranche)); outil = bpy.data.objects.new("volume", me); bpy.context.collection.objects.link(outil); parties = []
    for o in list(m.formes):
        if o in pleins:
            q = o.copy(); q.data = o.data.copy(); bpy.context.collection.objects.link(q); _boole(o, outil, "DIFFERENCE"); _boole(q, outil, "INTERSECT"); parties.append(q)
            continue
        if o in peaux: _entailler(o, profil, demi)
        d = [_dedans(f.center, profil, demi) for f in o.data.polygons]
        if not any(d): continue
        if all(d): parties.append(o); m.formes.remove(o); continue
        q = o.copy(); q.data = o.data.copy(); bpy.context.collection.objects.link(q)
        for ob, garder in ((o, False), (q, True)):
            b = bmesh.new(); b.from_mesh(ob.data); b.faces.ensure_lookup_table(); bmesh.ops.delete(b, geom=[f for f, x in zip(b.faces, d) if x != garder], context="FACES"); 
            if o in peaux:   # la tranche de la tôle
                bord = [e for e in b.edges if e.is_boundary]
                try: bmesh.ops.bridge_loops(b, edges=bord)
                except RuntimeError: bmesh.ops.holes_fill(b, edges=bord)
            b.to_mesh(ob.data); b.free()
        parties.append(q)
    bpy.data.objects.remove(outil, do_unlink=True); m.pieces[nom] = (centre, parties)


# ---------- Poste de conduite ----------

def volant(m, c, r, angle, nom="Volant", axe=True):
    """Volant gainé, à branches et commandes. Il tourne autour de sa colonne."""
    k = len(m.formes)
    m.anneau("CuirSiege", (0, 0, 0), r - .03, r, .03, "z", 56); [surface(m, "CuirSiege", lambda u, v, a0=a0: (lambda a, b: (math.cos(a) * (r - .015 + .0195 * math.cos(b)), math.sin(a) * (r - .015 + .0195 * math.cos(b)), .0195 * math.sin(b)))(a0 + (u - .5) * .9, v * 2 * math.pi), 14, 14, 0, False) for a0 in (0, math.pi)]
    galet(m, "Puce", (0, 0, .004), (r * .82, r * .66, .055), .62); m.cyl("Chrome", (0, 0, -.026), .021, .004, "z", 32, biseau=.001); m.boite("Puce", (0, 0, -.0285), (.024, .005, .002), 0); m.boite("Puce", (0, 0, -.0285), (.005, .024, .002), 0)
    for d in (-1, 1):
        m.boite("Puce", (d * r * .6, .008, .002), (r * .56, .044, .016), .006, 3); m.boite("Alu", (d * r * .62, -.018, -.004), (r * .42, .005, .008), .002)
        for i in range(3): m.boite("Gris", (d * (r * .5 + i * .022), .012, -.0075), (.016, .013, .004), .003, 2)
        m.boite("LedBlanche", (d * (r * .5 + .022), .024, -.0072), (.05, .0022, .002), 0)
    m.boite("Alu", (0, -r * .55, .003), (.036, r * .72, .014), .005, 3); m.boite("Corail", (0, r - .015, -.0195), (.016, .034, .003), .001)
    formes = m.formes[k:]; tourner(formes, c, angle)
    # Colonne et commodos, qui ne tournent pas
    k = len(m.formes); m.cyl("Puce", (0, 0, .075), .036, .12, "z", 28, biseau=.006); [m.tuyau("Noir", [(d * .03, .012, .05), (d * .1, .02, .045), (d * .145, .024, .04)], .0085) for d in (-1, 1)]; [m.boite("Gris", (d * .142, .024, .04), (.026, .021, .021), .006, 3) for d in (-1, 1)]; tourner(m.formes[k:], c, angle)
    n = Matrix.Rotation(math.radians(-angle), 3, "X") @ Vector((0, 1, 0)); m.points[nom] = c; m.points[nom + "Axe"] = (c[0], c[1] + n.z * .1, c[2] + n.y * .1)
    if axe: piece(m, nom, c, formes)


def compteurs(m, c, angle, l=.31, h=.12, casquette=True):
    """Bloc des compteurs. Son écran reste noir ici : le jeu y dessine la vitesse, le régime et les voyants."""
    k = len(m.formes); m.boite("PlastiqueBord", (0, 0, .03), (l + .05, h + .045, .06), .022, 4); m.boite("Ecran", (0, 0, -.001), (l, h, .004), .0015, 2); m.boite("Chrome", (0, -h / 2 - .012, -.001), (l * .92, .0025, .003), 0)
    if casquette: surface(m, "PlastiqueBord", lambda u, v: ((u * 2 - 1) * (l / 2 + .045), h / 2 + .02 + .022 * (1 - (u * 2 - 1) ** 4), .05 - .11 * v), 20, 4, .012)
    tourner(m.formes[k:], c, angle); reperer(m, "Compteur", c, angle, l, h, .005)


def reperer(m, nom, c, angle, l, h, devant):
    """Trois points disent au jeu où poser un écran : son milieu, une direction vers le conducteur, son coin haut droit."""
    a = math.radians(angle); p = Vector(c) + Vector((0, math.sin(a), -math.cos(a))) * devant
    m.points[nom] = tuple(p); m.points[nom + "Axe"] = tuple(p + Vector((0, math.sin(a), -math.cos(a))) * .1); m.points[nom + "Coin"] = (c[0] + l / 2, p.y + h / 2 * math.cos(a), p.z + h / 2 * math.sin(a))


def siege(m, x, y, z, l=.5, dossier=.62, pente=.2, mat="CuirSiege", centre="Alcantara", liseret="Corail"):
    """Siège complet : assise creusée, joues, dossier incliné, appuie-tête, surpiqûres et glissières. (x, y, z) : milieu de l'assise."""
    galet(m, mat, (x, y, z), (l, .15, .52), .4); galet(m, centre, (x, y + .02, z), (l * .56, .13, .47), .42); [galet(m, mat, (x + d * l * .41, y + .04, z + .01), (l * .17, .14, .48), .5) for d in (-1, 1)]
    k = len(m.formes); h = dossier
    galet(m, mat, (0, h / 2, 0), (l, h, .13), .42); galet(m, centre, (0, h / 2 - .01, .022), (l * .56, h * .86, .115), .42); [galet(m, mat, (d * l * .41, h * .45, .045), (l * .17, h * .78, .13), .5) for d in (-1, 1)]
    for i in range(4): m.boite(mat, (0, h * (.24 + .15 * i), .0795), (l * .5, .004, .004), .001)
    [tube(m, liseret, [Vector((d * l * .3, h * (.1 + .8 * i / 14), .082 - .03 * abs(i / 7 - 1) ** 4)) for i in range(15)], .0025, False, 6) for d in (-1, 1)]
    galet(m, mat, (0, h + .13, .0), (.27, .17, .1), .5); galet(m, centre, (0, h + .13, .016), (.17, .13, .085), .5); [m.cyl("Alu", (d * .06, h + .02, 0), .007, .12, "y", 12) for d in (-1, 1)]
    m.boite("PlastiqueBord", (0, h * .42, -.066), (l * .7, h * .55, .012), .006, 3)
    for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((x, y + .03, z - .23))) @ Matrix.Rotation(pente, 4, "X"))
    [m.boite("Acier", (x + d * l * .33, y - .1, z), (.03, .03, .5), .004) for d in (-1, 1)]; m.boite("PlastiqueBord", (x, y - .085, z), (l * .82, .05, .44), .015, 3)
    # Ceinture et sa boucle
    s = -1 if x > 0 else 1; m.boite("Noir", (x + s * (l * .5 + .012), y + .06, z - .16), (.02, .1, .034), .005, 3); m.boite("FeuRouge", (x + s * (l * .5 + .012), y + .113, z - .16), (.016, .008, .024), .002)


def pedales(m, x, y, z, n=3):
    for i in range(n):
        q = x + (i - (n - 1) / 2) * .1 + .02; g = i == n - 1; m.boite("AluBrosse", (q, y + (.1 if g else .13), z - .02), (.05 if g else .075, .14 if g else .055, .012), .005, 3, rot=Matrix.Rotation(.45, 3, "X")); m.tuyau("NoirMetal", [(q, y + .13, z), (q, y + .22, z + .05), (q, y + .32, z + .05)], .008)
        for j in range(3): m.boite("Caoutchouc", (q, y + (.07 + .03 * j if g else .118 + .012 * j), z - .035 + .012 * j), (.04, .006, .006), .002)
    m.boite("Caoutchouc", (x - .2, y + .09, z + .01), (.07, .18, .014), .006, 3, rot=Matrix.Rotation(.45, 3, "X"))


def levier(m, x, y, z):
    galet(m, "CuirSiege", (x, y + .02, z), (.1, .07, .12), .6); m.cyl("Alu", (x, y + .075, z), .008, .1, "y", 16); galet(m, "Laque", (x, y + .135, z), (.048, .058, .052), .8); m.cyl("Alu", (x, y + .1635, z), .014, .003, "y", 24)


def aerateur(m, x, y, z, l=.11, h=.052):
    m.boite("Chrome", (x, y, z), (l + .008, h + .008, .01), .006, 3); m.boite("Puce", (x, y, z - .003), (l, h, .01), .004, 3); [m.boite("Gris", (x, y - h / 2 + h * (j + .5) / 4, z - .0085), (l - .008, .003, .008), .001) for j in range(4)]; m.boite("Alu", (x, y, z - .013), (.012, .012, .008), .003, 3)


def cabine(m, d, fond, sol, bord, haut, arriere, cote=-.36, siege_z=-.12, assise=None, inclinaison=24, rayon=.18, banquette=None, ecran=(.26, .15), ceinture=None, metal="AluBrosse"):
    """Habitacle complet. d : demi-largeur ; fond : z du pare-feu ; sol : y du plancher ; bord : z de la planche côté conducteur ; haut : y du dessus de la planche ; arriere : z du fond de cabine."""
    y0 = assise if assise is not None else sol + .27; ceinture = ceinture or haut
    m.boite("MoquetteAuto", (0, sol + .006, (fond + arriere) / 2), (d * 2, .012, fond - arriere), 0)
    for s in (-1, 1): m.boite("Caoutchouc", (s * abs(cote), sol + .016, bord - .22), (.44, .01, .42), .004); [m.boite("Puce", (s * abs(cote), sol + .022, bord - .38 + .05 * i), (.38, .004, .012), .001) for i in range(7)]
    # Planche de bord : un profil galbé étiré sur toute la largeur, une bande de métal et une couture
    prof = [(bord + .1, haut - .34), (bord + .02, haut - .3), (bord - .012, haut - .2), (bord - .015, haut - .12), (bord + .012, haut - .05), (bord + .05, haut - .012), (bord + .14, haut), (fond - .05, haut - .004), (fond + .1, haut - .03)]
    def planche(u, v): i = min(len(prof) - 2, int(v * (len(prof) - 1))); t = v * (len(prof) - 1) - i; x = (u * 2 - 1); a, b = prof[i], prof[i + 1]; return x * d, a[1] + (b[1] - a[1]) * t, a[0] + (b[0] - a[0]) * t - .05 * abs(x) ** 4 * (1 - v)
    surface(m, "PlastiqueBord", planche, 30, 32, .012); m.boite("PlastiqueBord", (0, haut - .2, (bord + fond) / 2 + .07), (d * 1.96, .28, max(.05, fond - bord - .12)), .01)
    zb = lambda x: bord - .02 - .05 * abs(x / d) ** 4 * .4
    m.boite(metal, (abs(cote) * (1 if cote < 0 else -1), haut - .125, bord - .018), (d * .66, .05, .008), .003, 3); m.boite("Corail", (0, haut - .035, bord + .012), (d * 1.86, .002, .004), 0)
    q = abs(cote) * (1 if cote < 0 else -1); m.boite("PlastiqueBord", (q, haut - .225, bord - .006), (.4, .12, .03), .014, 3); m.boite("Alu", (q, haut - .185, bord - .024), (.07, .012, .006), .003)   # boîte à gants
    [aerateur(m, x, haut - .125, zb(x) - .006) for x in (-d + .1, d - .1)]
    # Écran central et commandes de climatisation
    l, h = ecran; k = len(m.formes); m.boite("Laque", (0, 0, 0), (l, h, .016), .008, 3); tourner(m.formes[k:], (0, haut + h * .28, bord + .02), 12); reperer(m, "Ecran", (0, haut + h * .28, bord + .02), 12, l - .016, h - .018, .0095)
    [aerateur(m, x, haut - .1, bord - .018, .1, .04) for x in (-.06, .06)]; m.boite("Laque", (0, haut - .175, bord - .016), (.24, .05, .016), .005, 3)
    for x in (-.085, .085): m.cyl("Alu", (x, haut - .175, bord - .03), .019, .02, "z", 28, biseau=.003); m.boite("LedBlanche", (x, haut - .162, bord - .041), (.002, .008, .002), 0)
    [m.boite("Gris", (x, haut - .175, bord - .026), (.02, .014, .006), .002) for x in (-.03, 0, .03)]; m.boite("FeuRouge", (0, haut - .152, bord - .025), (.018, .006, .004), .001)
    # Console, levier, porte-gobelets, frein à main
    zc = (bord + siege_z - .3) / 2; lc = bord - siege_z + .3; m.boite("PlastiqueBord", (0, sol + .13, zc), (.2, .24, lc), .03, 4); m.boite("Laque", (0, sol + .252, zc + .04), (.15, .006, lc * .72), .003); levier(m, 0, sol + .25, bord - .16)
    for i in (0, 1): m.anneau("Chrome", (0, sol + .256, bord - .33 - .1 * i), .037, .042, .006, "y", 32); m.cyl("Puce", (0, sol + .2525, bord - .33 - .1 * i), .037, .006, "y", 32)
    galet(m, "CuirSiege", (0, sol + .285, siege_z - .16), (.19, .09, .3), .4)
    m.tuyau("Noir", [(.05, sol + .27, bord - .5), (.05, sol + .3, bord - .4), (.05, sol + .33, bord - .3)], .013)
    # Sièges
    for s in (-1, 1): siege(m, s * abs(cote), y0, siege_z)
    if banquette is not None:
        galet(m, "CuirSiege", (0, y0, banquette), (d * 1.9, .16, .46), .35); k = len(m.formes); galet(m, "CuirSiege", (0, .28, 0), (d * 1.9, .58, .13), .35); [galet(m, "Alcantara", (x, .27, .02), (d * .72, .48, .115), .4) for x in (-d * .5, d * .5)]; [galet(m, "CuirSiege", (x, .64, 0), (.24, .14, .09), .5) for x in (-d * .5, d * .5)]
        for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((0, y0 + .03, banquette - .2))) @ Matrix.Rotation(.2, 4, "X"))
    # Contre-portes : panneau, accoudoir, poignée, haut-parleur, bac
    for s in (-1, 1):
        zp = (bord + siege_z) / 2 - .08; lp = bord - siege_z + .5; x = s * (d - .012)
        m.boite("PlastiqueBord", (x, (sol + ceinture) / 2, zp), (.02, ceinture - sol - .02, lp), .008, 3); m.boite("Alcantara", (x - s * .012, (sol + ceinture) / 2 + .1, zp), (.012, .16, lp * .84), .006, 3); m.boite(metal, (x - s * .014, ceinture - .055, zp), (.008, .02, lp * .8), .003)
        galet(m, "CuirSiege", (x - s * .035, sol + (ceinture - sol) * .55, zp - .06), (.07, .05, lp * .5), .4); m.boite("Chrome", (x - s * .022, ceinture - .1, zp + lp * .22), (.012, .018, .1), .005, 3); [m.boite("Gris", (x - s * .04, sol + (ceinture - sol) * .55 + .028, zp + .05 + .035 * i), (.02, .008, .022), .003) for i in range(3)]
        m.cyl("Puce", (x - s * .014, sol + .14, zp + lp * .3), .07, .012, "x", 40, biseau=.003); m.anneau("Alu", (x - s * .02, sol + .14, zp + lp * .3), .066, .071, .006, "x", 40)
    pedales(m, cote, sol, bord + .16)
    volant(m, (cote, haut - .035, bord - .2), rayon, inclinaison); compteurs(m, (cote, haut + .04, bord + .02), 12)
