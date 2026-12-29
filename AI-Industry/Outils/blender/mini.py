"""Les pièces des mini PC des îles. Elles sont dessinées à la taille des grandes, puis le jeu les réduit (MiniCatalog.Scale).

    python mini.py modeles [identifiant...]  -> Assets/AIIndustry/Art/Composants/mini-*.fbx
    python mini.py photos <dossier> [identifiant...]
"""
import math, random, sys
import bpy
from mathutils import Vector, noise
import composants as C
from bateaux import surface

F = dict
C.MATERIAUX.update({"Nacre": ((240, 226, 222), .35, .16, 0), "CoqueCorail": ((240, 106, 82), 0, .36, 0), "Lagon": ((24, 150, 164), .15, .22, 0), "LagonProfond": ((8, 58, 98), .15, .22, 0), "LagonClair": ((132, 220, 212), .1, .16, 0), "SableFin": ((236, 214, 172), 0, .85, 0),
                    "CoqueGalet": ((232, 228, 218), 0, .5, 0), "BoisBlond": ((206, 164, 112), 0, .5, 0), "OrRose": ((226, 160, 130), 1, .24, 0), "Etoile": ((244, 156, 72), 0, .6, 0), "LedLagon": ((70, 236, 214), 0, .4, 5)})


def coussin(m, mat, xf, cy, mz, h, l, e, n=3.2, fond=.0):
    """Coque bombée, au contour de galet, posée sur la façade."""
    def f(u, v):
        a = u * 2 * math.pi; r = v; co, si = math.cos(a), math.sin(a); k = (abs(co) ** n + abs(si) ** n) ** (-1 / n)
        return xf + fond + e * max(0, 1 - r ** 3.4) ** .5, cy + si * k * r * h / 2, mz + co * k * r * l / 2
    surface(m, mat, f, 72, 18, 0, True, (1, 0, 0))


