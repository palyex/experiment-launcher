"""Serveurs en baie : l'armoire et les pièces qui s'y montent, à partir de l'entrepôt.

Repère du jeu : X de gauche à droite, Y vers le haut, l'avant (la porte vitrée) vers -Z. L'origine est au sol, au coin
arrière gauche... du volume utile. Chaque pièce entre par l'avant, comme un tiroir, et son origine est le point où elle se fixe.

    python serveur.py modeles [id…]      # FBX dans Art/Composants
    python serveur.py vignettes [id…]    # photos de la boutique
    python serveur.py apercu DOSSIER     # un serveur complet
"""
import math
import sys

import composants as C

F = dict
L, P = .72, .96            # largeur et profondeur de l'armoire
XC = L / 2                 # milieu
AV, AR = -P / 2, P / 2     # plan avant et plan arrière
TIROIR = .56               # largeur utile entre les montants
FOND = .20                 # plan du fond de panier, où tout se branche

C.MATERIAUX.update({"LaqueServeur": ((24, 27, 33), .55, .34, 0), "GrisServeur": ((70, 76, 86), .7, .4, 0), "BleuServeur": ((30, 74, 170), .35, .32, 0),
    # Voyants qui clignotent et écrans de contrôle : le jeu les anime (shader Activite)
    "VoyantsVerts": ((112, 255, 150), 0, .4, 5), "VoyantsCyan": ((64, 232, 232), 0, .4, 5),
    "EcranServeur": ((96, 170, 255), 0, .4, 5), "EcranGivreServeur": ((64, 232, 232), 0, .4, 5), "EcranRoyalServeur": ((255, 176, 84), 0, .4, 5)})


# ---------- Aides ----------

def poignee(m, x, y, z, h, mat="Alu"):
    """Anse de tiroir, verticale."""
    m.tuyau(mat, [(x, y - h / 2, z), (x, y - h / 2, z - .026), (x, y - h / 2 + .012, z - .034), (x, y + h / 2 - .012, z - .034), (x, y + h / 2, z - .026), (x, y + h / 2, z)], .0055)


def verrou(m, x, y, z, mat="Corail"):
    """Levier de déverrouillage, de couleur : c'est ce que l'on tire."""
    m.boite(mat, (x, y, z - .006), (.012, .034, .012), .003, 3); m.boite("Noir", (x, y - .006, z - .013), (.007, .012, .003), .001)


def grille(m, c, l, h, pas=.0095, mat="Noir"):
    m.boite("Puce", (c[0], c[1], c[2] + .003), (l, h, .002), 0); m.maille(mat, c, (l, h), pas, pas * .24, .003, "z")


def voyants(m, x, y, z, n, pas=.011, mats=("VoyantsVerts", "VoyantsCyan", "VoyantsVerts")):
    for i in range(n): m.boite(mats[i % len(mats)], (x + i * pas, y, z - .0012), (.0058, .0034, .0024), .0006)


# ---------- Armoire ----------

