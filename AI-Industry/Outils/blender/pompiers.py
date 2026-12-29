"""Les pompiers : leur fourgon (la cabine et le châssis du petit camion), leur veste, leur casque et leur lance. Avant vers +Z.

    python pompiers.py modeles
    python pompiers.py apercu DOSSIER
"""
import math, sys
import composants as C  # charge Blender
import vehicules
import personnages as P
import vetements as T
from mathutils import Matrix
from camion import camion
from carrosserie import V
from mobilier import surface

L, Y0, Y1, Z0, Z1 = 1.02, .72, 2.42, -2.6, .9   # caisse : demi-largeur, bas, haut, arrière, avant


def rideau(m, s, z0, z1, y0, y1):
    """Rideau d'aluminium d'un coffre, avec sa barre de tirage et son cadre."""
    n = int((y1 - y0) / .055)
    for i in range(n): m.boite("AluBrosse", (s * (L + .006), y0 + (i + .5) * (y1 - y0) / n, (z0 + z1) / 2), (.014, (y1 - y0) / n - .005, z1 - z0), .005, 2)
    m.boite("Alu", (s * (L + .022), y0 + .07, (z0 + z1) / 2), (.026, .035, z1 - z0 - .06), .01, 3); m.boite("Noir", (s * (L + .036), y0 + .07, (z0 + z1) / 2), (.012, .02, .16), .005, 2)
    for z in (z0 - .022, z1 + .022): m.boite("Alu", (s * (L + .008), (y0 + y1) / 2, z), (.03, y1 - y0 + .08, .04), .006, 2)
    m.boite("Alu", (s * (L + .008), y1 + .025, (z0 + z1) / 2), (.036, .05, z1 - z0 + .08), .008, 2)


def echelle(m, x, y, z0, z1, large=.36):
    for s in (-1, 1): m.boite("Alu", (x + s * large / 2, y, (z0 + z1) / 2), (.026, .062, z1 - z0), .006, 2)
    for i in range(int((z1 - z0) / .28)): m.cyl("Alu", (x, y, z0 + .16 + i * .28), .014, large, "x", 14)


def couler(m, avant, s, z, y, taille, texte, mat):
    """Texte à plat sur le flanc."""
    k = len(m.formes); m.texte(mat, texte, (0, 0, 0), taille, "-z", .012)
    for o in m.formes[k:]: o.data.transform(Matrix.Translation(V((s * avant, y, z))) @ Matrix.Rotation(math.pi / 2 * (1 if s > 0 else -1), 4, "Z"))


