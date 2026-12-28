"""Vitrine murale du menuisier : caisson, montants de laiton, portes vitrées, lumières. Dos au mur en Z = 0, face vers -Z ; Y = 0 est la tablette où se posent les PC.

    python vitrine.py modeles | apercu <dossier>
Matières « Vitrine_* » : le jeu les remplace par le bois, la lumière et le fond choisis.
"""
import math, sys
import bpy  # noqa: F401
import composants as C
import alpages, logement  # noqa: F401

F = dict
C.MATERIAUX.update({"Vitrine_Bois": ((112, 74, 50), 0, .4, 0), "Vitrine_Fond": ((70, 48, 34), 0, .6, 0), "Vitrine_Lumiere": ((255, 214, 160), 0, .3, 3.0), "Vitrine_Laiton": ((196, 156, 92), 1, .28, 0), "Vitrine_Verre": ((210, 228, 236), 0, .04, 0), "Vitrine_Tapis": ((34, 36, 42), 0, .9, 0)})
HAUT, PROF, E, PAS = .66, .44, .03, .66     # intérieur, profondeur, épaisseur, largeur d'une place


def fond(m, genre, places):
    """Quatre fonds interchangeables, posés devant la plaque du dos."""
    l = places * PAS - .004; z = -.014; n = "Vitrine_Fond"
    if genre == "lattes":
        k = int(l / .034)
        for i in range(k): m.boite(n, (-l / 2 + (i + .5) * l / k, HAUT / 2, z - .008), (.021, HAUT - .004, .018), .003, 2)
    elif genre == "feutre":
        k = places * 3
        for i in range(k):
            for j in range(3): m.boite(n, (-l / 2 + (i + .5) * l / k, (j + .5) * HAUT / 3, z - .006), (l / k - .003, HAUT / 3 - .003, .016), .007, 4)
    elif genre == "miroir":
        k = places * 2
        for i in range(k): m.boite(n, (-l / 2 + (i + .5) * l / k, HAUT / 2, z - .001), (l / k - .002, HAUT - .004, .005), .002, 2)
    else:
        r = .062; dx = r * math.sqrt(3); dy = r * 1.5; j = 0; y = r * .4
        while y < HAUT + r:
            x = -l / 2 + (dx / 2 if j % 2 else 0)
            while x < l / 2 + dx / 2:
                pts = [(x + (r - .003) * math.sin(a * math.pi / 3), y + (r - .003) * math.cos(a * math.pi / 3)) for a in range(6)]
                pts = [(max(-l / 2, min(l / 2, px)), max(.002, min(HAUT - .002, py))) for px, py in pts]
                if max(p[0] for p in pts) - min(p[0] for p in pts) > .02 and max(p[1] for p in pts) - min(p[1] for p in pts) > .02:
                    propre = [p for i, p in enumerate(pts) if math.dist(p, pts[i - 1]) > 1e-5]
                    if len(propre) > 2: h = .006 + .012 * (((i_ := int(x * 97) + j * 31) * 7919) % 5) / 4; m.decoupe(n, propre, "z", z - h, z)
                x += dx
            y += dy; j += 1


