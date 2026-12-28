"""Chariot élévateur électrique, à conduite debout, pour déplacer les serveurs.

Repère du jeu : l'avant (les fourches) vers +Z, l'origine au sol, sous les pieds du conducteur.
Deux modèles : le corps, et le tablier avec ses fourches, que le jeu monte et descend.

    python chariot.py modeles
    python chariot.py apercu DOSSIER
"""
import math
import sys

import composants as C
import carrosserie as K

F = dict
C.MATERIAUX.update({"ChariotCorail": ((214, 74, 44), .1, .34, 0), "ChariotSombre": ((38, 41, 48), .3, .45, 0), "ChariotAcier": ((92, 98, 106), .85, .38, 0), "BandeJaune": ((246, 196, 44), 0, .5, 0)})
HAUT = 2.12


def bandes(m, c, l, h, n, axe="z"):
    """Hachures de sécurité."""
    m.boite("BandeJaune", c, (l, h, .002) if axe == "z" else (.002, h, l), 0)
    for i in range(n):
        u = -l / 2 + (i + .5) * l / n; w = l / n * .5
        m.boite("Noir", (c[0] + u, c[1], c[2] - .0014) if axe == "z" else (c[0], c[1], c[2] + u), (w, h, .0024) if axe == "z" else (.0044, h, w), 0)


def corps(m):
    """Plateforme, bloc moteur, pupitre, protège-tête et mât."""
    m.led = "LedCyan"
    # Plateforme du conducteur, tapis strié et bourrelet de protection
    m.boite("ChariotSombre", (0, .075, .02), (.8, .05, .72), .02, 3); m.boite("Caoutchouc", (0, .103, -.02), (.62, .008, .54), .002)
    for i in range(16): m.boite("Noir", (0, .1085, -.26 + i * .032), (.6, .004, .012), .001)
    for s in (-1, 1): m.boite("ChariotCorail", (s * .4, .14, .06), (.07, .16, .78), .024, 4); m.boite("Caoutchouc", (s * .437, .1, .06), (.012, .05, .74), .005, 3)
    m.tuyau("ChariotCorail", [(-.4, .15, -.3), (-.36, .15, -.36), (-.2, .15, -.385), (.2, .15, -.385), (.36, .15, -.36), (.4, .15, -.3)], .034); bandes(m, (0, .15, -.4205), .42, .04, 9)
    # Bloc moteur et batterie
    m.boite("ChariotCorail", (0, .5, .64), (.86, .78, .5), .05, 5); m.boite("ChariotSombre", (0, .17, .64), (.84, .16, .48), .02, 3); m.boite("ChariotSombre", (0, .905, .66), (.8, .05, .44), .018, 3)
    for s in (-1, 1):
        m.boite("ChariotSombre", (s * .4312, .56, .66), (.004, .34, .3), .001)
        for i in range(9): m.boite("Puce", (s * .4335, .43 + i * .032, .66), (.004, .014, .26), .002)
        m.boite("Etiquette", (s * .4315, .81, .64), (.003, .05, .3), .0005)
        for y in (.3, .78): m.cyl("Acier", (s * .431, y, .44), .008, .006, "x", 6, biseau=.001)
    m.boite("ChariotSombre", (0, .52, .386), (.5, .5, .012), .004); [m.boite("Puce", (0, .36 + i * .03, .3795), (.4, .012, .003), .001) for i in range(8)]
    m.texte("Etiquette", "KOLM LIFT 25", (-.2, .7, .3785), .055)
    # Pupitre : écran, volant à boule, manettes, arrêt d'urgence
    m.boite("ChariotSombre", (0, .985, .56), (.62, .13, .26), .03, 4); m.boite("Puce", (.14, 1.058, .56), (.2, .012, .13), .004, 3); m.boite("LedCyan", (.14, 1.0646, .575), (.17, .001, .07), 0); m.boite("LedVerte", (.09, 1.0648, .525), (.05, .001, .012), 0); m.boite("LedAmbre", (.17, 1.0648, .525), (.05, .001, .012), 0)
    m.cyl("ChariotAcier", (-.13, 1.08, .54), .022, .08, "y", 24); m.anneau("Noir", (-.13, 1.13, .54), .098, .122, .024, "y", 48)
    for i in range(3): a = i * 2.0944; m.tuyau("Noir", [(-.13, 1.126, .54), (-.13 + math.cos(a) * .105, 1.13, .54 + math.sin(a) * .105)], .009)
    m.cyl("Noir", (-.055, 1.165, .47), .02, .05, "y", 24, biseau=.008)
    for i in range(3): x = .27 - i * .04; m.tuyau("Acier", [(x, 1.04, .47), (x, 1.115, .455)], .005); m.cyl(("Corail", "Noir", "Noir")[i], (x, 1.13, .452), .013, .036, "y", 20, biseau=.006)
    m.cyl("BandeJaune", (.27, 1.054, .62), .028, .012, "y", 28); m.cyl("Corail", (.27, 1.075, .62), .021, .03, "y", 28, biseau=.006)
    # Dossier rembourré
    m.boite("Caoutchouc", (0, .98, -.36), (.5, .34, .06), .026, 4); m.boite("ChariotSombre", (0, .98, -.394), (.42, .26, .02), .006)
    for s in (-1, 1): m.tuyau("ChariotSombre", [(s * .3, .15, -.37), (s * .3, .9, -.4), (s * .2, .98, -.4)], .02)
    # Protège-tête
    for s in (-1, 1): m.tuyau("ChariotSombre", [(s * .38, .2, -.34), (s * .385, 1.2, -.36), (s * .385, HAUT - .1, -.3), (s * .385, HAUT, -.2), (s * .385, HAUT, .66), (s * .385, HAUT - .06, .8), (s * .385, .9, .84)], .027)
    for i in range(9): m.tuyau("ChariotSombre", [(-.385, HAUT, -.2 + i * .105), (.385, HAUT, -.2 + i * .105)], .0125)
    m.cyl("ChariotSombre", (.3, HAUT + .04, -.18), .045, .03, "y", 28); m.cyl("LedAmbre", (.3, HAUT + .085, -.18), .036, .07, "y", 28, biseau=.012)
    for s in (-1, 1): m.boite("Noir", (s * .32, HAUT - .06, .81), (.1, .07, .05), .012, 3); m.boite("LedBlanche" if "LedBlanche" in C.MATERIAUX else "Etiquette", (s * .32, HAUT - .06, .8365), (.08, .05, .004), .001); m.boite("Corail", (s * .32, .3, -.4), (.05, .03, .02), .004, 3)
    # Mât : deux profilés doubles, vérins, chaînes, flexibles
    for s in (-1, 1):
        m.boite("ChariotAcier", (s * .3, 1.06, .925), (.05, 2.0, .11), .005, 3); m.boite("Puce", (s * .273, 1.06, .925), (.008, 1.96, .07), .001); m.boite("ChariotAcier", (s * .235, 1.07, .925), (.04, 1.9, .08), .004, 3)
        m.cyl("ChariotSombre", (s * .175, .75, .9), .03, 1.2, "y", 24); m.cyl("Alu", (s * .175, 1.62, .9), .019, .72, "y", 24); m.cyl("ChariotAcier", (s * .1, 1.97, .915), .045, .022, "x", 32, biseau=.004)
        for i in range(56): m.boite("Acier", (s * .1, .3 + i * .03, .962), (.018 if i % 2 else .012, .024, .006), .001)
    for y in (.16, 1.06, 2.03): m.boite("ChariotAcier", (0, y, .9 if y < 2 else .925), (.64, .08, .05), .008, 3)
    for x in (-.03, 0, .03): m.tuyau("Caoutchouc", [(x, .9, .88), (x, 1.3, .9), (x, 1.9, .91), (x, 1.99, .93), (x, 1.88, .955), (x, 1.0, .96)], .008)
    # Garde-boue et roues
    for s in (-1, 1): K.roue(m, (s * .36, .135, .66), .135, .11, s, "tole", "Alu", simple=True); K.roue(m, (s * .33, .085, -.2), .085, .08, s, "tole", "Alu", simple=True)
    m.points["Tablier"] = (0, 0, .99)