def baie(m, h=1.86, corps="LaqueServeur", filet="Led", dore=False, unites=42, ecran="EcranServeur"):
    """Armoire : montants percés, flancs, socle à roulettes, toit ventilé et porte de verre."""
    m.led = filet; e = .05; tole = .004; bas = .11
    fin = "Or" if dore else "Alu"
    # Socle, roulettes et vérins
    m.boite(corps, (XC, bas - .02, 0), (L, .04, P), .004, 3)
    for x in (.075, L - .075):
        for z in (AV + .1, AR - .1):
            m.boite("Acier", (x, bas - .043, z), (.07, .006, .07), .001); m.cyl("Caoutchouc", (x, .033, z + .012), .033, .028, "x", 28, biseau=.005); m.cyl("Alu", (x, .033, z + .012), .015, .031, "x", 18)
            for s in (-1, 1): m.boite("Acier", (x + s * .0185, .05, z + .006), (.004, .046, .038), .001)
        m.cyl("Acier", (x, .036, AV + .035), .008, .072, "y", 14); m.cyl("Noir", (x, .006, AV + .035), .024, .012, "y", 24, biseau=.003)
    # Montants, flancs en deux tôles nervurées, fond grillagé
    for x in (e / 2, L - e / 2):
        for z in (AV + e / 2, AR - e / 2): m.boite(corps, (x, (h + bas) / 2, z), (e, h - bas, e), .005, 3)
        cote = -1 if x < XC else 1; xf = 0 if cote < 0 else L
        for k in range(2):
            y0 = bas + .03 + k * (h - bas - .05) / 2; hh = (h - bas - .05) / 2 - .012
            m.boite(corps, (xf - cote * .006, y0 + hh / 2, 0), (tole, hh, P - 2 * e + .02), .001)
            for i in range(5): m.boite("Puce", (xf - cote * .0036, y0 + hh * .82 - i * .016, 0), (.0008, .006, P * .5), .0004)
            m.cyl(fin, (xf - cote * .003, y0 + hh * .45, AV + .12), .012, .004, "x", 24, biseau=.001)
    m.maille(corps, (XC, (h + bas) / 2, AR - .004), (L - 2 * e, h - bas - .05), .022, .004, .003, "z")
    # Rails percés de l'avant, numérotés comme une vraie baie
    for s, x in ((1, XC - TIROIR / 2 - .012), (-1, XC + TIROIR / 2 + .012)):
        m.boite("Acier", (x, (h + bas) / 2, AV + .075), (.022, h - bas - .06, .003), .0006)
        for i in range(unites * 2): m.boite("Puce", (x, bas + .05 + i * (h - bas - .1) / (unites * 2 - 1), AV + .0732), (.008, .008, .0008), 0)
    m.boite("Puce", (XC, (h + bas) / 2, AR - .06), (L - 2 * e, h - bas - .02, .003), 0)
    # Étagères
    for y in (.118, .412, .968): m.boite("GrisServeur", (XC, y, .02), (TIROIR + .03, .006, P - .2), .001)
    # Toit : trois ventilateurs et leur capot
    m.boite(corps, (XC, h - .012, 0), (L, .024, P), .004, 3)
    for i in range(3): m.ventilateur((.14 + i * .22, h + .012, .05), .19, "y", 1, led=True, pale="Gris")
    # Bandeau : la marque, des voyants, et l'écran de contrôle (de 1,70 à 1,80 m : le jeu y dessine la charge)
    m.boite(corps, (XC, h - .0925, AV + .05), (L - 2 * e, .145, .03), .004, 3); m.texte("Etiquette" if not dore else "Or", "KOLM RACK", (XC - .29, h - .041, AV + .0345), .017)
    m.boite("Noir", (XC, 1.75, AV + .0345), (.516, .112, .004), .002, 3); m.boite(ecran, (XC, 1.75, AV + .032), (.5, .0998, .0012), 0)
    voyants(m, XC + .15, h - .037, AV + .035, 10)
    # Deux profilés lumineux encastrés sur toute la hauteur, et un plafonnier qui éclaire les pièces
    for x in (e * .5, L - e * .5): m.boite("Noir", (x, (h + bas) / 2, AV - .001), (.02, h - bas - .1, .002), .0008); m.boite(m.led, (x, (h + bas) / 2, AV - .0022), (.009, h - bas - .12, .0024), .001, 3)
    for x in (e + .012, L - e - .012): m.boite("Noir", (x, .92, AV + .062), (.016, 1.5, .012), .003); m.boite(m.led, (x + (.0085 if x < XC else -.0085), .92, AV + .062), (.0022, 1.46, .006), .0008)
    m.boite(m.led, (XC, bas - .038, AV + .02), (L - .16, .004, .01), .001)
    for x in (.1, L - .1):
        for z in (AV + .1, AR - .1): m.anneau(fin, (x, h + .012, z), .009, .016, .012, "z", 24)
    # Goulotte des câbles, à droite
    for i in range(14): m.boite("Noir", (XC + TIROIR / 2 + .034, bas + .1 + i * (h - bas - .25) / 13, AV + .12), (.018, .012, .05), .003)
    # Porte
    p = m.panneau; zp = AV - .012
    for x in (.02, L - .02): m.boite(corps, (x, (h + bas) / 2, zp), (.04, h - bas, .018), .004, 3, cible=p)
    for y in (bas + .02, h - .02): m.boite(corps, (XC, y, zp), (L - .08, .04, .018), .004, 3, cible=p)
    m.boite("Verre", (XC, (h + bas) / 2, zp), (L - .076, h - bas - .076, .005), .001, cible=p)
    m.boite(fin, (L - .02, .98, zp - .017), (.014, .26, .012), .004, 3, cible=p); [m.boite(fin, (L - .02, .98 + s * .1, zp - .01), (.012, .016, .012), .002, cible=p) for s in (-1, 1)]
    for y in (.4, h - .3): m.cyl("Acier", (.004, y, zp + .002), .007, .07, "y", 16, cible=p)
    # Où sortent les deux câbles muraux, derrière
    m.boite("Noir", (XC - .12, .2, AR + .001), (.07, .05, .012), .002); m.boite("Noir", (XC + .14, .2, AR + .001), (.04, .035, .012), .002)
    m.points.update({"PowerSupply": (XC, .125, FOND), "Motherboard": (XC, .42, FOND), "Secteur": (XC - .12, .2, AR + .009), "Reseau": (XC + .14, .2, AR + .009)})