def caisson(m, places):
    l = places * PAS; b = "Vitrine_Bois"; lar = l + 2 * E
    m.boite(b, (0, -E / 2, -PROF / 2), (lar, E, PROF), .004, 3); m.boite(b, (0, HAUT + E / 2, -PROF / 2), (lar, E, PROF), .004, 3)
    for s in (-1, 1): m.boite(b, (s * (l / 2 + E / 2), HAUT / 2, -PROF / 2), (E, HAUT, PROF), .003, 3)
    m.boite(b, (0, HAUT / 2, -.007), (l, HAUT, .012), 0)
    # corniche débordante et console basse à gorge lumineuse
    m.boite(b, (0, HAUT + E + .011, -PROF / 2 - .004), (lar + .02, .022, PROF + .012), .006, 4); m.boite("Vitrine_Laiton", (0, HAUT + E - .001, -PROF - .001), (lar + .004, .005, .004), .001)
    m.boite(b, (0, -E - .024, -PROF / 2 + .03), (lar - .05, .048, PROF - .06), .006, 4); m.boite("Vitrine_Lumiere", (0, -E - .049, -PROF / 2 - .06), (lar - .16, .003, .014), .001)
    for s in (-1, 1):                                                                                       # équerres de laiton
        m.decoupe("Vitrine_Laiton", [(-.004, -E - .05), (-.004, -E - .2), (-.018, -E - .2), (-.05, -E - .11), (-PROF + .12, -E - .062), (-PROF + .12, -E - .05)], "x", s * (l / 2 - .06) - .005, s * (l / 2 - .06) + .005)
    # montants, tapis de feutre et socles
    for i in range(places + 1):
        x = -l / 2 + i * PAS
        if 0 < i < places: m.boite("Vitrine_Laiton", (x, HAUT / 2, -PROF + .012), (.012, HAUT, .012), .002)
    for i in range(places):
        x = -l / 2 + (i + .5) * PAS; m.boite("Vitrine_Tapis", (x, .002, -PROF / 2 - .005), (PAS - .05, .004, PROF - .06), .0015)
        m.boite("Vitrine_Laiton", (x, .009, -PROF + .035), (.1, .014, .004), .001); m.boite("Vitrine_Tapis", (x, .009, -PROF + .0325), (.09, .008, .001), 0)
    # rubans de lumière : en haut, en bas et sur les côtés, dans leurs profils
    for y, d in ((HAUT - .006, -1), (.006, 1)): m.boite("Vitrine_Laiton", (0, y + d * -.002, -.047), (l - .01, .008, .02), .001); m.boite("Vitrine_Lumiere", (0, y + d * .0035, -.047), (l - .02, .003, .012), .001)
    m.boite("Vitrine_Laiton", (0, HAUT - .004, -PROF + .05), (l - .01, .008, .022), .001); m.boite("Vitrine_Lumiere", (0, HAUT - .0095, -PROF + .05), (l - .02, .003, .014), .001)
    for s in (-1, 1): m.boite("Vitrine_Lumiere", (s * (l / 2 - .003), HAUT / 2, -PROF + .05), (.003, HAUT - .06, .008), .001)
    m.boite("Vitrine_Laiton", (0, -.0155, -PROF - .0012), (.11, .014, .002), .0005); m.texte("Vitrine_Tapis", "Atelier Merisier", (0, -.0155, -PROF - .0024), .0085, relief=.0002)
    for i in range(places): m.points["Place_%d" % (i + 1)] = (-l / 2 + (i + .5) * PAS, .005, -PROF / 2)


def porte(m, sens):
    """Porte vitrée d'une place, gonds en X = 0 ; elle s'étend vers +X (sens 1) ou -X (sens -1)."""
    l, h = PAS - .006, HAUT + .02; c = sens * l / 2; y = HAUT / 2; z = -.009
    m.boite("Vitrine_Verre", (c, y, z), (l - .012, h - .012, .006), .001)
    for s in (-1, 1): m.boite("Vitrine_Laiton", (c, y + s * (h / 2 - .005), z), (l - .0195, .010, .014), .002, 2); m.boite("Vitrine_Laiton", (c + s * (l / 2 - .005), y, z), (.010, h, .014), .002, 2)
    x = sens * (l - .032); m.boite("Vitrine_Laiton", (x, y, z - .034), (.012, .2, .012), .0045, 4)
    for s in (-1, 1): m.cyl("Vitrine_Laiton", (x, y + s * .075, z - .017), .0045, .03, "z", 18)
    for s in (-1, 1): m.cyl("Vitrine_Laiton", (sens * .004, y + s * .24, z + .002), .0075, .06, "y", 22, biseau=.002)


OBJETS = {"vitrine-1": (caisson, F(places=1)), "vitrine-2": (caisson, F(places=2)), "vitrine-porte-gauche": (porte, F(sens=1)), "vitrine-porte-droite": (porte, F(sens=-1))}
for _g in ("lattes", "feutre", "miroir", "alveoles"):
    for _p in (1, 2): OBJETS["vitrine-fond-%s-%d" % (_g, _p)] = (fond, F(genre=_g, places=_p))


def essai(m): caisson(m, 2); fond(m, "lattes", 2)
C.COMPOSANTS.update(OBJETS); C.COMPOSANTS["vitrine-essai"] = (essai, F()); C.VUES.update({f: (-.5, -1.0, .32) for f, _ in OBJETS.values()}); C.VUES[essai] = (-.45, -1.0, .15)

if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in sys.argv[2:] or OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for n in sys.argv[3:] or OBJETS: C.photo(n)