def fourches(m):
    """Tablier et fourches. Origine au sol, au ras du mât ; les fourches partent vers +Z."""
    for y in (.13, .43): m.boite("ChariotSombre", (0, y, .02), (.66, .07, .04), .006, 3)
    for s in (-1, 1): m.boite("ChariotSombre", (s * .2, .28, .005), (.05, .4, .05), .005); m.boite("ChariotSombre", (s * .31, .28, .02), (.03, .37, .04), .004)
    # Dosseret grillagé : la baie s'y appuie
    m.tuyau("ChariotSombre", [(-.32, .45, .02), (-.32, .98, .02), (-.29, 1.02, .02), (.29, 1.02, .02), (.32, .98, .02), (.32, .45, .02)], .015)
    for i in range(5): m.tuyau("ChariotSombre", [(-.21 + i * .105, .45, .02), (-.21 + i * .105, 1.02, .02)], .009)
    for s in (-1, 1): m.boite("Caoutchouc", (s * .22, .7, .045), (.05, .3, .012), .005, 3)
    # Fourches forgées : talon, lame effilée
    for s in (-1, 1):
        x = s * .16
        m.boite("ChariotAcier", (x, .25, .058), (.1, .44, .034), .006, 3); m.boite("ChariotAcier", (x, .042, .3), (.1, .034, .52), .006, 3); m.boite("ChariotAcier", (x, .037, .72), (.096, .024, .36), .005, 3); m.boite("ChariotAcier", (x, .032, .96), (.084, .014, .16), .005, 3)
        m.boite("BandeJaune", (x, .0395, .99), (.07, .002, .06), 0); m.boite("Acier", (x, .45, .058), (.07, .03, .05), .006)


OBJETS = {"chariot": (corps, F()), "chariot-fourches": (fourches, F())}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({corps: (.8, .9, .45)})


def complet(leve):
    def f(m):
        corps(m); t = C.Modele(); fourches(t)
        for o in t.formes: o.location = (o.location[0], o.location[1] + .99, o.location[2] + leve); m.formes.append(o)
        for centre, _, formes in m.rotors:
            for o in formes: o.location = (o.location[0] + centre[0], o.location[1] + centre[2], o.location[2] + centre[1]); m.formes.append(o)
        m.rotors = []
    return f


if __name__ == "__main__":
    if sys.argv[1] == "modeles":
        for n in OBJETS: C.exporter(n)
        C.ecrire_materiaux()
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for nom, vue in (("chariot-avant", (.8, 1.0, .4)), ("chariot-arriere", (.7, -1.0, .5))):
            f = complet(.12); C.COMPOSANTS[nom] = (f, F()); C.VUES[f] = vue; C.photo(nom)