# ---------- Alimentation ----------

def alimentation(m, blocs=3, corps="GrisServeur", levier="Corail"):
    """Tiroir de blocs redondants, en bas de la baie. Origine : milieu du dessous, au fond."""
    h = .27; pz = FOND - AV - .09; z = -pz; l = TIROIR
    m.boite(corps, (0, h / 2, z / 2), (l, h, pz), .003); m.boite("Noir", (0, h / 2, z - .001), (l - .012, h - .012, .004), .001)
    w = (l - .03) / blocs
    for i in range(blocs):
        x = (i - (blocs - 1) / 2) * w; m.boite("Acier", (x, .155, z - .008), (w - .008, .2, .016), .002)
        t = min(w * .78, .115); m.ventilateur((x, .185, z - .017), t, "z", -1, pale="Gris"); grille(m, (x, .087, z - .017), w * .7, .036)
        poignee(m, x - w * .36, .1, z - .016, .07); verrou(m, x + w * .36, .09, z - .016, levier); voyants(m, x + w * .1, .115, z - .016, 2, mats=("VoyantsVerts", "VoyantsCyan"))
    m.boite("Puce", (0, .028, z - .006), (l - .03, .036, .01), .002)
    for i in range(blocs * 2): m.boite("Noir", (-l / 2 + .05 + i * (l - .1) / (blocs * 2 - 1), .028, z - .013), (.03, .024, .008), .003, 3); m.boite("Alu", (-l / 2 + .05 + i * (l - .1) / (blocs * 2 - 1), .034, z - .0175), (.012, .004, .002), .0006)
    m.points.update({"Sortie": (l / 2 - .02, h + .004, z + .06), "Secteur": (-.12, .06, .02)})


# ---------- Fond de panier : la carte mère du serveur ----------