def galet(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Un galet poli, fendu par des lames de bois blond."""
    m.boite("SableFin", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016)
    coussin(m, "CoqueGalet", xf, hy * .735, mz, hy * .47, pz * .95, .024); coussin(m, "CoqueGalet", xf, hy * .165, mz, hy * .27, pz * .95, .018)
    for i in range(7): m.boite("BoisBlond", (xf + .008, hy * .335 + i * .0125, mz), (.014, .0085, pz * .93 - abs(i - 3) * .004), .0032, 3)
    m.boite(m.led, (xf + .002, hy * .335 + 3 * .0125, mz), (.002, .086, pz * .9), .0004)
    m.texte("Gris", "galet", (xf + .0166, hy * .15, mz), .024, "x", .0004)
    m.anneau("OrRose", (xf + .0232, hy * .80, mz), .017, .0195, .004, "x", 64); m.cyl("Nacre", (xf + .0225, hy * .80, mz), .0165, .004, "x", 48, biseau=.0012)


def corail(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Un récif : branches de corail sur l'eau turquoise, étoile de mer et bulles de lumière."""
    g = random.Random(6); m.boite("Lagon", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016)
    b0, b1, h1 = mz - pz / 2 + .012, mz + pz / 2 - .012, hy - .02
    for k in range(5): y = hy * (.36 + .13 * k); m.decoupe("LagonClair" if k % 2 else "Lagon", [(b0 + (b1 - b0) * i / 24, y + .008 * math.sin(i * .8 + k * 1.7)) for i in range(25)] + [(b0 + (b1 - b0) * i / 24, y - .006 + .008 * math.sin(i * .8 + k * 1.7)) for i in range(24, -1, -1)], "x", xf + .001, xf + .0022)
    def branche(y, z, a, lg, r, n, mat, x):
        pts = [(x, y, z)]; q = a
        for i in range(5): q += g.uniform(-.16, .16) - q * .05; y += math.cos(q) * lg / 5; z += math.sin(q) * lg / 5; z = min(b1 - r, max(b0 + r, z)); y = min(h1, y); pts.append((x + .001 * i, y, z))
        m.tuyau(mat, pts, r); surface(m, mat, lambda u, v: (lambda aa, bb: (pts[-1][0] + r * 1.18 * math.cos(bb) * math.cos(aa), y + r * 1.18 * math.sin(bb), z + r * 1.18 * math.cos(bb) * math.sin(aa)))(u * 6.28318, (v - .5) * math.pi), 14, 10, 0, True)
        if n:
            for s in (-1, 1): branche(y - .004, z, q + s * g.uniform(.45, .8), lg * g.uniform(.6, .78), r * .78, n - 1, mat, x + .0016)
    for z, a, lg, r, mat, x in ((mz - pz * .3, .12, .105, .0082, "CoqueCorail", .008), (mz + pz * .27, -.1, .125, .009, "CoqueCorail", .010), (mz - pz * .02, .05, .072, .0072, "Nacre", .015), (mz + pz * .4, -.3, .062, .006, "Etoile", .018), (mz - pz * .42, .25, .055, .0058, "Etoile", .018)): branche(.018, z, a, lg, r, 2, mat, xf + x)
    surface(m, "SableFin", lambda u, v: (xf + .003 + .026 * v, .008 + (.026 + .008 * math.sin(u * 9) + .004 * math.sin(u * 23)) * (1 - v ** 3), mz + (u - .5) * (pz - .006)), 40, 8, .002)
    c = (xf + .029, .030, mz + pz * .12)   # étoile de mer
    m.decoupe("Etoile", [(c[2] + math.sin(i * math.pi / 5) * (.0185 if i % 2 == 0 else .0076), c[1] + math.cos(i * math.pi / 5) * (.0185 if i % 2 == 0 else .0076)) for i in range(10)], "x", c[0] - .003, c[0] + .003)
    for i in range(16): y = hy * g.uniform(.45, .95); z = g.uniform(b0 + .01, b1 - .01); r = g.choice((.0024, .0034, .005)); m.anneau(m.led, (xf + .004, y, z), r * .62, r, .0016, "x", 24)
    m.texte("Etiquette", "CORAIL", (xf + .0055, hy - .024, mz), .0135, "x", .0004)


def vague(m, mat, b0, b1, y, amp, n, ph, x0, x1, crete=None):
    f = lambda t: y + amp * (math.sin(t * n * 6.28318 + ph) + .28 * math.sin(t * n * 12.566 + ph * 2 + .6)); p = [(b0 + (b1 - b0) * i / 60, f(i / 60)) for i in range(61)]
    m.decoupe(mat, [(b0, .008)] + p + [(b1, .008)], "x", x0, x1)
    if crete: m.tuyau(crete, [((x0 + x1) / 2, q, z) for z, q in p], .0014)


def lagon(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Six vagues de verre superposées, éclairées entre elles, du large jusqu'au sable."""
    b0, b1 = mz - pz / 2 + .005, mz + pz / 2 - .005; m.boite("LagonProfond", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016)
    for i in range(34): g = random.Random(i); r = g.choice((.0008, .0012)); m.boite("LedBlanche", (xf + .0014, g.uniform(hy * .82, hy - .016), g.uniform(b0 + .006, b1 - .006)), (.0008, r, r), 0)
    m.cyl("Nacre", (xf + .0022, hy * .875, mz + pz * .22), .017, .003, "x", 48, biseau=.001); m.anneau(m.led, (xf + .0022, hy * .875, mz + pz * .22), .0185, .0197, .0018, "x", 64)
    for i, mat in enumerate(("LagonProfond", "Lagon", "Lagon", "LagonClair", "LagonClair", "SableFin")):
        y = hy * (.76 - .122 * i); vague(m, mat, b0, b1, y, .013 - .0012 * i, 1.2 + .22 * i, i * 1.9, xf + .002 + i * .0052, xf + .0058 + i * .0052, m.led if i < 5 else "Etiquette")
    m.texte("Puce", "LAGON", (xf + .0326, .026, mz), .0145, "x", .0004)
    for a in (-1, 1): m.boite("Alu", (xf + .015, hy / 2, mz + a * (pz / 2 - .002)), (.034, hy - .006, .004), .0012)


def perle(m, xf, lx, av, hy, mz, pz, fin, eclaire):
    """Coquille Saint-Jacques en or rose et nacre ; la perle s'allume au milieu."""
    m.boite("Laque", (xf - .001, hy / 2, mz), (.004, hy - .008, pz - .006), .0016); cy, n = hy * .27, 15; l, h = pz * .47, hy * .66
    def bord(t): return cy + h * math.cos(t) * (1 - .06 * abs(math.sin(t))), mz + l * 1.08 * math.sin(t) if abs(t) < 1.3 else mz + l * 1.04 * math.sin(t)
    for i in range(n):
        t0, t1 = (-1.42 + 2.84 * i / n), (-1.42 + 2.84 * (i + 1) / n)
        def f(u, v): t = t0 + (t1 - t0) * u; y, z = bord(t); k = .07 + .93 * v; b = math.sin(math.pi * u); return xf + .004 + .021 * math.sin(math.pi * min(1, v * .86 + .1)) + .0052 * b * v, cy + (y - cy) * k + .006 * b * v * math.cos(t), mz + (z - mz) * k + .006 * b * v * math.sin(t)
        surface(m, "Nacre" if i % 2 else "OrRose", f, 10, 22, .0018)
        y, z = bord(t0); m.tuyau(fin, [(xf + .004 + .021 * math.sin(math.pi * min(1, v * .86 + .1)), cy + (y - cy) * (.07 + .93 * v), mz + (z - mz) * (.07 + .93 * v)) for v in [k / 10 for k in range(11)]], .0009)
    for a in (-1, 1): m.decoupe("OrRose", [(mz + a * .004, cy - .012), (mz + a * .052, cy - .016), (mz + a * .044, cy + .022), (mz + a * .008, cy + .02)], "x", xf + .002, xf + .011)
    surface(m, "Nacre", lambda u, v: (lambda a, b: (xf + .022 + .0165 * math.cos(b) * math.cos(a), cy + .0165 * math.sin(b), mz + .0165 * math.cos(b) * math.sin(a)))(u * 6.28318, (v - .5) * math.pi), 40, 24, 0, True)
    m.anneau(m.led, (xf + .013, cy, mz), .0185, .0208, .004, "x", 80); m.anneau(fin, (xf + .013, cy, mz), .0208, .024, .007, "x", 80)
    m.texte(fin, "PERLE", (xf + .0014, .036, mz), .02, "x", .0006)
    for a in (-1, 1): m.boite(fin, (xf + .003, hy / 2, mz + a * (pz / 2 - .004)), (.010, hy - .008, .005), .0014); m.boite(fin, (xf + .003, hy / 2 + a * (hy / 2 - .005), mz), (.010, .006, pz - .006), .0014)


C.FACADES.update({"galet": galet, "corail": corail, "lagon": lagon, "perle": perle})
P_ = F(lx=.36, hy=.385, board=.244, ventilos=2)
PIECES = {f"mini-{n}": v for n, v in {
    "boitier-galet": (C.boitier, F(P_, corps="CoqueGalet", cadre="Blanc", facade="galet", pale="Blanc", led="LedAmbre", fin="BoisBlond")), "boitier-corail": (C.boitier, F(P_, corps="CoqueCorail", cadre="CoqueCorail", facade="corail", pale="Blanc", led="LedLagon", fin="Nacre")),
    "boitier-lagon": (C.boitier, F(P_, corps="LagonProfond", cadre="Lagon", facade="lagon", pale="LagonClair", led="LedLagon", fin="Alu")), "boitier-perle": (C.boitier, F(P_, corps="Nacre", cadre="Laque", facade="perle", pale="Nacre", led="LedRose", fin="OrRose")),
    "alim-300": (C.alimentation, F(watts=300, coque="CoqueGalet", acc="BoisBlond", prises=2)), "alim-600": (C.alimentation, F(watts=600, coque="Lagon", acc="LagonClair", prises=4, fond="LagonProfond", encre="Etiquette")), "alim-1000": (C.alimentation, F(watts=1000, coque="Nacre", acc="OrRose", prises=5)),
    "carte-m1": (C.carte_mere, F(grand=False, pcb="CircuitNoir", acc="CoqueGalet", gamme=1, nom="M1", led="LedAmbre")), "carte-m1-corail": (C.carte_mere, F(grand=False, pcb="CircuitNoir", acc="CoqueCorail", gamme=2, nom="M1 CORAIL", led="LedLagon")), "carte-m2": (C.carte_mere, F(grand=False, pcb="CircuitNoir", acc="OrRose", gamme=3, nom="M2 OR", led="LedRose")),
    "cpu-8": (C.processeur, F(nom="MINI 8", support="A4", ligne="BoisBlond")), "cpu-16": (C.processeur, F(nom="MINI 16", support="A4", ligne="CoqueCorail")), "cpu-32": (C.processeur, F(nom="MINI 32", support="B5", ligne="OrRose")),
    "froid-s": (C.refroidisseur, F(tours=0, ailettes="Alu", sommet="CoqueGalet", pale="Blanc")), "froid-l": (C.refroidisseur, F(tours=1, hauteur=.78, ailettes="Cuivre", sommet="CoqueCorail", pale="Blanc", eclaire=True, led="LedLagon")), "froid-eau": (C.watercooling, F(corps="Nacre", tuyaux="Lagon", pale="Blanc", led="LedLagon", acc="OrRose", ecran="31°")),
    "memoire-32": (C.memoire, F(n=2, h=.032, coque="CoqueGalet", acc="BoisBlond", pcb="CircuitNoir")), "memoire-96": (C.memoire, F(n=2, h=.036, coque="Lagon", acc="LagonClair", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedLagon")), "memoire-256": (C.memoire, F(n=2, h=.04, coque="Nacre", acc="OrRose", eclaire=True, pas=.019, pcb="CircuitNoir", led="LedRose")),
    "stockage-1000": (C.stockage, F(go=1000, acc="BoisBlond")), "stockage-4000": (C.stockage, F(go=4000, radiateur="Lagon", acc="LagonClair")), "stockage-16000": (C.stockage, F(go=16000, radiateur="Nacre", acc="OrRose")),
    "gpu-12": (C.carte_graphique, F(nom="MINI 12", L=.17, ep=.036, P=.1, n=1, coque="CoqueGalet", acc="BoisBlond", led="LedAmbre")), "gpu-24": (C.carte_graphique, F(nom="MINI 24", L=.225, ep=.042, P=.11, n=2, coque="CoqueCorail", acc="Nacre", led="LedLagon")),
    "gpu-48": (C.carte_graphique, F(nom="MINI 48", L=.26, ep=.048, P=.116, n=2, coque="LagonProfond", acc="LagonClair", rang=2, led="LedLagon", style="facettes")), "gpu-128": (C.carte_graphique, F(nom="MINI 128", L=.29, ep=.054, P=.12, n=2, coque="Nacre", acc="OrRose", rang=2, led="LedRose")),
}.items()}
C.COMPOSANTS.update(PIECES); C.VUES.update({n: (1.0, -.9, .26) for n in PIECES if "boitier" in n})

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or PIECES: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or PIECES: C.photo(n)