def fourgon(m):
    camion(m, "AutoRouge", False)
    m.boite("AutoRouge", (0, (Y0 + Y1) / 2, (Z0 + Z1) / 2), (L * 2, Y1 - Y0, Z1 - Z0), .035, 4); m.boite("NoirMetal", (0, Y0 - .045, (Z0 + Z1) / 2), (1.9, .07, Z1 - Z0 - .06), .006)
    for s in (-1, 1):
        rideau(m, s, -2.46, -1.92, .98, 2.02); rideau(m, s, -.72, .08, .98, 2.02); rideau(m, s, .2, .8, .98, 2.02); rideau(m, s, -1.8, -.84, 1.2, 2.02)
        # Bandes : blanche, puis jaune et rouge réfléchissantes au bas de caisse
        m.boite("AutoBlanche", (s * (L + .004), 2.19, (Z0 + Z1) / 2), (.01, .2, Z1 - Z0 - .1), .002); couler(m, L + .012, s, (Z0 + Z1) / 2, 2.19, .17, "POMPIERS", "AutoRouge")
        for i in range(17): m.boite("GiletFluo" if i % 2 else "Rouge" if "Rouge" in C.MATERIAUX else "AutoRouge", (s * (L + .004), .84, Z0 + .12 + i * .2), (.01, .14, .198), .001)
        m.boite("GiletFluo", (s * .985, 1.06, 1.72), (.012, .06, .62), .003); couler(m, .998, s, 1.7, 1.17, .1, "18  112", "AutoBlanche")
        for z in (-2.3, -.9, .5): m.boite("GyroBleu", (s * (L + .012), 2.35, z), (.02, .055, .16), .008, 3)
        m.boite("Alu", (s * .97, .62, -.1), (.2, .04, 1.4), .01, 2); m.boite("LedBlanche", (s * (L + .002), 2.33, -1.5), (.014, .03, .7), .004, 2)
        m.boite("FeuRouge", (s * .84, .62, Z0 - .02), (.17, .1, .03), .01, 3); m.boite("Clignotant", (s * .66, .62, Z0 - .02), (.13, .1, .03), .01, 3)
        for y in (1.05, 2.3): m.boite("FeuRouge" if y < 2 else "GyroBleu", (s * .93, y, Z0 - .012), (.09, .13, .03), .012, 3)
        m.tuyau("Alu", [(s * .9, .98, Z0 - .02), (s * .9, 1.0, Z0 - .07), (s * .9, 1.92, Z0 - .07), (s * .9, 1.94, Z0 - .02)], .014)
    # Arrière : hayon, pompe, vannes, manomètres et dévidoir
    m.boite("Puce", (0, 1.42, Z0 - .004), (1.5, 1.1, .03), .015, 3); m.boite("AluBrosse", (0, 1.7, Z0 - .02), (1.4, .42, .02), .01, 3)
    for i in range(5): x = -.52 + i * .26; m.cyl("Chrome", (x, 1.77, Z0 - .036), .062, .02, "z", 32, biseau=.005); m.cyl("Blanc", (x, 1.77, Z0 - .047), .05, .006, "z", 32); m.boite("Rouge" if "Rouge" in C.MATERIAUX else "Corail", (x + .012, 1.785, Z0 - .052), (.005, .044, .003), 0); m.boite("Rouge" if "Rouge" in C.MATERIAUX else "Corail", (x, 1.59, Z0 - .05), (.025, .09, .05), .008, 2)
    m.cyl("NoirMetal", (0, 1.16, Z0 - .13), .235, .025, "x", 48, biseau=.006); [m.cyl("AutoRouge", (s * .46, 1.16, Z0 - .13), .25, .02, "x", 48, biseau=.006) for s in (-1, 1)]; m.cyl("Acier", (0, 1.16, Z0 - .13), .06, 1.06, "x", 24)
    m.tuyau("RougeMat", [(-.42 + .84 * (i / 420) if (i // 60) % 2 == 0 else -.42 + .84 * (i / 420), 1.16 + .185 * math.sin(i * math.pi / 30), Z0 - .13 + .185 * math.cos(i * math.pi / 30)) for i in range(421)], .03)
    for s in (-1, 1): m.cyl("Alu", (s * .52, .9, Z0 - .07), .055, .13, "z", 28, biseau=.008); m.anneau("Chrome", (s * .52, .9, Z0 - .13), .045, .07, .03, "z", 28)
    m.boite("NoirMetal", (0, .6, Z0 - .04), (1.96, .16, .12), .02, 3); m.boite("GiletFluo", (0, .6, Z0 - .102), (1.0, .08, .006), .002)
    m.texte("AutoBlanche", "POMPIERS", (0, 2.2, Z0 - .02), .16, "-z", .012)
    # Toit : galerie, échelles, coffre et dévidoirs couchés
    for s in (-1, 1): m.tuyau("Alu", [(s * .95, Y1, Z0 + .1), (s * .95, Y1 + .12, Z0 + .14), (s * .95, Y1 + .12, Z1 - .14), (s * .95, Y1, Z1 - .1)], .018)
    for i in range(6): m.boite("NoirMetal", (.28, Y1 + .035, Z0 + .3 + i * .56), (1.0, .05, .05), .006)
    echelle(m, .5, Y1 + .1, Z0 - .12, Z1 + .3); echelle(m, .5, Y1 + .175, Z0 + .05, Z1 + .12, .3); m.boite("AluBrosse", (-.42, Y1 + .14, -.5), (.72, .28, 1.9), .025, 3)
    for z in (-1.2, .2): m.boite("Noir", (-.42, Y1 + .2, z), (.74, .05, .05), .01, 2)
    m.tuyau("RougeMat", [(.02 + .008 * i, Y1 + .08, Z0 + .3 + .02 * i) for i in range(3)], .04)
    # Rampe bleue de la cabine : dômes, haut-parleurs, feux de calandre
    m.boite("Noir", (0, 2.4, 1.62), (1.62, .06, .28), .02, 3); m.boite("Blanc", (0, 2.475, 1.62), (.5, .1, .24), .03, 4); m.texte("Rouge" if "Rouge" in C.MATERIAUX else "Corail", "18", (0, 2.475, 1.745), .09, "z", .006)
    for s in (-1, 1): m.boite("GyroBleu", (s * .53, 2.485, 1.62), (.52, .13, .26), .045, 5); m.boite("GyroBleu", (s * .26, 1.02, 2.655), (.13, .06, .03), .012, 3)
    m.boite("Chrome", (0, .52, 2.67), (1.5, .07, .07), .025, 4); [m.boite("NoirMetal", (s * .5, .52, 2.6), (.07, .05, .14), .01, 2) for s in (-1, 1)]


def veste(m):
    """Veste de feu bleu nuit à bandes réfléchissantes, et bouteille d'air dans le dos."""
    T.gaine(m, "ToileMarine", P.CORPS, .5, 1.1, .026, bas=.012)
    for y in (.56, .82): T.gaine(m, "GiletFluo", P.CORPS, y - .03, y + .03, .0325, .003, 56, 4); T.gaine(m, "BandeReflet", P.CORPS, y - .013, y + .013, .0365, .003, 56, 4)
    T.gaine(m, "ToileMarine", P.CORPS, 1.06, 1.125, .036, .012, 56, 5)
    for s in (-1, 1):
        def f():
            T.gaine(m, "ToileMarine", P.forme_bras(s), -.36, .03, .022, .005, 36, 20); T.gaine(m, "GiletFluo", P.forme_bras(s), -.25, -.195, .0275, .003, 36, 4); T.gaine(m, "BandeReflet", P.forme_bras(s), -.234, -.211, .031, .003, 36, 4)
            T.gaine(m, "Noir", P.forme_bras(s), -.375, -.33, .026, .004, 36, 4)
        T.membre(m, (s * P.EPAULE[0], P.EPAULE[1], 0), f)
    c = P.courbe(P.CORPS, .8); dos = c[1] - c[3] - .026
    m.boite("Noir", (0, .82, dos - .02), (.2, .42, .035), .015, 3); m.cyl("CasqueJaune", (0, .84, dos - .09), .066, .36, "y", 36, biseau=.03); m.cyl("Chrome", (0, .635, dos - .09), .025, .05, "y", 20); m.cyl("Noir", (0, .9, dos - .09), .069, .03, "y", 36)
    m.tuyau("Caoutchouc", [(.02, .64, dos - .09), (.13, .7, dos - .05), (.2, .95, dos + .02), (.16, 1.09, .05), (.09, 1.07, .17)], .011)
    for s in (-1, 1):
        def bretelle(u, v): y = .68 + .4 * v; x = s * (.12 - .02 * v) + (u - .5) * .04; cx, cz, rx, rz = P.courbe(P.CORPS, y); return x, y, cz + (rz + .038) * math.sqrt(max(0, 1 - (x / (rx + .038)) ** 2))
        surface(m, "Noir", bretelle, 5, 18, .005, False, (0, 0, 1))


def casque(m):
    """Casque argenté à visière dorée et bavolet."""
    T.calotte(m, "Chrome", .56, .034, .01)
    def bord(u, v): a = u * 6.28318; x, y, z = T.crane(u, .56, 0, .034); k = .016 + .02 * max(0, -math.sin(a)); r = math.hypot(x, z); return x * (1 + k * v / r), y - .02 * v, z * (1 + k * v / r)
    surface(m, "Noir", bord, 56, 5, .01, True)
    m.tuyau("Chrome", [(0, *(lambda b: (.262 + .306 * math.sin(b), .3 * math.cos(b)))(math.radians(20 + 145 * i / 16))) for i in range(17)], .02)
    def visiere(u, v): a = (.06 + .38 * u); x, y, z = T.crane(a, .56 + .16 * v, 0, .052); return x, y, z
    surface(m, "Or", visiere, 30, 8, .006); 
    for s in (-1, 1): m.cyl("Noir", (s * .315, .33, .03), .035, .03, "x", 28, biseau=.008)
    def bavolet(u, v): a = math.pi * (1.08 + .84 * u); return (.3 + .02 * v) * math.cos(a), .3 - .2 * v, (.27 + .03 * v) * math.sin(a)
    surface(m, "ToileMarine", bavolet, 30, 8, .01); x, y, z = T.crane(.25, .8, 0, .036); m.boite("Rouge" if "Rouge" in C.MATERIAUX else "Corail", (0, y, z), (.06, .05, .014), .01, 3)


def lance(m):
    """Lance à eau : la poignée est à l'origine, le jet sort vers +Z."""
    m.cyl("Alu", (0, 0, -.02), .024, .2, "z", 28, biseau=.004); m.cyl("Noir", (0, 0, .13), .03, .12, "z", 32, biseau=.008); m.cyl("Rouge" if "Rouge" in C.MATERIAUX else "Corail", (0, 0, .215), .042, .06, "z", 36, biseau=.01); m.anneau("Noir", (0, 0, .245), .026, .043, .012, "z", 36)
    for i in range(10): a = i * math.pi / 5; m.boite("Noir", (.042 * math.cos(a), .042 * math.sin(a), .215), (.01, .01, .05), .003)
    m.boite("Noir", (0, -.07, .02), (.03, .12, .042), .012, 3); m.tuyau("CasqueJaune", [(-.03, .02, .05), (-.032, .075, .03), (.032, .075, .03), (.03, .02, .05)], .008); m.cyl("Chrome", (0, 0, -.14), .032, .05, "z", 28, biseau=.006); m.cyl("RougeMat", (0, 0, -.22), .029, .14, "z", 24)


F = dict
OBJETS = {"rue-camion-pompiers": (fourgon, F()), "pompier-veste": (veste, F()), "pompier-casque": (casque, F()), "pompier-lance": (lance, F())}


def tenue(m):
    P.ami(m)
    for f in (T.OBJETS["bas"][0], veste, casque):
        sous = C.Modele(); f(sous)
        if f is casque: [o.data.transform(Matrix.Translation((0, 0, P.COU[1]))) for o in sous.formes]
        m.formes += sous.formes; m.rotors += sous.rotors


def dos(m): tenue(m)


def arriere(m): fourgon(m)


C.COMPOSANTS.update(OBJETS)
C.COMPOSANTS.update({"tenue": (tenue, F()), "tenue-dos": (dos, F()), "camion-dos": (arriere, F())})
C.VUES.update({fourgon: (.85, 1.0, .42), arriere: (-.8, -1.0, .5), tenue: (.55, 1.0, .2), dos: (-.7, -1.0, .3), lance: (.9, .8, .5)})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or [*OBJETS, "tenue", "tenue-dos", "camion-dos"]: C.photo(n)