def fond(m, circuit="CircuitVert", bord="Alu", pins="Bleu", luxe=False):
    """Grande carte verticale au fond. Origine : milieu du bas. Tout se branche dessus, de face."""
    l, h = TIROIR - .01, 1.2; yc = .55   # au-dessus du tiroir des accélérateurs
    m.boite(circuit, (0, h / 2, .004), (l, h, .008), .002)
    for s in (-1, 1): m.boite(bord, (s * (l / 2 - .004), h / 2, -.004), (.008, h, .012), .001)
    for y in (.004, yc - .02, h - .004): m.boite(bord, (0, y, -.004), (l, .008, .012), .001)
    # Connecteurs des huit accélérateurs
    for i in range(8):
        x = -l / 2 + .062 + i * (l - .124) / 7
        for y in (.13, .37): m.boite("Puce", (x, y, -.012), (.022, .13, .024), .003); m.boite("Or", (x, y, -.0245), (.006, .116, .001), 0)
    # Supports : deux processeurs, mémoire, disques
    for s in (-1, 1):
        m.boite("Noir", (-.13 + s * .072, yc + .34, -.006), (.118, .13, .012), .002); m.boite("Or", (-.13 + s * .072, yc + .34, -.0125), (.088, .096, .001), 0)
        for a in (-1, 1): m.tuyau("Acier", [(-.13 + s * .072 + a * .056, yc + .285, -.012), (-.13 + s * .072 + a * .056, yc + .395, -.012)], .0024)
    for i in range(16): m.boite(pins if i % 2 else "Noir", (.052 + i * .0135, yc + .34, -.008), (.0085, .2, .016), .0012)
    for i in range(12): m.boite("Puce", (-.215 + i * .039, yc + .07, -.009), (.024, .09, .018), .002)
    # Régulation, puces et condensateurs
    for i in range(18): m.boite("GrisServeur", (-.255 + i * .0145, yc + .455, -.008), (.011, .014, .012), .002); m.cyl("Alu", (-.255 + i * .0145, yc + .478, -.009), .0046, .014, "z", 14, biseau=.001)
    for s in (-1, 1): m.boite("BleuServeur" if not luxe else "Or", (-.13 + s * .072, yc + .505, -.016), (.12, .032, .024), .003); [m.boite("Noir", (-.13 + s * .072, yc + .492 + k * .0085, -.0285), (.112, .0026, .003), .0006) for k in range(4)]
    for x, y, a in ((.09, yc + .5, .034), (.16, yc + .5, .026), (.22, yc + .5, .03), (.0, yc + .16, .028), (-.22, yc + .19, .03)): m.puce((x, y, -.0008), a, a, .003)
    m.texte("Etiquette", "VIREO RACK", (-.255, yc + .215, -.0004), .013); voyants(m, .2, yc + .19, -.001, 5)
    for i in range(9): m.boite("Noir", (l / 2 - .03, yc + .15 + i * .012, -.012), (.012, .0095, .022), .001)
    for i, (x, y) in enumerate(((-l / 2 + .018, .05), (l / 2 - .018, .05), (-l / 2 + .018, yc), (l / 2 - .018, yc), (-l / 2 + .018, h - .03), (l / 2 - .018, h - .03))): m.points[f"Vis{i + 1}"] = (x, y, -.001)
    m.points.update({"GraphicsCard": (0, .012, -.024), "Processor": (-.13, yc + .34, -.013), "Cooler": (-.13, yc + .34, -.03), "Memory": (.153, yc + .34, -.016), "Storage": (0, yc + .07, -.018),
                     "Prise24": (l / 2 - .03, yc + .2, -.024), "Prise8": (-l / 2 + .03, yc + .47, -.02), "Reseau": (.16, yc + .2, .02)})


# ---------- Pièces du fond de panier ----------

def processeurs(m, plaque="Alu", marque="ORBE", coeurs="128"):
    """Paire de processeurs sur leur support."""
    for s in (-1, 1):
        x = s * .072; m.boite("CircuitVert", (x, 0, -.002), (.092, .1, .004), .001); m.boite(plaque, (x, 0, -.0075), (.078, .086, .008), .003, 3); m.boite(plaque, (x, 0, -.0125), (.064, .07, .003), .001)
        m.texte("Noir", marque, (x - .026, .008, -.0142), .012); m.texte("Noir", coeurs, (x - .026, -.012, -.0142), .012)
        for k in range(6): m.boite("Or", (x - .039 + k * .0155, .0465, -.0045), (.008, .003, .001), 0)


def memoire(m, n=16, radiateur="Noir", bande="Led"):
    """Seize barrettes debout."""
    for i in range(n):
        x = (i - (n - 1) / 2) * .0135; m.boite("CircuitVert", (x, 0, -.022), (.0016, .19, .044), .0004); m.boite(radiateur, (x, 0, -.026), (.0066, .188, .034), .0014); m.boite(bande, (x, 0, -.0448), (.0036, .17, .003), .0008)
        for k in range(5): m.boite("Puce", (x + .0034, -.07 + k * .035, -.026), (.0005, .012, .022), 0)
    for s in (-1, 1): m.boite("Etiquette", (s * .03, .05 * s, -.0464), (.02, .03, .0004), 0)


def stockage(m, n=12, corps="GrisServeur", levier="Corail"):
    """Douze tiroirs de disques extractibles."""
    pz = FOND - AV - .2; l = TIROIR - .04; w = l / n
    m.boite("Noir", (0, 0, -.06), (l + .012, .124, .12), .003); 
    for i in range(n):
        x = (i - (n - 1) / 2) * w; m.boite(corps, (x, 0, -.13), (w - .004, .114, .04), .002); grille(m, (x, .012, -.1515), w - .014, .062, .0068); verrou(m, x, -.038, -.15, levier); voyants(m, x - .006, .05, -.15, 2, .012, ("VoyantsVerts", "VoyantsCyan"))


def refroidisseur(m, tubes="Bleu", bloc="Alu", ecran=False):
    """Plaques froides à eau sur les deux processeurs, tuyaux et pompe."""
    for s in (-1, 1):
        x = s * .072; m.boite("Cuivre", (x, 0, -.003), (.09, .098, .006), .001); m.boite("Noir", (x, 0, -.02), (.1, .108, .028), .006, 3); m.boite(bloc, (x, 0, -.0355), (.084, .092, .004), .002); m.boite("Puce" if ecran else m.led, (x, 0, -.0382), (.05, .056 if ecran else .005, .0016), .0006)
        if ecran: m.boite("LedCyan", (x, 0, -.0394), (.034, .004, .0006), 0); m.boite("LedCyan", (x, .014, -.0394), (.022, .003, .0006), 0)
        for a in (-1, 1):
            for b in (-1, 1): m.cyl("Acier", (x + a * .043, b * .047, -.036), .0052, .012, "z", 16, biseau=.001)
        for a in (-1, 1): m.cyl("Alu", (x + a * .022, .056, -.022), .0095, .02, "y", 20, biseau=.002)
    m.tuyau(tubes, [(-.05, .06, -.022), (-.05, .085, -.03), (-.02, .1, -.045), (.02, .1, -.045), (.05, .085, -.03), (.05, .06, -.022)], .0078)
    for x, s in ((-.094, -1), (.094, 1)): m.tuyau(tubes, [(x, .06, -.022), (x, .1, -.03), (x + s * .008, .15, -.05), (x + s * .004, .2, -.06), (x, .225, -.05)], .0078)
    m.boite("Noir", (0, .235, -.045), (.26, .03, .06), .006, 3); m.boite(m.led, (0, .235, -.0755), (.2, .004, .0014), .0004)
    for x in (-.094, .094): m.cyl("Alu", (x, .222, -.05), .011, .014, "y", 20)


def accelerateurs(m, n=8, corps="LaqueServeur", filet="LedVerte", accent="Alu", nom="ORÉA H1", face="grille", levier="Corail"):
    """Huit accélérateurs debout dans leur tiroir. Origine : milieu du bas, contre le fond de panier."""
    pz = FOND - .024 - AV - .12; z = -pz; l = TIROIR - .012; h = .5; w = (l - .02) / n
    m.boite("GrisServeur", (0, .006, z / 2), (l, .012, pz), .002); [m.boite("GrisServeur", (s * (l / 2 - .003), h / 2, z / 2), (.006, h, pz), .001) for s in (-1, 1)]
    for i in range(n):
        x = (i - (n - 1) / 2) * w; m.boite(corps, (x, h / 2 + .006, z / 2 - .002), (w - .006, h - .02, pz - .02), .004, 3); m.boite(accent, (x, h / 2 + .006, z - .004), (w - .008, h - .024, .008), .003, 3)
        t = w - .02
        if face == "ventilateurs":   # H2 : quatre petites turbines l'une au-dessus de l'autre
            m.boite("Noir", (x, .3, z - .0095), (t + .004, .29, .004), .002)
            for k in range(5):       # hélices simples et immobiles : quarante de plus à tourner par serveur coûteraient cher
                y = .186 + k * .057; m.boite("GrisServeur", (x, y, z - .0125), (t + .002, t + .002, .003), .003, 3); m.cyl("Noir", (x, y, z - .0145), t * .47, .002, "z", 40)
                for a in range(4): m.boite("Alu", (x, y, z - .0165), (t * .84, .0042, .0009), 0, rot=C.Matrix.Rotation(a * math.pi / 4 + .2, 3, "Y") @ C.Matrix.Rotation(.45, 3, "X"))
                m.cyl("Noir", (x, y, z - .0175), t * .17, .004, "z", 24, biseau=.0008); m.boite(filet, (x, y, z - .0197), (.003, .003, .0008), .0003)
        elif face == "eau":          # H3 : plaque froide, deux raccords rapides et un tube de liquide lumineux
            m.boite("Noir", (x, .3, z - .0095), (t + .004, .29, .004), .002); m.boite("GrisServeur", (x, .3, z - .013), (t - .006, .27, .006), .003, 3)
            m.tuyau(filet, [(x - .011, .19, z - .018), (x - .011, .4, z - .018), (x, .418, z - .02), (x + .011, .4, z - .018), (x + .011, .19, z - .018)], .0042)
            for a in (-.011, .011): m.cyl("Alu", (x + a, .182, z - .018), .0072, .022, "y", 18, biseau=.002)
        elif face == "royale":       # H4 : losanges de lumière sous une résille dorée
            m.boite("Noir", (x, .3, z - .0095), (t + .004, .29, .004), .002)
            for k in range(6): m.boite(filet, (x, .187 + k * .045, z - .0125), (.0165, .0165, .003), .001, rot=C.Matrix.Rotation(math.pi / 4, 3, "Y"))
            m.maille(accent, (x, .3, z - .0165), (t, .28), .0135, .0016, .003, "z")
        else: grille(m, (x, .3, z - .0105), t, .28, .0085)
        voyants(m, x - .011, .137, z - .0092, 3, .011)
        m.boite(filet, (x, .464, z - .0092), (w - .022, .005, .0024), .0008); m.boite(filet, (x, .15, z - .0092), (.0045, .02, .0024), .0008)
        poignee(m, x, .092, z - .008, .078, "Noir"); verrou(m, x, .034, z - .007, levier)
        m.boite("Puce", (x, .479, z - .0088), (w - .024, .012, .001), 0)
    m.texte("Etiquette", nom, (-l / 2 + .02, .4745, z - .0096), .0085)
    m.points["Prise"] = (l / 2 - .03, h + .004, z + .1)


OBJETS = {
    "serveur-baie": (baie, F()), "serveur-baie-givre": (baie, F(corps="Blanc", filet="LedCyan", ecran="EcranGivreServeur")), "serveur-baie-royale": (baie, F(corps="Nuit", filet="LedAmbre", dore=True, ecran="EcranRoyalServeur")),
    "serveur-alim-6": (alimentation, F(blocs=2)), "serveur-alim-12": (alimentation, F(blocs=3, levier="Bleu")), "serveur-alim-24": (alimentation, F(blocs=4, corps="Nuit", levier="Or")),
    "serveur-fond-s1": (fond, F()), "serveur-fond-s2": (fond, F(circuit="CircuitNoir", bord="Or", pins="Violet", luxe=True)),
    "serveur-cpu-128": (processeurs, F()), "serveur-cpu-192": (processeurs, F(coeurs="192")), "serveur-cpu-384": (processeurs, F(plaque="Or", marque="ORBE X", coeurs="384")),
    "serveur-memoire-512": (memoire, F(radiateur="Alu", bande="Etiquette")), "serveur-memoire-1024": (memoire, F()), "serveur-memoire-4096": (memoire, F(radiateur="Or", bande="LedAmbre")),
    "serveur-disques-32": (stockage, F()), "serveur-disques-128": (stockage, F(corps="Nuit", levier="Or")),
    "serveur-eau": (refroidisseur, F()), "serveur-eau-pro": (refroidisseur, F(tubes="Violet", ecran=True)),
    "serveur-gpu-h1": (accelerateurs, F()), "serveur-gpu-h2": (accelerateurs, F(filet="LedCyan", nom="ORÉA H2", face="ventilateurs", levier="Bleu")), "serveur-gpu-h3": (accelerateurs, F(corps="Nuit", filet="LedViolette", nom="ORÉA H3", face="eau", levier="Violet")), "serveur-gpu-h4": (accelerateurs, F(corps="Nuit", filet="LedAmbre", accent="Or", nom="ORÉA H4", face="royale", levier="Or")),
}
C.COMPOSANTS.update(OBJETS)
C.VUES.update({baie: (.62, -1.0, .22), alimentation: (.5, -1.0, .3), fond: (.4, -1.0, .15), processeurs: (.35, -1.0, .3), memoire: (.6, -1.0, .3), stockage: (.5, -1.0, .3), refroidisseur: (.5, -1.0, .35), accelerateurs: (.55, -1.0, .3)})


def complet(porte=True, suite=0):
    """Un serveur monté, pour juger l'ensemble."""
    choix = (("serveur-baie", "serveur-alim-12", "serveur-fond-s1", "serveur-gpu-h1", "serveur-memoire-1024", "serveur-disques-32", "serveur-cpu-128", "serveur-eau"),
             ("serveur-baie-royale", "serveur-alim-24", "serveur-fond-s2", "serveur-gpu-h4", "serveur-memoire-4096", "serveur-disques-128", "serveur-cpu-384", "serveur-eau-pro"))[suite]

    def f(m):
        places = {}

        def poser(nom, au):
            t = C.Modele(); t.led = m.led; fn, a = OBJETS[nom]; fn(t, **a)
            for o in t.formes + [x for r in t.rotors for x in r[2]] + (t.panneau if porte else []): o.location = (o.location[0] + au[0], o.location[1] + au[2], o.location[2] + au[1]); m.formes.append(o)
            if not porte: [C.bpy.data.objects.remove(o, do_unlink=True) for o in t.panneau]
            for k, v in t.points.items(): places[k] = tuple(v[i] + au[i] for i in range(3))
        poser(choix[0], (0, 0, 0))
        for nom, lieu in zip(choix[1:], ("PowerSupply", "Motherboard", "GraphicsCard", "Memory", "Storage", "Processor", "Cooler")): poser(nom, places[lieu])
    return f


if __name__ == "__main__":
    noms = sys.argv[2:] or list(OBJETS)
    if sys.argv[1] == "modeles":
        for n in noms: C.exporter(n)
        C.ecrire_materiaux()
    elif sys.argv[1] == "vignettes":
        for n in noms: C.photo(n)
    else:
        C.PHOTOS = C.Path(sys.argv[2])
        for nom, porte, suite in (("serveur-ouvert", False, 0), ("serveur-ferme", True, 0), ("serveur-royal", False, 1)):
            if len(sys.argv) > 3 and nom not in sys.argv[3:]: continue
            f = complet(porte, suite); C.COMPOSANTS[nom] = (f, F()); C.VUES[f] = (.32, -1.0, .1); C.photo(nom)
