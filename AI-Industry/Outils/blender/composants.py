"""Modèles 3D des composants et photos de la boutique, fabriqués avec Blender (module Python « bpy »).

    pip install bpy pillow
    python composants.py textures
    python composants.py modeles [identifiant...]   -> Assets/AIIndustry/Art/Composants/*.fbx et materiaux.json
    python composants.py photos  [identifiant...]   -> Assets/AIIndustry/UI/Images/Produits/*.png

Repère d'un composant monté : X de l'arrière vers la façade, Y vers le haut, côté ouvert du boîtier vers -Z.
Dans Blender : X = X, Y = Z, Z = Y. Unités : mètres. L'origine d'un modèle est son point de fixation.
"""
import json, math, sys
from pathlib import Path
import bpy
import bmesh  # disponible seulement une fois bpy chargé
import numpy as np
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

RACINE = Path(__file__).resolve().parents[2] / "Assets/AIIndustry"
SORTIE, PHOTOS, POLICE = RACINE / "Art/Composants", RACINE / "UI/Images/Produits", RACINE / "UI/Polices/Manrope_700Bold.ttf"

# nom : (couleur sRGB, métal, rugosité, émission)
MATERIAUX = {
    "Noir": ((30, 32, 36), 0.0, 0.55, 0), "NoirMetal": ((44, 47, 53), 0.85, 0.38, 0), "Blanc": ((226, 229, 233), 0.0, 0.42, 0),
    "Gris": ((104, 110, 119), 0.1, 0.5, 0), "Alu": ((186, 192, 199), 1.0, 0.3, 0), "Acier": ((138, 144, 152), 1.0, 0.42, 0),
    "Cuivre": ((214, 134, 92), 1.0, 0.25, 0), "Or": ((228, 186, 98), 1.0, 0.28, 0), "CircuitVert": ((22, 74, 58), 0.0, 0.4, 0),
    "CircuitNoir": ((22, 25, 31), 0.0, 0.38, 0), "Bleu": ((52, 98, 228), 0.2, 0.36, 0), "Corail": ((240, 104, 74), 0.1, 0.38, 0),
    "Puce": ((16, 17, 20), 0.0, 0.32, 0), "Pate": ((158, 162, 168), 0.0, 0.7, 0), "Etiquette": ((240, 241, 243), 0.0, 0.6, 0),
    "Beige": ((205, 193, 164), 0.0, 0.6, 0), "BeigeFonce": ((168, 156, 130), 0.0, 0.6, 0), "Tole": ((150, 153, 154), 0.8, 0.5, 0), "Violet": ((104, 78, 196), 0.2, 0.36, 0), "Bronze": ((132, 98, 70), 0.9, 0.36, 0),
    "Led": ((112, 176, 255), 0.0, 0.4, 5), "LedAmbre": ((255, 176, 84), 0.0, 0.4, 5), "LedRose": ((255, 96, 168), 0.0, 0.4, 5), "Verre": ((120, 140, 156), 0.0, 0.04, 0),
    "Vert": ((74, 168, 116), 0.0, 0.42, 0), "Rose": ((226, 122, 158), 0.0, 0.42, 0), "AluBrosse": ((196, 201, 207), 0.95, 0.34, 0), "Caoutchouc": ((18, 19, 21), 0.0, 0.85, 0), "CableCorail": ((224, 84, 58), 0.0, 0.7, 0), "CableBlanc": ((232, 230, 224), 0.0, 0.62, 0), "CableViolet": ((122, 78, 214), 0.0, 0.42, 0), "CableNoir": ((26, 27, 30), 0.0, 0.62, 0), "CableBleu": ((44, 104, 214), 0.0, 0.5, 0),
    "Bois": ((158, 108, 68), 0.0, 0.52, 0), "BoisClair": ((206, 168, 122), 0.0, 0.5, 0), "Cuir": ((112, 66, 40), 0.0, 0.6, 0), "Tissu": ((62, 66, 72), 0.0, 0.95, 0), "Laque": ((10, 11, 14), 0.1, 0.08, 0), "Nuit": ((28, 38, 66), 0.6, 0.32, 0),
    # Décor : toiles, bois et feuillages reçoivent leur texture dans Unity (voir ProductBuilder)
    "ToileBlanche": ((226, 224, 218), 0.0, 0.95, 0), "ToileEcrue": ((208, 198, 178), 0.0, 0.95, 0), "ToileRouille": ((186, 98, 58), 0.0, 0.95, 0), "ToileMarine": ((44, 62, 92), 0.0, 0.95, 0), "ToileMoutarde": ((214, 162, 66), 0.0, 0.95, 0), "ToileGrise": ((122, 126, 132), 0.0, 0.95, 0),
    "Chene": ((206, 160, 108), 0.0, 0.55, 0), "Papier": ((236, 230, 216), 0.0, 0.8, 0), "Ceramique": ((222, 216, 204), 0.0, 0.3, 0), "Terre": ((58, 42, 32), 0.0, 0.95, 0), "Cafe": ((44, 24, 14), 0.0, 0.12, 0), "Carton": ((184, 142, 98), 0.0, 0.85, 0),
    "Feuille": ((46, 104, 58), 0.0, 0.42, 0), "FeuilleClaire": ((112, 156, 74), 0.0, 0.42, 0),
    "Menthe": ((130, 206, 178), 0.0, 0.42, 0), "Givre": ((206, 222, 236), 0.4, 0.24, 0), "LedCyan": ((64, 232, 232), 0.0, 0.4, 5), "LedVerte": ((112, 255, 150), 0.0, 0.4, 5), "LedViolette": ((168, 104, 255), 0.0, 0.4, 5), "LedRouge": ((255, 72, 60), 0.0, 0.4, 5), "LedBlanche": ((236, 242, 255), 0.0, 0.4, 5),
    "Translucide": ((214, 222, 230), 0.0, 0.18, 0), "Ferrite": ((82, 86, 92), 0.35, 0.62, 0), "PisteVerte": ((44, 112, 82), 0.1, 0.34, 0), "PisteNoire": ((44, 49, 60), 0.15, 0.34, 0),
    # PC jojolebg35120 : tout est rouge
    "RougeLaque": ((202, 10, 20), 0.2, 0.1, 0), "RougeMat": ((148, 8, 16), 0.1, 0.42, 0), "RougeMetal": ((190, 16, 26), 0.85, 0.26, 0), "CircuitRouge": ((96, 8, 14), 0.0, 0.38, 0), "CircuitViolet": ((46, 18, 88), 0.0, 0.38, 0), "CableRouge": ((206, 14, 24), 0.0, 0.55, 0),
    # Montagne
    "Meleze": ((122, 74, 42), 0.0, 0.5, 0), "Glace": ((150, 204, 232), 0.15, 0.1, 0), "Neige": ((240, 246, 252), 0.0, 0.6, 0), "Sapin": ((26, 88, 64), 0.0, 0.5, 0), "Polaire": ((24, 160, 150), 0.7, 0.25, 0),
    # Extérieur. Une vitre « VitreSoir » s'allume la nuit, comme « Lanterne » et « Phare » (voir NightGlow dans Unity).
    "EnduitCreme": ((232, 220, 196), 0.0, 0.92, 0), "EnduitSable": ((208, 178, 142), 0.0, 0.92, 0), "EnduitBlanc": ((236, 234, 228), 0.0, 0.92, 0), "EnduitBleu": ((150, 172, 186), 0.0, 0.92, 0), "EnduitRose": ((206, 160, 140), 0.0, 0.92, 0),
    "Brique": ((255, 255, 255), 0.0, 0.92, 0), "BriqueClaire": ((255, 255, 255), 0.0, 0.92, 0), "Tuile": ((255, 255, 255), 0.0, 0.88, 0), "Ardoise": ((255, 255, 255), 0.0, 0.7, 0), "Soubassement": ((255, 255, 255), 0.0, 0.9, 0), "BardageGris": ((150, 164, 176), 0.3, 0.5, 0), "BardageSombre": ((58, 66, 78), 0.3, 0.5, 0), "Graviers": ((255, 255, 255), 0.0, 0.95, 0),
    "Ecorce": ((255, 255, 255), 0.0, 0.95, 0), "Planches": ((255, 255, 255), 0.0, 0.85, 0), "PlanchesBlanches": ((236, 234, 226), 0.0, 0.7, 0), "Vitre": ((40, 52, 62), 0.0, 0.06, 0), "VitreSoir": ((44, 54, 62), 0.0, 0.06, 0), "Rideau": ((214, 206, 192), 0.0, 0.9, 0),
    "Huisserie": ((238, 238, 236), 0.0, 0.4, 0), "HuisserieSombre": ((46, 50, 56), 0.0, 0.4, 0), "VoletBleu": ((74, 106, 132), 0.0, 0.55, 0), "VoletVert": ((82, 108, 88), 0.0, 0.55, 0), "VoletRouge": ((138, 58, 48), 0.0, 0.55, 0), "PorteBois": ((132, 84, 50), 0.0, 0.5, 0), "Zinc": ((142, 150, 158), 0.8, 0.45, 0),
    "Fonte": ((58, 60, 62), 0.6, 0.6, 0), "MatPublic": ((44, 52, 54), 0.4, 0.45, 0), "Lanterne": ((255, 226, 176), 0.0, 0.4, 0), "PanneauBleu": ((26, 60, 138), 0.0, 0.4, 0),
    "AutoBlanche": ((232, 234, 236), 0.0, 0.14, 0), "AutoBleue": ((38, 74, 128), 0.35, 0.16, 0), "AutoVerte": ((34, 78, 58), 0.3, 0.16, 0), "AutoCreme": ((236, 222, 190), 0.0, 0.2, 0), "AutoRouge": ((156, 32, 30), 0.25, 0.16, 0), "AutoGrise": ((126, 134, 142), 0.7, 0.22, 0), "AutoOrange": ((232, 148, 56), 0.0, 0.2, 0), "AutoJaune": ((250, 214, 74), 0.0, 0.2, 0), "Pneu": ((20, 21, 23), 0.0, 0.9, 0), "PhareFourgon": ((250, 246, 236), 0.0, 0.1, 0), "Phare": ((250, 246, 236), 0.0, 0.1, 0), "FeuRouge": ((150, 20, 20), 0.0, 0.12, 0),
    # Personnage des amis. « PullAmi » prend dans Unity la couleur du joueur.
    "PullAmi": ((44, 88, 200), 0.0, 0.5, 0), "Oeil": ((24, 20, 20), 0.0, 0.7, 0),
    # Véhicules et vêtements des joueurs : ces matériaux prennent dans Unity la couleur choisie.
    "PeintureVehicule": ((38, 90, 190), 0.3, 0.18, 0), "JanteVehicule": ((186, 192, 199), 1.0, 0.3, 0), "NeonVehicule": ((90, 160, 255), 0.0, 0.4, 5), "TissuHaut": ((236, 236, 232), 0.0, 0.85, 0), "TissuBas": ((58, 82, 126), 0.0, 0.88, 0),
    "VerreAuto": ((14, 20, 26), 0.0, 0.04, 0), "VerrePhare": ((214, 226, 236), 0.0, 0.03, 0), "VerreRouge": ((190, 12, 16), 0.0, 0.05, 0), "Chrome": ((222, 226, 230), 1.0, 0.08, 0), "Carbone": ((26, 28, 32), 0.3, 0.3, 0), "Alcantara": ((38, 40, 46), 0.0, 0.92, 0), "CuirSiege": ((70, 60, 54), 0.0, 0.5, 0), "Clignotant": ((255, 138, 24), 0.0, 0.2, 0), "GyroBleu": ((30, 84, 235), 0.0, 0.1, 0),
    "GiletFluo": ((214, 236, 40), 0.0, 0.7, 0), "BandeReflet": ((206, 210, 214), 0.4, 0.3, 0), "CasqueJaune": ((248, 196, 40), 0.0, 0.3, 0), "Velours": ((150, 30, 46), 0.0, 0.8, 0), "Miroir": ((226, 232, 238), 1.0, 0.02, 0),
    "HaieFond": ((30, 44, 22), 0.0, 1.0, 0), "PlanteRameau": ((206, 216, 200), 0.0, 0.7, 0), "PlanteClaire": ((226, 212, 172), 0.0, 0.7, 0), "PlanteHaie": ((206, 216, 200), 0.0, 0.7, 0), "PlanteHerbe": ((206, 216, 200), 0.0, 0.8, 0), "PlanteFleurs": ((255, 255, 255), 0.0, 0.8, 0), "PlanteSapin": ((206, 216, 200), 0.0, 0.7, 0), "Rocher": ((255, 255, 255), 0.0, 0.9, 0),
}

# matériau : (image, répétitions par mètre). Les plantes utilisent l'image entière, découpée par sa transparence.
IMAGES = {
    **{n: ("Ext_Enduit.jpg", 0.4) for n in ("EnduitCreme", "EnduitSable", "EnduitBlanc", "EnduitBleu", "EnduitRose")}, "Brique": ("Ext_Brique.jpg", 1.05), "BriqueClaire": ("Ext_BriqueClaire.jpg", 0.9), "Tuile": ("Ext_Tuile.jpg", 0.42), "Ardoise": ("Ext_Ardoise.jpg", 0.42),
    "Soubassement": ("Ext_Beton.jpg", 0.4), "BardageGris": ("Ext_Bardage.jpg", 0.5), "BardageSombre": ("Ext_Bardage.jpg", 0.5), "Graviers": ("Ext_Graviers.jpg", 0.5), "Ecorce": ("Ext_Ecorce.jpg", 0.9), "Planches": ("Ext_Planches.jpg", 0.8), "PlanchesBlanches": ("Ext_Planches.jpg", 0.8),
    "PlanteRameau": ("Plante_Rameau.png", 0), "PlanteClaire": ("Plante_Rameau.png", 0), "PlanteHaie": ("Plante_Haie.png", 0), "PlanteHerbe": ("Plante_Herbe.png", 0), "PlanteFleurs": ("Plante_Fleurs.png", 0), "PlanteSapin": ("Plante_Sapin.png", 0), "Rocher": ("Ext_Rocher.jpg", 2.5),
}


def lin(c):
    c /= 255
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def materiau(nom):
    m = bpy.data.materials.get(nom)
    if m: return m
    rgb, metal, rugosite, emission = MATERIAUX[nom]
    m = bpy.data.materials.new(nom); m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); c = (*[lin(v) for v in rgb], 1)
    p.inputs["Base Color"].default_value, p.inputs["Metallic"].default_value, p.inputs["Roughness"].default_value = c, metal, rugosite
    if emission: p.inputs["Emission Color"].default_value, p.inputs["Emission Strength"].default_value = c, 2.2
    if nom.startswith("Circuit") or nom == "AluBrosse":
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(RACINE / f"Art/Textures/{nom}.png"), check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
    if nom in IMAGES:
        fichier, pas = IMAGES[nom]; n = m.node_tree.nodes; l = m.node_tree.links; t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(RACINE / f"Art/Textures/{fichier}"), check_existing=True); x = n.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; x.inputs[7].default_value = c
        l.new(t.outputs[0], x.inputs[6]); l.new(x.outputs[2], p.inputs["Base Color"])
        if pas: e = n.new("ShaderNodeMapping"); u = n.new("ShaderNodeTexCoord"); e.inputs["Scale"].default_value = (pas / 10,) * 3; l.new(u.outputs["UV"], e.inputs["Vector"]); l.new(e.outputs[0], t.inputs["Vector"])
        else: l.new(t.outputs[1], p.inputs["Alpha"])
    if nom.startswith("Verre") and nom != "Verre": p.inputs["Alpha"].default_value = {"VerreAuto": 0.62, "VerrePhare": 0.14, "VerreRouge": 0.6}.get(nom, 0.3)
    if nom == "MasqueEau": p.inputs["Alpha"].default_value = 0.0   # invisible : cache seulement la mer
    if nom == "Verre": p.inputs["Transmission Weight"].default_value = 1.0; p.inputs["Alpha"].default_value = 0.22
    return m


def projeter(me):
    """Coordonnées de texture à l'échelle réelle : une répétition tous les 10 cm, selon la face dominante."""
    uv = me.uv_layers.new(name="UVMap").data
    for p in me.polygons:
        a, b = ((1, 2), (0, 2), (0, 1))[max(range(3), key=lambda i: abs(p.normal[i]))]
        for i in p.loop_indices: c = me.vertices[me.loops[i].vertex_index].co; uv[i].uv = (c[a] * 10, c[b] * 10)


def texture_circuit(nom, fond, piste, graine):
    """Pistes de cuivre sous le vernis : faisceaux parallèles avec des coudes à 45°, et trous métallisés."""
    from PIL import Image, ImageDraw
    import random
    g = random.Random(graine); n = 2048; img = Image.new("RGB", (n, n), fond); d = ImageDraw.Draw(img)
    for _ in range(130):
        x, y, k, pas, ep = g.randrange(n), g.randrange(n), g.choice((2, 3, 4, 6, 9)), g.choice((9, 12)), g.choice((3, 4)); sens = g.choice(((1, 0), (0, 1), (-1, 0), (0, -1))); a, b = g.randrange(120, 520), g.randrange(40, 260); cote = g.choice((-1, 1))
        for i in range(k):
            ox, oy = (0, i * pas) if sens[0] else (i * pas, 0); px, py = x + ox, y + oy; dec = i * pas * 0.41 * -cote * (sens[0] + sens[1]); q1 = (px + sens[0] * (a + dec), py + sens[1] * (a + dec))
            diag = (sens[0] * b if sens[0] else cote * b, sens[1] * b if sens[1] else cote * b); q2 = (q1[0] + diag[0], q1[1] + diag[1]); q3 = (q2[0] + sens[0] * a, q2[1] + sens[1] * a)
            for dx in (-n, 0, n):
                for dy in (-n, 0, n):
                    pts = [(u + dx, v + dy) for u, v in ((px, py), q1, q2, q3)]
                    if max(u for u, _ in pts) < 0 or min(u for u, _ in pts) > n or max(v for _, v in pts) < 0 or min(v for _, v in pts) > n: continue
                    d.line(pts, fill=piste, width=ep, joint="curve")
                    for u, v in (pts[0], pts[3]): d.ellipse((u - 6, v - 6, u + 6, v + 6), fill=tuple(min(255, c + 40) for c in piste)); d.ellipse((u - 2, v - 2, u + 2, v + 2), fill=(8, 10, 12))
    img.resize((1024, 1024), Image.LANCZOS).save(RACINE / f"Art/Textures/{nom}.png", optimize=True)


def ecrire_materiaux():
    """Écrit la palette. Les matériaux propres à d'autres scripts, déjà dans le fichier, y restent."""
    chemin = SORTIE / "materiaux.json"; autres = [x for x in json.load(open(chemin))["materiaux"] if x["nom"] not in MATERIAUX] if chemin.exists() else []
    json.dump({"materiaux": [{"nom": n, "image": IMAGES.get(n, ("", 0))[0], "pas": IMAGES.get(n, ("", 0))[1], "r": c[0], "v": c[1], "b": c[2], "metal": me, "lisse": round(1 - ru, 3), "emission": em} for n, (c, me, ru, em) in MATERIAUX.items()] + autres}, open(SORTIE / "materiaux.json", "w"), indent=1)


def texture_brosse():
    """Aluminium brossé : fines rayures horizontales, presque blanches pour teinter le métal sans l'assombrir."""
    from PIL import Image
    g = np.random.default_rng(5); n = 512; raies = g.normal(0, 1, (n, n)); f = np.fft.rfft(raies, axis=1); f *= np.exp(-np.arange(f.shape[1]) / 7.0); raies = np.fft.irfft(f, n, axis=1); raies /= raies.std()
    img = np.clip(222 + raies * 11, 150, 255).astype(np.uint8); Image.fromarray(np.stack([img] * 3, -1)).save(RACINE / "Art/Textures/AluBrosse.png", optimize=True)


class Modele:
    """Rassemble des formes ; chaque forme garde son matériau. Un rotor est un objet à part, pour tourner dans le jeu."""

    led = "Led"

    def __init__(self): self.formes, self.rotors, self.points, self.panneau, self.pieces = [], [], {}, [], {}

    def _objet(self, bm, mat, cible=None, lisse=True):
        me = bpy.data.meshes.new("forme"); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        me.materials.append(materiau(mat)); ob = bpy.data.objects.new("forme", me); bpy.context.collection.objects.link(ob); projeter(me)
        if lisse:
            me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
            me.set_sharp_from_angle(angle=math.radians(40))
        (self.formes if cible is None else cible).append(ob); return ob

    def boite(self, mat, c, t, biseau=0.0006, seg=2, cible=None, rot=None):
        """c : centre (X, Y, Z) ; t : taille (X, Y, Z) dans le repère du jeu."""
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(t[0], t[2], t[1]), verts=bm.verts)
        b = min(biseau, min(t) * 0.45)
        if b > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=seg, profile=0.5, affect="EDGES")
        if rot: bmesh.ops.rotate(bm, matrix=rot, verts=bm.verts, cent=(0, 0, 0))
        bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return self._objet(bm, mat, cible)

    def cyl(self, mat, c, r, h, axe="z", seg=32, r2=None, biseau=0, cible=None):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
        if biseau: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6], offset=biseau, segments=2, affect="EDGES")
        # cylindre créé selon Z de Blender (= Y du jeu)
        if axe == "z": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts, cent=(0, 0, 0))
        if axe == "x": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=bm.verts, cent=(0, 0, 0))
        bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return self._objet(bm, mat, cible)

    def anneau(self, mat, c, r1, r2, h, axe="z", seg=48, cible=None):
        bm = bmesh.new(); tours = []
        for r, z in ((r1, -h / 2), (r2, -h / 2), (r2, h / 2), (r1, h / 2)):
            tours.append([bm.verts.new((r * math.cos(a * 2 * math.pi / seg), r * math.sin(a * 2 * math.pi / seg), z)) for a in range(seg)])
        for i in range(4):
            for a in range(seg): bm.faces.new((tours[i][a], tours[i][(a + 1) % seg], tours[(i + 1) % 4][(a + 1) % seg], tours[(i + 1) % 4][a]))
        if axe == "z": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts, cent=(0, 0, 0))
        if axe == "x": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=bm.verts, cent=(0, 0, 0))
        bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return self._objet(bm, mat, cible)

    def tuyau(self, mat, points, r):
        cu = bpy.data.curves.new("tuyau", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 2; cu.resolution_u = 6; cu.use_fill_caps = True
        s = cu.splines.new("BEZIER"); s.bezier_points.add(len(points) - 1)
        for b, p in zip(s.bezier_points, points): b.co = (p[0], p[2], p[1]); b.handle_left_type = b.handle_right_type = "AUTO"
        ob = self._convertir(cu, mat); q = [Vector((p[0], p[2], p[1])) for p in points]   # l'axe, relu avec les mêmes tangentes automatiques
        cu2 = bpy.data.curves.new("axe", "CURVE"); cu2.dimensions = "3D"; cu2.resolution_u = 14; s2 = cu2.splines.new("BEZIER"); s2.bezier_points.add(len(q) - 1)
        for b, p in zip(s2.bezier_points, q): b.co = p; b.handle_left_type = b.handle_right_type = "AUTO"
        o2 = bpy.data.objects.new("axe", cu2); bpy.context.collection.objects.link(o2); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o2.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        self._trace = ([v.co.copy() for v in me.vertices], r); bpy.data.objects.remove(o2); bpy.data.meshes.remove(me); return ob

    def tresse(self, mat, r, brins=6):
        """Gaine tressée sur le dernier tuyau tracé : des brins qui s'enroulent dans les deux sens."""
        pts, t = self._trace; rail = []
        for a, b in zip(pts, pts[1:]):
            n = max(2, int((b - a).length / 0.0022)); rail += [a.lerp(b, k / n) for k in range(n)]
        for sens in (-1, 1):
            for j in range(brins):
                ligne = []
                for i, p in enumerate(rail):
                    d = (rail[min(i + 1, len(rail) - 1)] - rail[max(i - 1, 0)]).normalized(); u = d.cross(Vector((0.13, 0.31, 0.94))).normalized(); v = d.cross(u); a = sens * i * 0.42 + j * 2 * math.pi / brins; ligne.append(p + (u * math.cos(a) + v * math.sin(a)) * r)
                cu = bpy.data.curves.new("brin", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 0.00042; cu.bevel_resolution = 0; s = cu.splines.new("POLY"); s.points.add(len(ligne) - 1)
                for q, p in zip(s.points, ligne): q.co = (*p, 1)
                self._convertir(cu, mat)

    def texte(self, mat, texte, c, taille, face="-z", relief=0.0002, police=None):
        cu = bpy.data.curves.new("texte", "FONT"); cu.body = texte; cu.size = taille; cu.extrude = relief; cu.align_x = "CENTER"; cu.align_y = "CENTER"; cu.resolution_u = 2
        cu.font = bpy.data.fonts.load(str(police or POLICE), check_existing=True)
        ob = self._convertir(cu, mat)
        r = {"-z": Matrix.Rotation(math.pi / 2, 4, "X"), "z": Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X"), "-y": Matrix.Rotation(math.pi, 4, "X"), "y": Matrix.Identity(4),
             "x": Matrix.Rotation(math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X"), "-x": Matrix.Rotation(-math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")}[face]
        ob.data.transform(Matrix.Translation((c[0], c[2], c[1])) @ r); return ob

    # ---------- Petits détails, communs à tous les composants ----------

    def maille(self, mat, c, t, pas=0.007, fil=0.0012, epaisseur=0.001, axe="x", rond=False):
        """Grille en nid d'abeille, vraiment percée. t : (largeur, hauteur) selon les deux axes de la face."""
        bm = bmesh.new(); r = pas / math.sqrt(3); l, h = t[0] / 2, t[1] / 2; cache = {}
        def som(x, y, z=0):
            k = (round(x, 6), round(y, 6), z)
            if k not in cache: cache[k] = bm.verts.new((x, y, z))
            return cache[k]
        for j in range(-int(h / (r * 1.5)) - 1, int(h / (r * 1.5)) + 2):
            for i in range(-int(l / pas) - 1, int(l / pas) + 2):
                x, y = (i + 0.5 * (j % 2)) * pas, j * r * 1.5
                if (x * x + y * y > (l - pas * 0.3) ** 2) if rond else (abs(x) > l - pas * 0.45 or abs(y) > h - r * 0.8): continue
                e = [(x + r * math.sin(a * math.pi / 3), y + r * math.cos(a * math.pi / 3)) for a in range(6)]; k = 1 - fil / pas
                d = [(x + (u - x) * k, y + (v - y) * k) for u, v in e]
                for a in range(6): b = (a + 1) % 6; bm.faces.new((som(*e[a]), som(*e[b]), som(*d[b]), som(*d[a])))
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=epaisseur)
        m = {"x": Matrix(((0, 0, 1), (1, 0, 0), (0, 1, 0))), "z": Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0))), "y": Matrix.Identity(3)}[axe]
        bmesh.ops.transform(bm, matrix=m.to_4x4(), verts=bm.verts); bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return self._objet(bm, mat, lisse=False)

    def _face(self, axe, sens):
        """Repère d'une face : (largeur, hauteur, sortie) vers le repère du jeu."""
        if axe == "x": return (lambda c, u, v, w: (c[0] + sens * w, c[1] + v, c[2] + u)), (lambda u, v, w: (w, v, u))
        if axe == "y": return (lambda c, u, v, w: (c[0] + u, c[1] + sens * w, c[2] + v)), (lambda u, v, w: (u, w, v))
        return (lambda c, u, v, w: (c[0] + u, c[1] + v, c[2] + sens * w)), (lambda u, v, w: (u, v, w))

    def vis(self, c, r=0.003, axe="z", sens=-1, mat="Acier"):
        pos, dim = self._face(axe, sens); self.cyl(mat, pos(c, 0, 0, r * 0.25), r, r * 0.5, axe, 20, biseau=r * 0.16)
        for a, b in ((1.15, 0.2), (0.2, 1.15)): self.boite("Puce", pos(c, 0, 0, r * 0.5), dim(r * a, r * b, r * 0.06), 0)

    def cadre(self, mat, c, l, h, bord, prof, axe="x", sens=-1):
        """Pourtour d'une prise : quatre côtés et un fond sombre, donc un vrai creux."""
        pos, dim = self._face(axe, sens)
        for s in (-1, 1): self.boite(mat, pos(c, s * (l - bord) / 2, 0, prof / 2), dim(bord, h, prof), bord * 0.25, 1); self.boite(mat, pos(c, 0, s * (h - bord) / 2, prof / 2), dim(l, bord, prof), bord * 0.25, 1)
        self.boite("Puce", pos(c, 0, 0, 0.0003), dim(l - bord, h - bord, 0.0006), 0)

    def prise(self, c, genre, axe="x", sens=-1):
        pos, dim = self._face(axe, sens); p = 0.007
        if genre in ("usb", "usb3"):
            self.cadre("Alu", c, 0.0145, 0.0066, 0.0007, p, axe, sens); self.boite("Bleu" if genre == "usb3" else "Puce", pos(c, 0, 0.0011, p * 0.5), dim(0.0112, 0.0019, p * 0.95), 0.0002, 1)
            for i in range(4): self.boite("Or", pos(c, -0.0039 + i * 0.0026, 0.0001, p * 0.5), dim(0.0013, 0.0003, p * 0.8), 0)
        elif genre == "usbc": self.cadre("Alu", c, 0.0096, 0.004, 0.0007, p, axe, sens); self.boite("Puce", pos(c, 0, 0, p * 0.45), dim(0.0062, 0.0009, p * 0.9), 0.0002)
        elif genre == "reseau":
            self.cadre("Alu", c, 0.0165, 0.0138, 0.0012, p, axe, sens); self.boite("Noir", pos(c, 0, 0.0046, p * 0.5), dim(0.0142, 0.0026, p * 0.98), 0.0002)
            for i in range(8): self.boite("Or", pos(c, -0.0043 + i * 0.00123, -0.0040, p * 0.45), dim(0.0005, 0.0016, p * 0.8), 0)
            for s, m in ((-1, "LedAmbre"), (1, "Vert")): self.boite(m, pos(c, s * 0.0055, 0.0046, p), dim(0.0028, 0.0016, 0.0005), 0.0002)
        elif genre == "video": self.cadre("Alu", c, 0.0165, 0.0062, 0.0009, p, axe, sens); self.boite("Puce", pos(c, 0, 0.0004, p * 0.45), dim(0.0122, 0.0013, p * 0.9), 0.0002)
        elif genre == "ecran":
            self.boite("Alu", pos(c, 0, 0, 0.001), dim(0.031, 0.0125, 0.002), 0.0015); self.boite("Bleu", pos(c, 0, 0, 0.003), dim(0.017, 0.0088, 0.005), 0.002, 3)
            for j in range(3):
                for i in range(5): self.boite("Puce", pos(c, -0.0056 + i * 0.0028, -0.0024 + j * 0.0024, 0.0056), dim(0.001, 0.001, 0.0003), 0)
            for t in (-1, 1): self.cyl("Acier", pos(c, t * 0.0125, 0, 0.0035), 0.0022, 0.005, axe, 6)

    def jack(self, c, couleur, axe="x", sens=-1):
        pos, _ = self._face(axe, sens); self.anneau(couleur, pos(c, 0, 0, 0.003), 0.0021, 0.0042, 0.006, axe, 24); self.anneau("Alu", pos(c, 0, 0, 0.0061), 0.0019, 0.0026, 0.0006, axe, 20); self.cyl("Puce", pos(c, 0, 0, 0.001), 0.0022, 0.002, axe, 16)

    def code_barres(self, c, l, h, axe="z", sens=-1, graine=1):
        import random; g = random.Random(graine); pos, dim = self._face(axe, sens); x = -l / 2
        while x < l / 2 - 0.0005: e = g.choice((0.0003, 0.0005, 0.0008)); self.boite("Puce", pos(c, x + e / 2, 0, 0), dim(e, h, 0.00015), 0); x += e + g.choice((0.0004, 0.0006, 0.0009))

    def lignes(self, mat, c, l, n, pas, axe="z", sens=-1, h=0.0006, graine=2):
        """Petits caractères illisibles à cette taille : des traits de longueurs différentes."""
        import random; g = random.Random(graine); pos, dim = self._face(axe, sens)
        for i in range(n): k = g.uniform(0.55, 1) * l; self.boite(mat, pos(c, (k - l) / 2, -i * pas, 0), dim(k, h, 0.00012), 0)

    def puce(self, c, l, h, e=0.0014, pattes=0, marque=True):
        """Circuit intégré : corps, repère du premier contact, pattes, gravure."""
        self.boite("Puce", (c[0], c[1], c[2] - e / 2), (l, h, e), min(l, h) * 0.04, 1); self.cyl("Gris", (c[0] - l * 0.38, c[1] + h * 0.36, c[2] - e), min(l, h) * 0.05, 0.0001, "z", 10)
        if marque: self.lignes("Gris", (c[0] + l * 0.02, c[1] + h * 0.1, c[2] - e - 0.0001), l * 0.6, 3, h * 0.16, h=h * 0.05, graine=int(l * 1e5 + h * 1e4))
        for i in range(pattes):
            for s in (-1, 1): self.boite("Alu", (c[0] - l / 2 + l * (i + 0.5) / pattes, c[1] + s * (h / 2 + 0.0005), c[2] - e * 0.2), (l / pattes * 0.45, 0.0012, 0.0004), 0)

    def broches(self, c, colonnes, rangs, pas=0.00254, corps="Puce", muret=True):
        """Connecteur à broches dorées, comme ceux de la façade ou des ventilateurs."""
        l, h = colonnes * pas, rangs * pas; self.boite(corps, (c[0], c[1], c[2] - 0.0012), (l, h, 0.0024), 0.0002, 1)
        for i in range(colonnes):
            for j in range(rangs): self.boite("Or", (c[0] - l / 2 + (i + 0.5) * pas, c[1] - h / 2 + (j + 0.5) * pas, c[2] - 0.0045), (0.00065, 0.00065, 0.006), 0)
        if muret: self.boite(corps, (c[0], c[1] + h / 2 + 0.0004, c[2] - 0.0035), (l * 0.6, 0.0008, 0.007), 0)

    def facettes(self, mat, c, l, h, nl, nh, relief, graine=1, trou=None):
        """Panneau taillé comme une pierre, tourné vers +X. l selon Z, h selon Y."""
        import random; g = random.Random(graine); bm = bmesh.new(); v = {}
        for i in range(nl + 1):
            for j in range(nh + 1):
                bord = i in (0, nl) or j in (0, nh); u, w = (i / nl - 0.5) * l, (j / nh - 0.5) * h
                if not bord: u += g.uniform(-0.3, 0.3) * l / nl; w += g.uniform(-0.3, 0.3) * h / nh
                v[i, j] = bm.verts.new((c[0] + (0 if bord else g.uniform(0.25, 1) * relief), c[2] + u, c[1] + w))
        for i in range(nl):
            for j in range(nh):
                q = [v[i, j], v[i + 1, j], v[i + 1, j + 1], v[i, j + 1]]
                for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3])): bm.faces.new(t)
        bords = [e for e in bm.edges if e.is_boundary]; neuf = bmesh.ops.extrude_edge_only(bm, edges=bords)["geom"]
        bmesh.ops.translate(bm, vec=(-0.004, 0, 0), verts=[x for x in neuf if isinstance(x, bmesh.types.BMVert)]); return self._objet(bm, mat, lisse=False)

    def decoupe(self, mat, points, axe, a, b):
        """Plaque découpée selon un contour. « x » : points (z, y), entre deux x. « z » : points (x, y), entre deux z."""
        bm = bmesh.new(); pos = (lambda p, e: (e, p[0], p[1])) if axe == "x" else (lambda p, e: (p[0], e, p[1])); n = len(points)
        s = [[bm.verts.new(pos(p, e)) for p in points] for e in (a, b)]
        for t in tessellate_polygon([[(p[0], p[1], 0) for p in points]]): bm.faces.new([s[0][i] for i in t]); bm.faces.new([s[1][i] for i in t[::-1]])
        for i in range(n): j = (i + 1) % n; bm.faces.new((s[0][i], s[1][i], s[1][j], s[0][j]))
        self._objet(bm, mat, lisse=False)

    def montagnes(self, mat, u0, u1, bas, base, haut, axe, a, b, graine, neige=None, n=9):
        """Crête de montagnes, avec de la neige sur les sommets."""
        import random; g = random.Random(graine); cols = [u0 + (u1 - u0) * i / (n - 1) for i in range(n)]
        ligne = [(u, base + (haut - base) * (g.uniform(0.55, 1) if i % 2 else g.uniform(0.0, 0.35))) for i, u in enumerate(cols)]
        self.decoupe(mat, [(u0, bas)] + ligne + [(u1, bas)], axe, a, b)
        if not neige: return
        d = (b - a) * (0.3 if axe == "x" else -0.3)   # posée devant : +X en façade, -Z sur une tranche
        for i in range(1, n - 1, 2):
            p, q, r = ligne[i - 1], ligne[i], ligne[i + 1]; k = 0.36; m1 = (q[0] + (p[0] - q[0]) * k, q[1] + (p[1] - q[1]) * k); m2 = (q[0] + (r[0] - q[0]) * k, q[1] + (r[1] - q[1]) * k); h = (q[1] - min(p[1], r[1])) * 0.14
            self.decoupe(neige, [m1, q, m2, (m2[0] * 0.66 + m1[0] * 0.34, m2[1] - h * 0.2), (q[0], min(m1[1], m2[1]) - h), (m2[0] * 0.34 + m1[0] * 0.66, m1[1] + h * 0.5)], axe, a + d, b + d)

    def aurore(self, u0, u1, y, ampleur, haut, axe, e, mats=("LedVerte", "LedCyan", "LedViolette"), n=46, rideaux=1.0):
        """Voiles d'aurore boréale : de fins rideaux de lumière qui ondulent."""
        for k, mat in enumerate(mats):
            for i in range(n):
                t = i / (n - 1); u = u0 + (u1 - u0) * t; c = y + ampleur * math.sin(t * 5.2 + k * 0.9) + k * haut * 0.52; h = haut * (0.42 + 0.58 * abs(math.sin(t * 9.1 + k * 1.7))) * (0.35 + 0.65 * math.sin(math.pi * t))
                l = (u1 - u0) / n * 0.5 * rideaux; self.boite(mat, (e, c + h / 2, u) if axe == "x" else (u, c + h / 2, e), (0.0008, h, l) if axe == "x" else (l, h, 0.0008), 0)

    def _convertir(self, courbe, mat):
        ob = bpy.data.objects.new("c", courbe); bpy.context.collection.objects.link(ob); bpy.context.view_layer.update()
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(ob)
        me.materials.clear(); me.materials.append(materiau(mat)); me.polygons.foreach_set("material_index", [0] * len(me.polygons))
        ob = bpy.data.objects.new("forme", me); bpy.context.collection.objects.link(ob); self.formes.append(ob); return ob

    def ventilateur(self, c, taille, axe="z", sens=-1, pales=9, led=False, cadre="Noir", pale="Gris", epaisseur=0.022, carre=True):
        """Ventilateur dont le souffle suit l'axe ; « sens » : côté visible du moyeu."""
        r = taille / 2; ri = r * 0.93
        def pos(u, v, w): return (c[0] + u, c[1] + v, c[2] + w) if axe == "z" else (c[0] + u, c[1] + w, c[2] + v) if axe == "y" else (c[0] + w, c[1] + v, c[2] + u)
        def dim(u, v, w): return (u, v, w) if axe == "z" else (u, w, v) if axe == "y" else (w, v, u)
        if carre:
            self.anneau(cadre, c, ri, r * 1.0, epaisseur, axe)
            # brides : le cadre est carré, percé en rond, aux quatre coins arrondis
            for face in (-1, 1): self.bride(cadre, pos(0, 0, face * epaisseur * 0.42), ri, r, epaisseur * 0.14, axe)
            for su in (-1, 1):
                for sv in (-1, 1):
                    self.boite(cadre, pos(su * r * 0.87, sv * r * 0.87, 0), dim(r * 0.20, r * 0.20, epaisseur * 0.8), r * 0.05)
                    self.boite("Caoutchouc", pos(su * r * 0.87, sv * r * 0.87, sens * epaisseur * 0.5), dim(r * 0.20, r * 0.20, 0.001), r * 0.05); self.vis(pos(su * r * 0.88, sv * r * 0.88, sens * epaisseur * 0.52), r * 0.055, axe, sens)
            for a in range(3):
                an = a * 2 * math.pi / 3 + 0.5; self.boite(cadre, pos(math.cos(an) * r * 0.62, math.sin(an) * r * 0.62, -sens * epaisseur * 0.4), dim(r * 0.05, r * 0.05, 0.002), 0)
        else: self.anneau(cadre, c, ri, r, epaisseur, axe)
        if led: self.anneau(self.led, pos(0, 0, sens * epaisseur * 0.5), ri * 0.985, r * 1.0, 0.0014, axe)
        formes = []
        bm = bmesh.new(); rm = ri * 0.3; n = 8
        for p in range(pales):
            a0 = p * 2 * math.pi / pales; g = []
            for i in range(n + 1):
                t = i / n; rr = rm * 0.9 + (ri * 0.96 - rm * 0.9) * t; tour = a0 + 0.55 * t; larg = (0.62 - 0.12 * t) * 2 * math.pi / pales * 0.62; ligne = []
                for j in range(5):
                    s = j / 4 - 0.5; an = tour + s * larg * 1.5; w = sens * (s * epaisseur * 0.62 + 0.0012 * math.cos(s * math.pi))
                    ligne.append(bm.verts.new((rr * math.cos(an), rr * math.sin(an), w)))
                g.append(ligne)
            for i in range(n):
                for j in range(4): bm.faces.new((g[i][j], g[i][j + 1], g[i + 1][j + 1], g[i + 1][j]))
        ret = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0008)
        m = {"z": Matrix.Rotation(math.pi / 2, 3, "X") , "y": Matrix.Identity(3), "x": Matrix.Rotation(math.pi / 2, 3, "Y")}[axe]
        if axe == "z": m = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))   # (u, v, w) -> X, Z du jeu, Y du jeu
        if axe == "x": m = Matrix(((0, 0, 1), (1, 0, 0), (0, 1, 0)))
        bmesh.ops.transform(bm, matrix=m.to_4x4(), verts=bm.verts)
        self._objet(bm, pale, formes)
        self.cyl(pale, (0, 0, 0), rm, epaisseur * 0.8, axe, 32, biseau=0.001, cible=formes)
        if taille > 0.06:
            self.anneau(pale, (0, 0, 0), ri * 0.955, ri * 0.978, epaisseur * 0.34, axe, 56, cible=formes)          # anneau au bout des pales
            w = sens * epaisseur * 0.4; o = (0, 0, w) if axe == "z" else (0, w, 0) if axe == "y" else (w, 0, 0)
            self.anneau("Puce", o, rm * 0.70, rm * 0.76, 0.0005, axe, 32, cible=formes); self.anneau("Alu", o, rm * 0.90, rm * 0.96, 0.0006, axe, 36, cible=formes)
        d = sens * epaisseur * 0.41
        self.cyl("Alu", (0, 0, d) if axe == "z" else (0, d, 0) if axe == "y" else (d, 0, 0), rm * 0.66, 0.0006, axe, 32, cible=formes)
        d += sens * 0.0004; self.cyl("Noir", (0, 0, d) if axe == "z" else (0, d, 0) if axe == "y" else (d, 0, 0), rm * 0.4, 0.0004, axe, 24, cible=formes)
        self.rotors.append((c, axe, formes))

    def bride(self, mat, c, r1, demi, h, axe="z", seg=64):
        """Plaque carrée aux coins arrondis, percée d'un cercle : la face d'un ventilateur."""
        bm = bmesh.new(); k = demi * 0.80; rc = demi - k; tours = []
        def bord(t):
            u, v = math.cos(t), math.sin(t); e = demi / max(abs(u), abs(v)); x, y = u * e, v * e
            if abs(x) > k and abs(y) > k:   # coin : intersection du rayon et de l'arrondi
                cx, cy = math.copysign(k, x), math.copysign(k, y); b = u * cx + v * cy; e = b + math.sqrt(max(0, b * b - (cx * cx + cy * cy - rc * rc))); x, y = u * e, v * e
            return x, y
        for w in (-h / 2, h / 2):
            tours.append([bm.verts.new((r1 * math.cos(a * 2 * math.pi / seg), r1 * math.sin(a * 2 * math.pi / seg), w)) for a in range(seg)]); tours.append([bm.verts.new((*bord(a * 2 * math.pi / seg), w)) for a in range(seg)])
        for a in range(seg):
            b = (a + 1) % seg
            for i, j in ((0, 1), (1, 3), (3, 2), (2, 0)): bm.faces.new((tours[i][a], tours[i][b], tours[j][b], tours[j][a]))
        if axe == "z": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts, cent=(0, 0, 0))
        if axe == "x": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=bm.verts, cent=(0, 0, 0))
        bmesh.ops.translate(bm, vec=(c[0], c[2], c[1]), verts=bm.verts); return self._objet(bm, mat)

    def condensateurs(self, points):
        for x, y in points: self.cyl("Alu", (x, y, -0.0058), 0.003, 0.0085, "z", 14, biseau=0.0004); self.cyl("Noir", (x, y, -0.0021), 0.0032, 0.0012, "z", 14); self.boite("Puce", (x, y + 0.0016, -0.01008), (0.0044, 0.0014, 0.0001), 0)


# ---------- Les composants ----------

VITRES = {}   # décor de vitre, dessiné avec la façade (palyex.py)
FACADES = {}   # façades dessinées dans d'autres scripts (mini.py)


def boitier(m, lx, hy, corps="NoirMetal", cadre="Noir", board=0.305, facade="grille", vitre=True, ventilos=3, eclaire=True, pale="Gris", led="Led", fin="Alu"):
    m.led = led; av = 0.042 if board > 0.25 else 0.034; z0, z1 = 0.105, -0.11; pz = z0 - z1; mz = (z0 + z1) / 2; t = 0.003; grand = board > 0.25
    interieur = "Tole" if facade == "ancien" else corps; nu = facade == "squelette"; ouvert = facade == "aquarium"
    m.boite(interieur, (lx / 2, hy / 2, z0 - t / 2), (lx, hy, t))
    if nu:
        # châssis à l'air libre : profilés d'aluminium anodisé, équerres d'angle, plancher ajouré
        e = 0.016; xm = lx + av - e / 2
        for y in (e / 2, hy - e / 2):
            for z in (z0 - e / 2, z1 + e / 2):
                m.boite(cadre, ((lx + av) / 2, y, z), (lx + av, e, e), 0.0022, 3); [m.boite("Puce", ((lx + av) / 2, y + a * e * 0.505, z), (lx + av - 0.05, 0.0006, 0.004), 0) for a in (-1, 1)]
            for x in (e / 2, xm): m.boite(cadre, (x, y, mz), (e, e, pz - e), 0.0022, 3)
        for x in (e / 2, xm):
            for z in (z0 - e / 2, z1 + e / 2):
                m.boite(cadre, (x, hy / 2, z), (e, hy - e, e), 0.0022, 3)
                for y in (e, hy - e): m.cyl(fin, (x, y, z), 0.0135, e * 1.12, "z", 6, biseau=0.0012); m.vis((x, y, z - e * 0.56), 0.0042)
        for i in range(9): m.boite(corps, (0.03 + i * 0.045, 0.004, mz), (0.02, 0.004, pz - 0.02), 0.001)
        for i in range(2): m.tuyau(fin, [(0.06, hy - 0.008, mz - 0.03 + i * 0.06), (lx * 0.35, hy + 0.0, mz - 0.03 + i * 0.06), (lx + av - 0.02, hy - 0.008, mz - 0.03 + i * 0.06)], 0.003)
    else: m.boite(corps, (lx / 2, t / 2, mz), (lx, t, pz)); m.boite(corps, (lx / 2, hy - t / 2, mz), (lx, t, pz))
    if facade not in ("ancien", "squelette"):
        # dessus : filtre magnétique ajouré dans son cadre ; joints creux entre les tôles
        m.boite("Puce", (lx * 0.52, hy + 0.0002, mz), (lx * 0.72, 0.0006, pz * 0.72), 0.0002); m.maille("Noir" if cadre not in ("Blanc", "Givre") else "Blanc", (lx * 0.52, hy + 0.0014, mz), (lx * 0.7, pz * 0.68), 0.0125, 0.0026, 0.0012, "y")
        for a in (-1, 1): m.boite(cadre, (lx * 0.52, hy + 0.0012, mz + a * pz * 0.352), (lx * 0.73, 0.0024, 0.005), 0.0008); m.boite(cadre, (lx * 0.52 + a * lx * 0.36, hy + 0.0012, mz), (0.005, 0.0024, pz * 0.71), 0.0008)
        for y in (0.0, hy): m.boite("Puce", (lx - 0.0006, y, mz), (0.0012, 0.0004, pz), 0)
    m.boite(interieur, (t / 2, 0.052, mz), (t, 0.104, pz)); m.boite(interieur, (t / 2, hy - 0.009, mz), (t, 0.018, pz)); m.boite(interieur, (t / 2, hy / 2, z1 + 0.008), (t, hy, 0.016)); m.boite(interieur, (t / 2, hy / 2, z0 - 0.008), (t, hy, 0.016))
    yb = hy - board - 0.018
    for i in range(7 if grand else 4): m.boite("Acier", (t / 2, yb + 0.012 + i * 0.0203, -0.02), (0.0014, 0.0165, 0.12), 0.0002)
    m.boite(interieur, (t / 2, yb + board * 0.5, -0.09), (t, board * 0.92, 0.02))
    va = 0.12 if grand else 0.092; vy = hy - (0.085 if grand else 0.075); m.maille(interieur, (0.0012, vy, -0.035), (va, va), 0.0075, 0.0016, 0.0012, "x", True); m.anneau(interieur, (0.0015, vy, -0.035), va / 2 - 0.004, va / 2 + 0.002, 0.003, "x", 64)
    for su in (-1, 1):
        for sv in (-1, 1): m.vis((-0.0002, vy + su * va * 0.44, -0.035 + sv * va * 0.44), 0.0032, "x", -1)
    # fixation des cartes : vis à main moletées ; vis du panneau ; vis de l'alimentation
    for i in range(7 if grand else 4): m.vis((0.004, yb + 0.012 + i * 0.0203, -0.088), 0.0028, "x", 1)
    for y in (0.05, hy - 0.05): m.cyl(fin if facade != "ancien" else "Acier", (-0.004, y, z1 + 0.009), 0.0055, 0.008, "x", 20, biseau=0.0008); m.anneau("Noir", (-0.004, y, z1 + 0.009), 0.0054, 0.006, 0.003, "x", 20)
    if ouvert:
        # deux faces vitrées sans montant : les ventilateurs passent sur le côté et au plancher
        L = lx + av
        for y in (0.007, hy - 0.007): m.boite(cadre, (lx + av / 2, y, mz), (av, 0.014, pz), 0.003, 3)
        m.boite(interieur, (lx + av / 2, hy / 2, z0 - t / 2), (av, hy, t)); m.boite(cadre, (L - 0.004, hy / 2, z0 - 0.004), (0.008, hy, 0.008), 0.002)
        m.boite("Verre", (L - 0.002, hy / 2, mz - 0.004), (0.0035, hy - 0.026, pz - 0.006), 0.0008); m.boite(m.led, (L - 0.006, 0.0148, mz), (0.002, 0.0012, pz - 0.02), 0.0003); m.boite(m.led, (lx / 2 + 0.02, 0.0148, z1 + 0.008), (lx * 0.94, 0.0012, 0.002), 0.0003)
        for i in range(3): m.ventilateur((lx - 0.022, 0.078 + i * (hy - 0.156) / 2, z0 - t - 0.0125), 0.118, "z", -1, led=eclaire, cadre="Blanc" if cadre == "Blanc" else "Noir", pale=pale)
        for i in range(2): m.ventilateur((0.26 + i * 0.124, 0.0155, mz), 0.118, "y", 1, led=eclaire, cadre="Blanc" if cadre == "Blanc" else "Noir", pale=pale)
    for y, z in ((0.012, -0.047), (0.012, 0.085), (0.088, 0.085), (0.088, -0.047)): m.vis((-0.0002, y, z), 0.0032, "x", -1)
    # nervures embouties de la tôle, œillets d'attache-câbles, filtre à poussière du dessous
    for i in range(3 if grand else 2): m.boite(interieur, (lx * 0.42, 0.02 + (hy - 0.05) * (i + 0.5) / (3 if grand else 2), z0 - t - 0.0002), (lx * 0.5, 0.006, 0.0012), 0.0005)
    for i in range(5): m.boite(interieur, (0.312, 0.13 + i * 0.05, z0 - t - 0.002), (0.012, 0.004, 0.003), 0.0008)
    # fond équipé : passe-câbles en caoutchouc fendu, bandes auto-agrippantes, découpe derrière le processeur, évents, plaque gravée
    zf = z0 - t; bx = 0.244 + 0.012; libre = lx - bx
    if libre > 0.07:
        gx = bx + min(0.026, libre * 0.24)
        for i in range(4 if grand else 3):
            y = yb + board * (0.14 + i * (0.24 if grand else 0.34)); m.boite("Noir", (gx, y, zf - 0.0010), (0.027, 0.047, 0.0026), 0.0050, 4); m.boite("Caoutchouc", (gx, y, zf - 0.0022), (0.021, 0.041, 0.0014), 0.0004, 3); m.boite("Puce", (gx, y, zf - 0.0030), (0.0010, 0.034, 0.0004), 0)
            for k in range(6): m.boite("Puce", (gx, y - 0.0145 + k * 0.0058, zf - 0.0030), (0.015, 0.0007, 0.0004), 0)
        hx = lx - 0.033
        if grand: m.boite("Puce", (hx, yb + board * 0.30, zf - 0.0001), (0.040, 0.115, 0.0006), 0.0004); m.maille(interieur, (hx, yb + board * 0.30, zf - 0.0008), (0.040, 0.115), 0.0078, 0.0017, 0.0012, "z")
        for i in range(2): m.boite("Puce", (hx, yb + board * (0.62 + i * 0.16), zf - 0.0012), (0.030, 0.0115, 0.0018), 0.0004); m.boite("Gris", (hx + 0.009, yb + board * (0.62 + i * 0.16), zf - 0.0024), (0.0075, 0.0085, 0.0008), 0.0002)
        m.texte("Gris" if corps not in ("Blanc", "Beige") else "Puce", "KOLM", (hx, yb + board * 0.93, zf - 0.0004), 0.0105, relief=0.0002)
    for x in (0.02, 0.135, 0.236):
        for y in (yb + 0.012, yb + board - 0.012): m.cyl("Or", (x, y, zf - 0.0030), 0.0026, 0.0060, "z", 6)                      # entretoises
    # plancher : rails anti-vibration de l'alimentation, plots, vis des pieds ; charnières et butées du panneau
    for z in (-0.045, 0.085): m.boite("Caoutchouc", (0.084, t + 0.0010, z), (0.128, 0.0020, 0.006), 0.0008)
    if not nu:
        for y in (hy * 0.22, hy * 0.78): m.boite("Alu", (0.0052, y, z1 + 0.0035), (0.0045, 0.018, 0.005), 0.0006)
        for x in (0.05, lx - 0.05):
            for z in (z1 + 0.028, z0 - 0.028): m.vis((x, t + 0.0001, z), 0.0030, "y", 1)
    m.maille("Noir", (0.082, -0.001, 0.02), (0.13, 0.13), 0.005, 0.0012, 0.001, "y"); m.boite("Noir", (0.158, -0.0015, 0.02), (0.012, 0.003, 0.05), 0.001)
    m.ventilateur((0.016, vy, -0.035), va, "x", 1, led=eclaire, pale=pale, cadre="Noir" if facade != "ancien" else "Gris", pales=9 if facade != "ancien" else 7)
    xf = lx + av * 0.985
    if facade == "ancien":
        # tour de bureau des années 2000 : baies, lecteur, boutons, plastique jauni
        m.boite(corps, (lx + av * 0.55, hy / 2, mz), (av * 0.9, hy, pz), 0.009, 3)
        for i in range(2): m.boite("BeigeFonce", (xf, hy - 0.045 - i * 0.045, mz), (0.003, 0.04, 0.15), 0.001); m.boite(corps, (xf + 0.0012, hy - 0.045 - i * 0.045, mz), (0.003, 0.036, 0.146), 0.001)
        m.boite("BeigeFonce", (xf + 0.003, hy - 0.052, mz), (0.001, 0.0025, 0.13), 0.0002); m.boite("Puce", (xf + 0.003, hy - 0.056, mz - 0.055), (0.0014, 0.004, 0.012), 0.0004)
        m.boite("Gris", (xf, hy - 0.128, mz + 0.01), (0.003, 0.022, 0.1), 0.001); m.boite("Puce", (xf + 0.0016, hy - 0.128, mz + 0.01), (0.001, 0.003, 0.09), 0)
        for i in range(9): m.boite("BeigeFonce", (xf + 0.0004, 0.03 + i * 0.009, mz), (0.002, 0.003, 0.11), 0.0005, 1)
        m.cyl("BeigeFonce", (xf, hy - 0.175, mz + 0.02), 0.012, 0.005, "x", 32, biseau=0.0015); m.cyl("Gris", (xf, hy - 0.175, mz - 0.02), 0.005, 0.004, "x", 20)
        for i, c in enumerate(("LedAmbre", "Puce")): m.boite(c, (xf + 0.001, hy - 0.196, mz + 0.006 - i * 0.012), (0.002, 0.0025, 0.006), 0.0004)
        m.boite("Alu", (xf + 0.0002, 0.125, mz - 0.05), (0.002, 0.018, 0.018), 0.001)
    elif not ouvert and not nu:
        m.boite(cadre, (lx + av * 0.62, hy / 2, mz), (av * 0.72, hy, pz), 0.006, 3)
        n = ventilos; d = min(0.12, (hy - 0.04) / n * 0.97); pas = (hy - 0.05) / n
        for i in range(n): m.ventilateur((lx - 0.012, 0.03 + pas * (i + 0.5), mz), d, "x", -1, led=eclaire, cadre="Noir" if cadre != "Blanc" else "Blanc", pale=pale)
        if facade == "grille":
            m.maille("NoirMetal" if cadre == "Noir" else "Blanc", (xf + 0.0005, hy / 2, mz), (pz * 0.88, hy - 0.035), 0.0085, 0.0021, 0.0014, "x")
            for s in (-1, 1): m.boite(fin, (xf + 0.0012, hy / 2, mz + s * pz * 0.445), (0.0022, hy - 0.03, 0.0016), 0.0005)
            m.boite("Noir" if cadre == "Noir" else "Gris", (xf + 0.0012, 0.026, mz), (0.002, 0.012, 0.05), 0.0008); m.texte("Alu", "VIREO", (xf + 0.0024, 0.026, mz), 0.0085, "x", 0.0002)
        elif facade == "lames":
            f = 11
            for i in range(f): m.boite("Bronze" if fin == "Or" else "Alu", (xf + 0.002, hy / 2, z1 + 0.018 + (pz - 0.036) * i / (f - 1)), (0.010, hy - 0.03, 0.005), 0.0016)
        elif facade == "bois":
            # lattes de bois massif sur un fond de tissu acoustique, tirette de cuir et liseré de laiton
            m.boite("Tissu", (xf, hy / 2, mz), (0.002, hy - 0.024, pz - 0.02), 0.0008); f = 8
            for i in range(f): m.boite(fin, (xf + 0.006, hy / 2, z1 + 0.024 + (pz - 0.048) * i / (f - 1)), (0.012, hy - 0.028, 0.0155), 0.0035, 3)
            for y in (0.011, hy - 0.011): m.boite("Or", (xf + 0.004, y, mz), (0.010, 0.0035, pz - 0.02), 0.0008)
            m.boite("Cuir", (lx + av * 0.9, hy + 0.003, mz), (0.034, 0.003, 0.026), 0.0012); m.boite("Cuir", (xf + 0.0135, hy - 0.014, mz), (0.003, 0.038, 0.026), 0.0012); m.cyl("Or", (xf + 0.0155, hy - 0.024, mz), 0.0042, 0.002, "x", 24, biseau=0.0005)
            m.boite(fin, (lx * 0.52, hy + 0.0016, z1 + 0.012), (lx * 0.94, 0.005, 0.014), 0.002, 3); m.boite(fin, (lx * 0.52, hy + 0.0016, z0 - 0.012), (lx * 0.94, 0.005, 0.014), 0.002, 3)
        elif facade == "poignee":
            # boîtier de voyage : poignée tubulaire, coins renforcés, sangle
            m.maille("NoirMetal", (xf + 0.0005, hy / 2, mz), (pz * 0.8, hy - 0.06), 0.011, 0.0026, 0.0014, "x")
            for a in (-1, 1): m.boite(fin, (xf + 0.002, hy / 2, mz), (0.004, hy * 0.92, 0.012), 0.0012, rot=Matrix.Rotation(a * math.atan2(pz * 0.8, hy * 0.9), 3, "X"))
            m.boite(cadre, (xf + 0.004, hy / 2, mz), (0.004, 0.034, 0.074), 0.002, 3); m.texte(fin, "KOLM", (xf + 0.0062, hy / 2, mz), 0.017, "x", 0.0003)
            m.tuyau("Alu", [(0.05, hy - 0.001, mz), (0.062, hy + 0.04, mz), (lx * 0.52, hy + 0.05, mz), (lx - 0.012, hy + 0.04, mz), (lx, hy - 0.001, mz)], 0.0072); m.cyl("Caoutchouc", (lx * 0.52, hy + 0.05, mz), 0.0115, 0.13, "x", 24, biseau=0.002)
            for x in (0.013, lx + av - 0.013):
                for y in (0.013, hy - 0.013):
                    for z in (z0 - 0.012, z1 + 0.012): m.boite(fin, (x, y, z), (0.032, 0.032, 0.030), 0.007, 3)
        elif facade == "miroir":
            # miroir infini : des cadres lumineux qui s'enfoncent derrière une glace sans tain
            m.boite("Laque", (xf - 0.002, hy / 2, mz), (0.003, hy - 0.02, pz - 0.014), 0.001)
            for i in range(9):
                k = 0.90 * 0.86 ** i; h1, l1 = hy * k, pz * k * 0.95; x = xf + 0.0052 - i * 0.0005; e = 0.0026 * 0.88 ** i
                for a in (-1, 1): m.boite(m.led, (x, hy / 2 + a * h1 / 2, mz), (0.0012, e, l1 + e), 0.0002); m.boite(m.led, (x, hy / 2, mz + a * l1 / 2), (0.0012, h1, e), 0.0002)
            m.boite("Verre", (xf + 0.009, hy / 2, mz), (0.003, hy - 0.012, pz - 0.006), 0.001); [m.boite("Laque", (xf + 0.0075, hy / 2 + a * (hy / 2 - 0.007), mz), (0.007, 0.010, pz - 0.004), 0.0012) for a in (-1, 1)]; [m.boite("Laque", (xf + 0.0075, hy / 2, mz + a * (pz / 2 - 0.006)), (0.007, hy - 0.006, 0.009), 0.0012) for a in (-1, 1)]
        elif facade == "facettes":
            # façade taillée en facettes, fendue par deux éclairs de lumière
            m.facettes(fin, (xf - 0.001, hy / 2, mz), pz - 0.008, hy - 0.008, 5, 9, 0.024, 11)
            for a, y in ((1, 0.62), (-1, 0.36)):
                for k in range(2): m.boite(m.led, (xf + 0.0205, hy * y + k * 0.014, mz), (0.004, 0.0026 + 0.002 * (k == 0), pz * 0.93), 0.0006, rot=Matrix.Rotation(a * 0.42, 3, "X"))
            for a in (-1, 1): m.boite(fin, (lx * 0.5, hy - 0.006, z0 - 0.004 if a > 0 else z1 + 0.004), (lx * 0.98, 0.02, 0.01), 0.004, 1)
        elif facade == "serveur":
            # façade de serveur : huit tiroirs de disques, poignées, serrure, écran d'état
            f = 8; hb = (hy - 0.085) / f
            for i in range(f):
                y = 0.022 + hb * (i + 0.5); m.boite("Acier", (xf + 0.002, y, mz), (0.006, hb - 0.004, pz - 0.045), 0.0012); m.boite("Puce", (xf + 0.0052, y, mz - 0.022), (0.0008, hb * 0.5, pz * 0.5), 0)
                m.maille("Tole", (xf + 0.0058, y, mz - 0.022), (pz * 0.5, hb * 0.5), 0.006, 0.0014, 0.0008, "x"); m.boite(fin, (xf + 0.007, y, mz + 0.056), (0.006, hb * 0.52, 0.034), 0.002, 3); m.boite("Puce", (xf + 0.0102, y, mz + 0.046), (0.0006, hb * 0.24, 0.008), 0)
                for k, c in enumerate(("LedVerte", m.led)): m.boite(c, (xf + 0.0055, y + 0.006 - k * 0.012, mz + 0.0815), (0.001, 0.003, 0.003), 0.0004)
            m.boite("Puce", (xf + 0.002, hy - 0.034, mz - 0.03), (0.004, 0.034, 0.09), 0.0016); m.texte("LedVerte", "EN LIGNE", (xf + 0.0042, hy - 0.029, mz - 0.03), 0.0095, "x", 0.0002); m.texte("Etiquette", "KOLM  BAIE 8", (xf + 0.0042, hy - 0.042, mz - 0.03), 0.006, "x", 0.0002)
            m.cyl("Acier", (xf + 0.003, hy - 0.034, mz + 0.04), 0.009, 0.006, "x", 32, biseau=0.001); m.boite("Puce", (xf + 0.0062, hy - 0.034, mz + 0.04), (0.0006, 0.008, 0.002), 0); m.cyl(m.led, (xf + 0.002, hy - 0.034, mz + 0.07), 0.006, 0.003, "x", 24)
            for a in (-1, 1):
                zp = mz + a * (pz / 2 - 0.011); m.cyl("Alu", (xf + 0.024, hy / 2, zp), 0.0052, hy - 0.10, "y", 24, biseau=0.001)
                for y in (0.066, hy - 0.066): m.cyl("Alu", (xf + 0.012, y, zp), 0.0045, 0.026, "x", 20); m.cyl("NoirMetal", (xf + 0.002, y, zp), 0.0085, 0.004, "x", 24, biseau=0.0008)
        elif facade == "chalet":
            # madriers de mélèze empilés, têtes croisées aux angles, volet au cœur ajouré, crête de laiton
            m.boite("Tissu", (xf - 0.001, hy / 2, mz), (0.002, hy - 0.02, pz - 0.016), 0.0008); f = 13; h = (hy - 0.022) / f
            for i in range(f):
                y = 0.011 + h * (i + 0.5); m.cyl(fin, (xf + 0.001, y, mz), h * 0.53, pz - 0.006, "z", 28, biseau=0.002)
                if i % 2:
                    for a in (-1, 1): m.cyl(fin, (xf - 0.004, y, mz + a * (pz / 2 - 0.02)), h * 0.5, 0.044, "x", 28, biseau=0.0022); m.cyl("BoisClair", (xf + 0.0184, y, mz + a * (pz / 2 - 0.02)), h * 0.4, 0.0012, "x", 28); m.anneau(fin, (xf + 0.0188, y, mz + a * (pz / 2 - 0.02)), h * 0.18, h * 0.22, 0.0008, "x", 24)
            cy = hy * 0.47; m.boite("Meleze" if fin != "Meleze" else "BoisClair", (xf + 0.0195, cy, mz), (0.007, 0.17, 0.094), 0.002, 3)
            for i in range(1, 5): m.boite("Puce", (xf + 0.0231, cy, mz - 0.047 + i * 0.0188), (0.0004, 0.166, 0.0009), 0)
            for a in (-1, 1): m.boite("Or", (xf + 0.0236, cy + a * 0.062, mz), (0.0016, 0.009, 0.088), 0.0006); [m.vis((xf + 0.0244, cy + a * 0.062, mz + b), 0.0026, "x", 1, "Or") for b in (-0.036, 0.0, 0.036)]
            coeur = [(0.019 * math.sin(t) ** 3, (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * 0.0012) for t in [i * math.pi / 24 for i in range(48)]]
            m.decoupe(m.led, [(mz + u, cy + 0.004 + v) for u, v in coeur], "x", xf + 0.0228, xf + 0.0242)
            m.montagnes("Or", mz - 0.042, mz + 0.042, cy - 0.052, cy - 0.046, cy - 0.018, "x", xf + 0.0228, xf + 0.0246, 5)
            m.boite("Cuir", (lx + av * 0.6, hy + 0.003, mz), (0.05, 0.003, 0.026), 0.0012); m.cyl("Or", (lx + av * 0.6 + 0.016, hy + 0.005, mz), 0.0042, 0.002, "y", 24, biseau=0.0005)
            for z in (z1 + 0.012, z0 - 0.012): m.cyl(fin, (lx * 0.5, hy - 0.002, z), 0.0085, lx * 0.94, "x", 24, biseau=0.0015)
        elif facade == "glacier":
            # lames de glace dressées, éclairées du dedans par une crevasse de lumière
            import random; g = random.Random(4); m.boite("Bleu", (xf - 0.001, hy / 2, mz), (0.003, hy - 0.012, pz - 0.01), 0.001)
            for r, (n1, e, bas, hautr) in enumerate(((8, 0.004, 0.72, 0.99), (7, 0.012, 0.4, 0.72), (6, 0.02, 0.16, 0.42))):
                l = (pz - 0.012) / n1
                for i in range(n1):
                    # chaque lame a une arête : un pan clair et un pan d'ombre
                    u = z1 + 0.006 + l * (i + 0.5); h = (hy - 0.016) * g.uniform(bas, hautr); q = u + g.uniform(-0.25, 0.25) * l; d = l * 0.46; x0, x1 = xf + e - 0.004, xf + e + g.uniform(0.003, 0.0055)
                    m.decoupe("Glace", [(u - d, 0.008), (u - d, h * 0.86), (q, h), (q, 0.008)], "x", x0, x1); m.decoupe("Givre" if (i + r) % 3 else "Neige", [(q, 0.008), (q, h), (u + d, h * 0.8), (u + d, 0.008)], "x", x0, x1 - 0.0016)
                for i in range(n1 - 1): m.boite(m.led, (xf + e - 0.0015, hy * bas * 0.55, z1 + 0.006 + l * (i + 1)), (0.0012, hy * bas * 0.95, 0.0022), 0)
            m.boite("Glace", (xf + 0.012, 0.016, mz), (0.034, 0.02, pz - 0.004), 0.004, 3); m.texte("Puce", "KOLM", (xf + 0.0292, 0.016, mz), 0.0125, "x", 0.0003)
            for a in (-1, 1): m.boite("Glace", (lx * 0.52, hy + 0.0016, mz + a * (pz / 2 - 0.009)), (lx * 0.94, 0.007, 0.012), 0.0025, 1)
        elif facade == "aurore":
            # la nuit derrière une vitre : trois crêtes enneigées, une aurore boréale et des étoiles
            import random; g = random.Random(8); m.boite("Nuit", (xf - 0.001, hy / 2, mz), (0.004, hy - 0.012, pz - 0.01), 0.001); u0, u1 = z1 + 0.008, z0 - 0.008
            m.aurore(u0 + 0.004, u1 - 0.004, hy * 0.54, 0.024, 0.085, "x", xf + 0.0016)
            for i in range(54): r = g.choice((0.0008, 0.0011, 0.0016)); m.boite("LedBlanche", (xf + 0.0014, g.uniform(hy * 0.5, hy - 0.022), g.uniform(u0 + 0.004, u1 - 0.004)), (0.0008, r, r), 0)
            m.montagnes("Bleu", u0, u1, 0.01, hy * 0.34, hy * 0.6, "x", xf + 0.0024, xf + 0.0046, 3, "Neige", 9); m.montagnes("Nuit", u0, u1, 0.01, hy * 0.2, hy * 0.42, "x", xf + 0.005, xf + 0.008, 6, "Neige", 7); m.montagnes("Laque", u0, u1, 0.01, hy * 0.08, hy * 0.22, "x", xf + 0.010, xf + 0.013, 9, None, 11)
            for i in range(9): u = u0 + (u1 - u0) * (i + 0.5) / 9 + g.uniform(-0.006, 0.006); h = g.uniform(0.036, 0.06); y = hy * 0.07; [m.decoupe("Sapin", [(u - h * 0.3 * (1 - k * 0.24), y + h * 0.26 * k), (u, y + h * (0.46 + 0.27 * k)), (u + h * 0.3 * (1 - k * 0.24), y + h * 0.26 * k)], "x", xf + 0.0138, xf + 0.0152) for k in range(3)]
            for a in (-1, 1): m.boite(fin, (xf + 0.009, hy / 2 + a * (hy / 2 - 0.006), mz), (0.026, 0.012, pz), 0.002, 3); m.boite(fin, (xf + 0.009, hy / 2, mz + a * (pz / 2 - 0.004)), (0.026, hy - 0.022, 0.008), 0.002, 3)
            m.texte("Laque", "KOLM", (xf + 0.0222, 0.0065, mz), 0.0085, "x", 0.0002)
            for a in (-1, 1): m.boite(fin, (lx * 0.52, hy + 0.0014, mz + a * (pz / 2 - 0.006)), (lx * 0.95, 0.004, 0.006), 0.0012); m.boite("LedVerte" if a > 0 else "LedViolette", (lx * 0.52, hy + 0.0034, mz + a * (pz / 2 - 0.006)), (lx * 0.92, 0.0006, 0.0016), 0)
        elif facade == "jojo":
            # série limitée : deux turbines dans des entrées d'air taillées en pointe, son nom entre les deux, un aileron et une jupe
            m.boite("RougeLaque", (xf - 0.001, hy / 2, mz), (0.004, hy - 0.008, pz - 0.006), 0.0016); ri = pz * 0.36; bas, haut = ri + 0.028, hy - ri - 0.028; milieu = (bas + haut) / 2
            for cy in (bas, haut):
                m.ventilateur((xf + 0.003, cy, mz), ri * 2 - 0.014, "x", 1, led=True, pales=11, epaisseur=0.012, carre=False, cadre="RougeMetal", pale="RougeLaque")
                m.anneau("LedRouge", (xf + 0.011, cy, mz), ri - 0.004, ri + 0.001, 0.004, "x", 96); m.anneau("Laque", (xf + 0.008, cy, mz), ri + 0.001, ri + 0.009, 0.014, "x", 96)
                for i in range(8): an = math.pi / 8 + i * math.pi / 4; m.cyl("Alu", (xf + 0.0158, cy + math.sin(an) * (ri + 0.005), mz + math.cos(an) * (ri + 0.005)), 0.0024, 0.002, "x", 6)
            for a in (-1, 1):
                bord = mz + a * (pz / 2 - 0.002)
                for i in range(7):   # lames en chevron, de plus en plus longues vers le milieu
                    y = milieu + (i - 3) * (hy - 0.09) / 7; l = 0.034 - abs(i - 3) * 0.004
                    m.decoupe("RougeMetal" if i % 2 else "Laque", [(bord, y - 0.020), (bord, y + 0.012), (bord - a * l, y + 0.026), (bord - a * l * 0.82, y - 0.004)], "x", xf + 0.004, xf + 0.014 + (3 - abs(i - 3)) * 0.0025)
                m.boite("LedRouge", (xf + 0.003, hy / 2, bord - a * 0.0015), (0.003, hy - 0.03, 0.002), 0.0004)
            m.boite("Laque", (xf + 0.010, milieu, mz), (0.018, 0.044, pz - 0.03), 0.005, 3); m.boite("RougeMetal", (xf + 0.0185, milieu + 0.0205, mz), (0.004, 0.003, pz - 0.04), 0.001); m.boite("RougeMetal", (xf + 0.0185, milieu - 0.0205, mz), (0.004, 0.003, pz - 0.04), 0.001)
            m.texte("LedBlanche", "jojolebg", (xf + 0.0192, milieu + 0.0075, mz), 0.027, "x", 0.0008); m.texte("LedRouge", "35120", (xf + 0.0192, milieu - 0.0125, mz), 0.016, "x", 0.0008)
            # aileron
            for a in (-1, 1):
                m.decoupe("RougeLaque", [(0.012, hy), (0.115, hy), (0.075, hy + 0.040), (0.018, hy + 0.046)], "z", mz + a * (pz / 2 - 0.012) - 0.004, mz + a * (pz / 2 - 0.012) + 0.004)
                m.boite("LedRouge", (0.052, hy + 0.0445, mz + a * (pz / 2 + 0.0035)), (0.080, 0.012, 0.002), 0.0004)
            m.boite("RougeLaque", (0.050, hy + 0.0465, mz), (0.092, 0.0075, pz + 0.004), 0.0034, 4, rot=Matrix.Rotation(-0.10, 3, "Y")); m.boite("Laque", (0.050, hy + 0.0515, mz), (0.050, 0.0016, pz - 0.05), 0.0006, rot=Matrix.Rotation(-0.10, 3, "Y"))
            # jupe et lueur sous la tour
            for a in (-1, 1): m.boite("Laque", ((lx + av) / 2, 0.006, mz + a * (pz / 2 + 0.004)), (lx + av - 0.03, 0.020, 0.012), 0.004, 3); m.boite("LedRouge", ((lx + av) / 2, -0.0045, mz + a * (pz / 2 + 0.004)), (lx + av - 0.06, 0.002, 0.004), 0.0004)
        elif facade in FACADES: FACADES[facade](m, xf, lx, av, hy, mz, pz, fin, eclaire)
        elif facade == "couronne":
            # laque noire, couronne de rayons dorés autour d'un anneau lumineux
            m.boite("Laque", (xf - 0.001, hy / 2, mz), (0.004, hy - 0.01, pz - 0.008), 0.0016); cy = hy * 0.56; ri = pz * 0.25
            for i in range(48):
                an = i * math.pi / 24; ca, sa = math.cos(an), math.sin(an); bout = min((pz / 2 - 0.014) / max(abs(ca), 1e-6), ((hy - 0.024 - cy) if sa > 0 else (cy - 0.024)) / max(abs(sa), 1e-6)); k = bout if i % 2 == 0 else ri + (bout - ri) * 0.55
                m.boite(fin, (xf + 0.004, cy + sa * (ri + k) / 2, mz + ca * (ri + k) / 2), (0.006, 0.0024, k - ri), 0.0008, 1, rot=Matrix.Rotation(an, 3, "X"))
            m.anneau(m.led, (xf + 0.005, cy, mz), ri - 0.007, ri - 0.003, 0.006, "x", 96); m.anneau(fin, (xf + 0.005, cy, mz), ri - 0.003, ri + 0.001, 0.009, "x", 96); m.anneau(fin, (xf + 0.004, cy, mz), ri - 0.012, ri - 0.0085, 0.007, "x", 96)
            m.ventilateur((xf + 0.002, cy, mz), (ri - 0.012) * 2, "x", 1, pales=13, epaisseur=0.008, carre=False, cadre="Laque", pale="Or"); m.texte(fin, "KOLM", (xf + 0.0014, 0.022, mz), 0.012, "x", 0.0004)
        else:
            m.boite("Gris" if cadre == "Blanc" else "NoirMetal", (xf, hy / 2, mz), (0.003, hy - 0.03, pz * 0.8), 0.0012)
            for i in range(14): m.boite("Puce", (xf + 0.0005, 0.035 + i * 0.006, mz), (0.003, 0.0022, 0.07), 0.0004)
        if eclaire and facade in ("grille", "lames", "pleine"): m.boite(m.led, (xf + 0.001, hy / 2, z1 + 0.008), (0.0014, hy - 0.05, 0.0024), 0.0003)
    m.boite("Noir" if facade != "ancien" else "BeigeFonce", (lx + av * 0.5, hy, mz), (av * 0.6, 0.002, 0.13), 0.0004)
    for i, g in enumerate(("usb3", "usb3", "usbc")): m.prise((lx + av * 0.5, hy - 0.0052, mz + 0.03 - i * 0.022), g, "y", 1)
    m.jack((lx + av * 0.5 - 0.011, hy - 0.005, mz + 0.03), "Noir", "y", 1); m.cyl("Alu", (lx + av * 0.5, hy + 0.0014, mz - 0.05), 0.0065, 0.003, "y", 32, biseau=0.0008); m.anneau(m.led if eclaire else "Noir", (lx + av * 0.5, hy + 0.0012, mz - 0.05), 0.0068, 0.008, 0.0014, "y", 32)
    # tôle : passe-câbles à bord de caoutchouc et entretoises en laiton
    for y in ((0.16, 0.25, 0.34) if grand else (0.15, 0.25)): m.boite("Puce", (0.012 + 0.244 + 0.024, y + 0.03, z0 - t - 0.0006), (0.026, 0.064, 0.0012), 0.0005); m.boite("Noir", (0.012 + 0.244 + 0.024, y + 0.03, z0 - t - 0.0016), (0.018, 0.054, 0.0012), 0.0005)
    for x, y in ((0.008, 0.012), (0.118, 0.012), (0.22, 0.012), (0.008, board - 0.012), (0.12, board - 0.007), (0.226, board - 0.012)): m.cyl("Or", (0.012 + x, yb + y, z0 - t - 0.006), 0.003, 0.012, "z", 6)
    for i in range(3): m.boite("Puce", (0.05 + i * 0.05, 0.03, z0 - t - 0.0006), (0.03, 0.004, 0.0012), 0.0004)
    if not nu: m.boite(corps, (lx / 2, 0.006, z1 + 0.004), (lx, 0.012, 0.008)); m.boite(corps, (lx / 2, hy - 0.006, z1 + 0.004), (lx, 0.012, 0.008))
    for x in (0.045, lx - 0.045):
        for z in (z0 - 0.03, z1 + 0.03): m.cyl("Noir", (x, -0.006, z), 0.014, 0.013, "y", 24, r2=0.012); m.cyl(fin, (x, -0.0015, z), 0.0145, 0.002, "y", 24)
    p = m.panneau; lp = lx + av - 0.002 if ouvert or nu else lx - 0.004
    m.boite("Verre" if vitre else corps, (lp / 2 + (0 if ouvert or nu else 0.002), hy / 2, z1 - 0.002), (lp, hy - 0.004, 0.0035), 0.0008, cible=p)
    if vitre and not ouvert and not nu:   # bord sérigraphié de la vitre
        for x in (0.009, lx - 0.009): m.boite("Laque" if cadre != "Blanc" else "Blanc", (x, hy / 2, z1 - 0.0002), (0.014, hy - 0.008, 0.0003), 0, cible=p)
    if vitre:
        if not nu:
            for y in (0.005, hy - 0.005): m.boite(cadre, (lp / 2, y, z1 - 0.0042), (lp, 0.010, 0.0012), 0.0003, cible=p)
        for x in (0.014, lp - 0.014):
            for y in (0.02, hy - 0.02): m.cyl(fin, (x, y, z1 - 0.006), 0.006, 0.005, "z", 24, biseau=0.001, cible=p)
    else:
        for i in range(12): m.boite("BeigeFonce" if corps == "Beige" else "Puce", (0.07 + i * 0.008, hy - 0.12, z1 - 0.0038), (0.003, 0.05, 0.0006), 0.0002, cible=p)
        m.boite("BeigeFonce" if corps == "Beige" else "Puce", (0.02, hy / 2, z1 - 0.004), (0.012, 0.08, 0.001), 0.0004, cible=p)
    if facade == "jojo":   # son nom, en grand, en bas de la vitre
        m.texte("LedRouge", "jojolebg35120", (lx / 2, 0.052, z1 - 0.0050), 0.050, "-z", 0.0005); p.append(m.formes.pop())
        m.texte("LedBlanche", "série limitée à 50 exemplaires", (lx / 2, 0.0185, z1 - 0.0050), 0.0125, "-z", 0.0003); p.append(m.formes.pop())
    if facade in VITRES: VITRES[facade](m, lx, hy, z1)
    m.points = {"PowerSupply": (0.082, 0.05, 0.02), "Motherboard": (0.012, yb, z0 - t - 0.012), "Bouton": (lx + av * 0.5, hy + 0.0015, mz - 0.05)}


def alimentation(m, watts, coque="Noir", acc="Bleu", prises=4, fond="Etiquette", encre="Puce"):
    m.boite(coque, (0, 0, 0), (0.15, 0.086, 0.15), 0.002)
    # côté visible une fois monté : -Z
    m.boite(fond, (-0.004, 0.004, -0.0752), (0.112, 0.056, 0.0005), 0.001); m.boite(acc, (-0.004, -0.0195, -0.0755), (0.112, 0.009, 0.0006), 0.0003)
    m.texte(encre, "VOLTA", (-0.026, 0.016, -0.0756), 0.017); m.texte(acc, str(watts), (0.034, 0.016, -0.0756), 0.017); m.texte(encre, "ALIMENTATION  %s" % ("230 V" if prises < 3 else "MODULAIRE  80+"), (-0.004, -0.004, -0.0756), 0.006)
    m.ventilateur((0, 0.0385, 0), 0.128, "y", 1, pales=7, epaisseur=0.012, carre=False)
    # étiquette : tableau des tensions, code-barres, sceau ; face arrière : grille, prise secteur, interrupteur
    # tableau des tensions
    for i in range(4): m.boite(encre, (-0.0265, -0.0075 - i * 0.0024, -0.0755), (0.056, 0.00018, 0.0002), 0)
    for i in range(6): m.boite(encre, (-0.0545 + i * 0.0112, -0.0111, -0.0755), (0.00018, 0.0072, 0.0002), 0)
    for i, t in enumerate(("+3,3V", "+5V", "+12V", "-12V", "+5VSB")): m.texte(encre, t, (-0.0489 + i * 0.0112, -0.0087, -0.0756), 0.0017, relief=0.00004); m.texte(encre, ("20A", "20A", "%dA" % round(watts / 12), "0,3A", "3A")[i], (-0.0489 + i * 0.0112, -0.0111, -0.0756), 0.0017, relief=0.00004); m.boite(encre, (-0.0489 + i * 0.0112, -0.0135, -0.0756), (0.006, 0.0004, 0.0001), 0)
    m.anneau(acc, (0.0455, -0.0105, -0.0756), 0.0040, 0.0047, 0.0002, "z", 28); m.texte(encre, "80+", (0.0455, -0.0105, -0.0756), 0.0030, relief=0.00005)
    # châssis plié : rebords, rivets, ouïes embouties sur le dessus du flanc
    for s in (-1, 1): m.boite(coque, (s * 0.0725, 0, -0.0754), (0.0045, 0.082, 0.0008), 0.0003); m.boite(coque, (0, s * 0.0405, -0.0754), (0.146, 0.0042, 0.0008), 0.0003); [m.cyl("Acier", (s * 0.0725, y, -0.0759), 0.0011, 0.0005, "z", 14, biseau=0.0002) for y in (-0.018, 0.006, 0.024)]
    m.lignes(encre, (0.022, -0.0088, -0.0756), 0.024, 3, 0.0022); m.code_barres((0.04, 0.0265, -0.0756), 0.022, 0.006)
    for x, y in ((-0.069, 0.037), (0.069, 0.037), (-0.069, -0.037), (0.069, -0.037)): m.vis((x, y, -0.0751), 0.0026)
    m.maille("NoirMetal" if coque != "Tole" else "Acier", (-0.0756, 0.002, 0.024), (0.092, 0.074), 0.0058, 0.0013, 0.001, "x"); m.boite("Puce", (-0.0751, 0.002, 0.024), (0.0004, 0.074, 0.092), 0)
    m.boite("Puce", (-0.0755, -0.012, -0.048), (0.0012, 0.03, 0.034), 0.001); m.cadre("Noir", (-0.0752, -0.012, -0.048), 0.028, 0.022, 0.0028, 0.0035, "x", -1)
    for z, y in ((-0.055, -0.0145), (-0.041, -0.0145), (-0.048, -0.0085)): m.boite("Alu", (-0.0768, y, z), (0.003, 0.0042, 0.0018), 0.0002)
    m.boite("Noir", (-0.076, 0.022, -0.048), (0.002, 0.016, 0.022), 0.0012); m.boite("Corail" if prises < 3 else "Puce", (-0.0776, 0.022, -0.048), (0.003, 0.0125, 0.0185), 0.0012, rot=Matrix.Rotation(0.09, 3, "Z")); m.boite("Etiquette", (-0.0793, 0.022, -0.053), (0.0002, 0.005, 0.0008), 0); m.anneau("Etiquette", (-0.0791, 0.022, -0.043), 0.0014, 0.0021, 0.0003, "x", 16)
    for i in range(9): m.boite("Puce", (-0.02 + i * 0.011, 0.0, 0.0752), (0.005, 0.05, 0.0006), 0.0002)
    for r in (0.02, 0.034, 0.048, 0.062): m.anneau("Acier", (0, 0.0462, 0), r - 0.0007, r + 0.0007, 0.0014, "y", 40)
    for a in range(4): m.boite("Acier", (0, 0.0462, 0), (0.126, 0.0012, 0.0014), 0, rot=Matrix.Rotation(a * math.pi / 4, 3, "Z"))
    for i in range(prises): m.boite("Puce", (0.0752, -0.018 + (i % 2) * 0.026, -0.05 + (i // 2) * 0.042), (0.002, 0.016, 0.034), 0.0008)
    for i in range(prises):
        y, z = -0.018 + (i % 2) * 0.026, -0.05 + (i // 2) * 0.042; m.texte("Etiquette" if coque not in ("Blanc", "Tole", "Gris") else "Puce", ("CARTE MÈRE", "PROCESSEUR", "GRAPHIQUE", "GRAPHIQUE", "DISQUES", "DISQUES")[i], (0.0752, y + 0.0108, z), 0.0034, "x", 0.00005); m.boite(acc, (0.0762, y - 0.0088, z), (0.0010, 0.0010, 0.030), 0.0002)
        for a in range(6):
            for b in range(2): m.boite("Noir", (0.0766, -0.018 + (i % 2) * 0.026 - 0.0036 + b * 0.0072, -0.05 + (i // 2) * 0.042 - 0.0125 + a * 0.005), (0.001, 0.0042, 0.0038), 0.0003, 1)
    m.points = {"Sortie": (0.077, 0.01, -0.03), "Secteur": (-0.079, -0.012, -0.048)}


def bobine(m, c, t, i=0):
    """Bobine d'étage d'alimentation : bloc de ferrite, joint, bornes et marquage."""
    m.boite("Ferrite", (c[0], c[1], c[2] - 0.0034), (t, t, 0.0062), 0.0007); m.boite("Puce", (c[0], c[1], c[2] - 0.0034), (t * 1.015, 0.0002, 0.0050), 0); m.texte("Etiquette", "R%d" % (15 + i * 7 % 5), (c[0], c[1], c[2] - 0.00652), t * 0.34, relief=0.00004)
    for s in (-1, 1): m.boite("Alu", (c[0], c[1] + s * t * 0.5, c[2] - 0.0006), (t * 0.5, 0.0012, 0.0010), 0)


def carte_mere(m, grand, pcb="CircuitVert", acc="Alu", gamme=1, nom="A4-M", led="Led", ruban="Bleu"):
    """gamme 0 : carte d'entrée de gamme sans radiateur ; 1 : courante ; 2 : jeu ; 3 : haut de gamme blindée."""
    m.led = led; h, l = (0.305 if grand else 0.244), 0.244; sy = h - 0.085
    m.boite(pcb, (l / 2, h / 2, -0.0008), (l, h, 0.0016), 0.0004, 1)
    sx = 0.098
    # support du processeur
    m.boite("Noir", (sx, sy, -0.003), (0.056, 0.058, 0.0035), 0.0008); m.boite("Alu", (sx, sy, -0.0045), (0.048, 0.05, 0.0012), 0.0006); m.boite("Noir", (sx, sy, -0.0052), (0.038, 0.038, 0.0004), 0)
    for i in range(17):
        for j in range(17):
            if 5 < i < 11 and 5 < j < 11: continue
            m.boite("Or", (sx - 0.0168 + i * 0.0021, sy - 0.0168 + j * 0.0021, -0.0055), (0.0011, 0.0011, 0.0004), 0)
    for i in range(12): m.boite("Gris", (sx - 0.0036 + (i % 4) * 0.0024, sy - 0.0024 + (i // 4) * 0.0024, -0.0055), (0.0015, 0.0009, 0.0006), 0)
    m.tuyau("Acier", [(sx + 0.031, sy + 0.024, -0.005), (sx + 0.031, sy - 0.026, -0.005), (sx + 0.026, sy - 0.031, -0.0055)], 0.0008)
    for dx in (-1, 1):
        for dy in (-1, 1): m.cyl("Acier", (sx + dx * 0.04, sy + dy * 0.04, -0.0025), 0.0045, 0.003, "z", 20)
    # étages d'alimentation et radiateurs
    for i in range(7): bobine(m, (sx - 0.034 + i * 0.0115, sy + 0.047, -0.0016), 0.0085, i)
    for i in range(7): m.boite("Puce", (sx - 0.034 + i * 0.0115, sy + 0.0555, -0.0022), (0.006, 0.0052, 0.0012), 0.0002); m.boite("Alu", (sx - 0.034 + i * 0.0115, sy + 0.0527, -0.0019), (0.005, 0.0006, 0.0005), 0)
    if gamme: [bobine(m, (0.0515, sy - 0.036 + i * 0.0115, -0.0016), 0.0082, i + 3) for i in range(7)]
    if gamme:
        # Radiateur : une semelle, des ailettes horizontales coupées en biais, un caloduc
        m.boite("Gris", (0.034, sy, -0.0035), (0.0205, 0.086, 0.002), 0.0004); m.boite(acc, (0.0345, sy, -0.0095), (0.021, 0.088, 0.011), 0.0012)
        for i in range(21):
            y = sy - 0.0425 + i * 0.00425; k = 0.0052 if 5 <= i <= 15 else 0.0012; m.boite(acc, (0.034 + k / 2 * 0.4, y, -0.0202), (0.0222 - k * 0.4, 0.0021, 0.0108), 0.0004, 1)
        m.decoupe(acc, [(0.0232, sy - 0.026), (0.0452, sy - 0.018), (0.0452, sy + 0.018), (0.0232, sy + 0.026)], "z", -0.0236, -0.0264); m.boite(m.led if gamme >= 2 else "Gris", (0.0425, sy, -0.0266), (0.0009, 0.03, 0.0005), 0)
        m.texte("Puce" if acc in ("Alu", "Blanc", "Gris", "Glace") else "Etiquette", "V", (0.0335, sy, -0.0265), 0.011, relief=0.00008)
        for y in (-0.039, 0.039): m.vis((0.0335, sy + y, -0.0150), 0.0018)
    else:
        for i in range(5): m.cyl("Cuivre", (0.034, sy - 0.03 + i * 0.015, -0.006), 0.0055, 0.008, "z", 20); m.anneau("Gris", (0.034, sy - 0.03 + i * 0.015, -0.006), 0.0025, 0.0062, 0.0065, "z", 20)
    if gamme >= 2:
        m.boite("Gris", (sx - 0.002, sy + 0.064, -0.0035), (0.088, 0.018, 0.002), 0.0004); m.boite(acc, (sx - 0.002, sy + 0.064, -0.0125), (0.09, 0.0195, 0.0175), 0.0014); m.decoupe(acc, [(sx - 0.047, sy + 0.0542), (sx + 0.034, sy + 0.0542), (sx + 0.043, sy + 0.0738), (sx - 0.047, sy + 0.0738)], "z", -0.0212, -0.0250)
        for i in range(9): m.boite("Puce", (sx + 0.0405 - i * 0.0028 + 0.0005, sy + 0.064 - 0.004 * 0, -0.02125), (0.0009, 0.0165, 0.0004), 0) if i > 20 else None
        for i in range(24): m.boite("Puce", (sx - 0.0445 + i * 0.0037, sy + 0.0541, -0.0125), (0.0015, 0.0006, 0.013), 0)
        m.boite(m.led, (sx - 0.002, sy + 0.0556, -0.02515), (0.07, 0.0006, 0.0004), 0); m.tuyau("Cuivre", [(0.034, sy + 0.045, -0.0095), (0.036, sy + 0.058, -0.0095), (0.05, sy + 0.064, -0.0095)], 0.0028); m.texte("Etiquette" if acc not in ("Alu", "Blanc") else "Puce", "VIREO", (sx - 0.002, sy + 0.064, -0.0252), 0.011)
    m.condensateurs([(sx - 0.026 + i * 0.0085, sy - 0.047) for i in range(7)])
    # prises arrière
    m.boite("Noir" if grand else "Acier", (0.012, sy + 0.002, -0.019), (0.026, 0.13, 0.036), 0.0015)
    m.boite("Acier" if gamme < 2 else "NoirMetal", (-0.0012, sy + 0.002, -0.018), (0.001, 0.142, 0.04), 0.0004)
    genres = [("usb", "usb"), ("ecran",), ("usb3", "usb3"), ("reseau",), "jacks"] if gamme == 0 else [("usb3", "usb3"), ("video",), ("usb3", "usb3"), ("reseau",), ("usbc", "usb3"), "jacks"]
    for i, g in enumerate(genres):
        y = sy + 0.058 - i * (0.0265 if gamme == 0 else 0.0222)
        if g == "jacks":
            for j, col in enumerate(("Bleu", "Vert", "Rose")): m.jack((-0.0014, y - 0.002, -0.0065 - j * 0.0105), col)
        elif g[0] == "ecran": 
            m.boite("Alu", (-0.002, y, -0.018), (0.0014, 0.031, 0.0125), 0.001); m.boite("Bleu", (-0.0045, y, -0.018), (0.005, 0.017, 0.0088), 0.002, 3)
        elif g[0] == "reseau": reseau = (-0.0084, y, -0.014); m.prise((-0.0014, y, -0.014), "reseau")
        else:
            for j, k in enumerate(g): m.prise((-0.0014, y + (0.0044 - j * 0.0088) * (len(g) > 1), -0.013), k); m.prise((-0.0014, y + (0.0044 - j * 0.0088) * (len(g) > 1), -0.029), k)
    # sérigraphie, puces, connecteurs secondaires
    blanc = "Etiquette"
    m.texte(blanc, "VIREO", (0.205, 0.019, -0.0017), 0.0085, relief=0.00004); m.texte(blanc, "REV 2.1  CE", (0.205, 0.0118, -0.0017), 0.0032, relief=0.00004)
    for x, y, tx in ((0.178, sy - 0.078, "DDR"), (0.222, sy + 0.02, "ATX PWR"), (0.056, h - 0.0135, "CPU 12V"), (sx, sy - 0.034, "SOCKET " + ("C6" if "C6" in nom else nom[:2])), (0.06, 0.0125, "F AUDIO"), (0.12, 0.0125, "USB 2.0")): m.texte(blanc, tx, (x, y, -0.0017), 0.0028, relief=0.00004)
    for x, y, a, b in ((0.03, 0.03, 0.007, 0.007), (0.03, 0.052 if grand else 0.06, 0.01, 0.007), (0.052, h - 0.045, 0.006, 0.006), (0.15, h - 0.02, 0.008, 0.005)): m.puce((x, y, -0.0016), a, b, 0.0012, 5)
    for x, y, k in ((0.15, h - 0.008, 4), (0.175, h - 0.008, 4), (l - 0.02, sy - 0.062, 4), (0.046, 0.03, 4)): m.broches((x, y, -0.0016), k, 1)
    m.broches((l - 0.025, 0.0068, -0.0016), 5, 2, muret=False); m.boite("Bleu", (l - 0.007, sy - 0.056, -0.006), (0.009, 0.022, 0.009), 0.0006)
    if gamme: m.cyl("Alu", (0.15, 0.03 if not grand else 0.05, -0.0032), 0.0098, 0.0034, "z", 32, biseau=0.0006); m.texte("Gris", "CR2032", (0.15, 0.03 if not grand else 0.05, -0.005), 0.0036, relief=0.00004)
    for i in range(6): m.boite("Or", (0.166 + i * 0.0032, 0.026, -0.00175), (0.0016, 0.0016, 0.0003), 0)
    if gamme >= 2:
        m.boite("Puce", (l - 0.014, h - 0.02, -0.0035), (0.014, 0.009, 0.004), 0.0005); m.texte("LedAmbre" if led == "LedAmbre" else "Led", "A0", (l - 0.014, h - 0.02, -0.0056), 0.0062, relief=0.00005)
        for i, k in enumerate(("Acier", "Corail")): m.boite(k, (l - 0.012 - i * 0.011, h - 0.034, -0.0032), (0.007, 0.007, 0.0032), 0.001)
    # mémoire
    for i in range(4 if gamme >= 2 else 2):
        x = 0.166 + i * 0.0095
        m.boite(("Noir" if i % 2 == 0 or gamme < 2 else "Gris") if gamme else ruban, (x, sy, -0.0045), (0.0062, 0.137, 0.007), 0.0006); m.boite("Puce", (x, sy, -0.0082), (0.0018, 0.13, 0.0004), 0); m.boite("Noir", (x, sy + 0.0095, -0.0084), (0.0019, 0.0022, 0.0004), 0)
        for k in range(30): [m.boite("Or", (x + s * 0.0011, sy - 0.0615 + k * 0.00424, -0.00815), (0.0004, 0.0016, 0.0003), 0) for s in (-1, 1)]
        for s in (-1, 1): m.boite("Etiquette", (x, sy + s * 0.0715, -0.008), (0.0058, 0.006, 0.014), 0.001)
    # port de la carte graphique, port secondaire
    py = sy - 0.105 if grand else sy - 0.09
    m.boite("Alu" if gamme >= 2 else "Noir" if gamme else "Etiquette", (0.092, py, -0.0065), (0.092, 0.0085, 0.0095), 0.0008); m.boite("Puce", (0.092, py, -0.0113), (0.086, 0.002, 0.0005), 0); [m.boite("Or", (0.0505 + k * 0.0021, py + t * 0.0014, -0.01125), (0.0009, 0.0006, 0.0004), 0) for k in range(41) if k not in (5, 6) for t in (-1, 1)]; m.boite("Noir", (0.062, py, -0.0113), (0.0022, 0.0024, 0.0007), 0); [m.cyl("Acier", (0.0505 + k * 0.0205, py + t * 0.0043, -0.0055), 0.0009, 0.0004, "y", 10) for k in range(5) for t in (-1, 1)]; m.boite("Etiquette", (0.142, py, -0.0075), (0.008, 0.007, 0.012), 0.001)
    if grand: m.boite("Noir", (0.092, py - 0.062, -0.0065), (0.092, 0.0085, 0.0095), 0.0008); m.boite("Noir", (0.066, py - 0.032, -0.0065), (0.028, 0.0075, 0.0095), 0.0008)
    # stockage M.2
    my = py + 0.032 if grand else py + 0.03
    m.boite("Puce", (0.108, my, -0.0035), (0.007, 0.022, 0.0045), 0.0005); m.cyl("Or", (0.196 - 0.004, my, -0.003), 0.0028, 0.0035, "z", 6)
    # puce de contrôle
    cy = py - 0.046 if grand else 0.036
    if gamme == 0:
        m.boite("Puce", (0.196, cy, -0.0028), (0.03, 0.03, 0.0024), 0.0004); m.texte("Gris", "VIREO " + nom, (0.196, cy, -0.0041), 0.0045, relief=0.00005)
        m.cyl("Acier", (0.15, 0.03, -0.0032), 0.0098, 0.0034, "z", 32, biseau=0.0006)   # pile
    else:
        c = 0.054 if gamme >= 2 else 0.036; m.boite("Gris", (0.196, cy, -0.0028), (c * 0.8, c * 0.8, 0.0024), 0.0004); m.boite(acc, (0.196, cy, -0.0074), (c, c, 0.0070), 0.0012); m.decoupe(acc, [(0.196 - c / 2 + 0.001, cy - c / 2 + 0.001), (0.196 + c / 2 - 0.001, cy - c / 2 + 0.001), (0.196 + c / 2 - 0.001, cy + c * 0.24), (0.196 + c * 0.24, cy + c / 2 - 0.001), (0.196 - c / 2 + 0.001, cy + c / 2 - 0.001)], "z", -0.0105, -0.0123)
        for i in range(int(c / 0.0032) - 1): m.boite("Puce", (0.196 - c / 2 + 0.0034 + i * 0.0032, cy - c / 2 - 0.0001, -0.0074), (0.0013, 0.0006, 0.0050), 0)
        for i in range(4): m.boite("Puce", (0.196 + c * 0.30 + i * c * 0.045, cy + c * 0.30 + i * c * 0.045 - c * 0.02, -0.0109), (c * 0.012, c * 0.012, 0.0004), 0)
        m.vis((0.196 - c * 0.4, cy - c * 0.4 + 0.0005, -0.0123), 0.0014); m.vis((0.196 + c * 0.4, cy - c * 0.4 + 0.0005, -0.0123), 0.0014); m.texte("Puce" if acc in ("Alu", "Blanc") else "Etiquette", nom, (0.196, cy + 0.002 * (gamme >= 2), -0.0124), 0.0095 if len(nom) < 6 else 0.0075)
        if gamme >= 2: m.boite(m.led, (0.196, cy - 0.018, -0.0125), (0.036, 0.0016, 0.0006), 0)
    if gamme == 3:
        # blindage : capot des prises et plaque sous la carte graphique, avec ligne lumineuse
        m.boite(acc, (0.013, sy + 0.002, -0.0395), (0.03, 0.134, 0.006), 0.002); m.boite(m.led, (0.0285, sy + 0.002, -0.0405), (0.0012, 0.12, 0.003), 0.0003)
        m.boite(acc, (0.088, py - 0.016, -0.0062), (0.11, 0.016, 0.0085), 0.002); m.boite(m.led, (0.088, py - 0.0245, -0.0085), (0.1, 0.001, 0.002), 0)
    # connecteurs
    m.boite("Puce", (l - 0.0055, sy - 0.012, -0.007), (0.0095, 0.052, 0.0115), 0.0008)
    for i in range(12):
        for j in (-1, 1): x, y = l - 0.0055 + j * 0.0022, sy - 0.0362 + i * 0.0044; m.boite("Noir", (x, y, -0.0129), (0.0039, 0.0039, 0.0004), 0.0002, 1); m.boite("Or", (x, y, -0.0132), (0.0011, 0.0011, 0.0004), 0)
    m.boite("Noir", (l - 0.0111, sy - 0.012, -0.0085), (0.0016, 0.007, 0.0100), 0.0003)
    m.boite("Puce", (0.034, h - 0.0085, -0.007), (0.02, 0.0105, 0.0115), 0.0008)
    for i in range(4):
        for j in (-1, 1): m.boite("Noir", (0.034 - 0.0069 + i * 0.0046, h - 0.0085 + j * 0.0023, -0.0129), (0.0039, 0.0039, 0.0004), 0.0002, 1); m.boite("Or", (0.034 - 0.0069 + i * 0.0046, h - 0.0085 + j * 0.0023, -0.0132), (0.0011, 0.0011, 0.0004), 0)
    for i in range(3 if gamme >= 2 else 2): m.boite("Puce" if gamme else ruban, (l - 0.006, cy - 0.012 + i * 0.016, -0.0065), (0.012, 0.013, 0.01), 0.0008)
    for x in (0.06, 0.09, 0.12, 0.15): m.boite("Puce", (x, 0.006, -0.0055), (0.02, 0.0055, 0.008), 0.0005)
    # nappes de pistes parallèles, vias dorés et cadres sérigraphiés
    piste = "PisteVerte" if pcb == "CircuitVert" else "PisteNoire"
    def nappe(x0, y0, x1, y1, n, pas):
        """Pistes de cuivre sous vernis, avec un coude à 45 degrés."""
        for k in range(n):
            d = k * pas; dx, dy = x1 - x0, y1 - y0; c = min(abs(dx), abs(dy)); sx_, sy_ = (1 if dx > 0 else -1), (1 if dy > 0 else -1)
            a = (x0, y0 + d) if abs(dx) > abs(dy) else (x0 + d, y0); b = (x1 - sx_ * c, a[1]) if abs(dx) > abs(dy) else (a[0], y1 - sy_ * c); e = (b[0] + sx_ * c, b[1] + sy_ * c)
            for p, q in ((a, b), (b, e)):
                w = math.hypot(q[0] - p[0], q[1] - p[1])
                if w > 0.0004: t = math.atan2(q[1] - p[1], q[0] - p[0]); m.boite(piste, ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, -0.00163), (w, pas * 0.45, 0.00006), 0, rot=Matrix.Rotation(-t, 3, "Y"))
    nappe(sx + 0.034, sy - 0.03, 0.160, sy - 0.022, 14, 0.0011); nappe(sx + 0.034, sy + 0.004, 0.160, sy + 0.012, 14, 0.0011); nappe(sx - 0.018, py + 0.006, sx - 0.010, sy - 0.062, 18, 0.0014); nappe(0.196 - 0.012, cy + 0.030, 0.150, my - 0.016, 8, 0.0011)
    import random; g = random.Random(4 + grand)
    for _ in range(120): m.cyl("Or", (g.uniform(0.03, l - 0.012), g.uniform(0.012, h - 0.012), -0.00162), 0.00035, 0.00008, "z", 8)
    for x, y, a, b in ((sx, sy, 0.066, 0.068), (0.15, 0.03 if not grand else 0.05, 0.024, 0.024), (0.108, my, 0.012, 0.027)): [m.boite("Etiquette", c, d, 0) for q in (-1, 1) for c, d in (((x + q * a / 2, y, -0.00163), (0.0003, b, 0.00005)), ((x, y + q * b / 2, -0.00163), (a, 0.0003, 0.00005)))]
    # petits composants
    for _ in range(230):
        x, y = g.uniform(0.045, l - 0.02), g.uniform(0.014, h - 0.02)
        if abs(x - sx) < 0.062 and abs(y - sy) < 0.066 or x > 0.156 and abs(y - sy) < 0.085 or abs(y - py) < 0.009 or abs(y - my) < 0.015: continue
        genre = g.random(); a, b = ((0.0016, 0.0008), (0.0008, 0.0016))[g.random() < 0.5]
        if genre < 0.86:   # résistances et condensateurs de surface, à deux bouts métallisés
            e = 0.0007; m.boite("Bronze" if genre < 0.45 else "Puce", (x, y, -0.0016 - e / 2), (a, b, e), 0)
            for t in (-1, 1): m.boite("Alu", (x + t * a * 0.42 * (a > b), y + t * b * 0.42 * (b > a), -0.0016 - e / 2 - 0.00004), (a * (0.26 if a > b else 1.05), b * (0.26 if b > a else 1.05), e), 0)
        else: m.puce((x, y, -0.0016), g.choice((0.003, 0.0045)), g.choice((0.003, 0.004)), 0.001, 3, False)
    for x, y in ((0.008, 0.012), (0.118, 0.012), (0.22, 0.012), (0.12, h - 0.007), (0.226, h - 0.012)): m.anneau("Acier", (x, y, -0.0018), 0.0018, 0.0036, 0.0004, "z", 20)
    m.points = {"Processor": (sx, sy, -0.0052), "Cooler": (sx, sy, -0.0102), "Memory": (0.1755 if gamme >= 2 else 0.166, sy, -0.0055), "Storage": (0.111, my, -0.0048),
                "GraphicsCard": (0.0, py, -0.0065), "Prise24": (l - 0.0055, sy - 0.012, -0.013), "Prise8": (0.034, h - 0.0085, -0.013), "Reseau": reseau,
                "Vis1": (0.008, 0.012, -0.002), "Vis2": (0.22, 0.012, -0.002), "Vis3": (0.12, h - 0.007, -0.002), "Vis4": (0.226, h - 0.012, -0.002)}


def arrondi(l, h, r, n=5, coins=(1, 1, 1, 1)):
    """Contour de rectangle aux coins arrondis (ou droits, là où « coins » vaut 0)."""
    pts = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        if not coins[k]: pts.append((sx * l / 2, sy * h / 2)); continue
        for i in range(n + 1): a = math.pi / 2 * (k + i / n); pts.append((sx * (l / 2 - r) + r * math.cos(a), sy * (h / 2 - r) + r * math.sin(a)))
    return pts


def datamatrix(m, c, cote, n=10, graine=1, mat="Puce", z=0.00008):
    """Petit code carré gravé au laser."""
    import random; g = random.Random(graine); p = cote / n
    for i in range(n):
        for j in range(n):
            if i == 0 or j == 0 or (j == n - 1 and i % 2 == 0) or (i == n - 1 and j % 2) or (0 < i < n - 1 and 0 < j < n - 1 and g.random() < 0.5): m.boite(mat, (c[0] - cote / 2 + (i + 0.5) * p, c[1] - cote / 2 + (j + 0.5) * p, c[2]), (p, p, z), 0)


def cms(m, c, a, b, mat="Bronze", e=0.0006):
    """Condensateur de surface : corps mat et deux bouts étamés."""
    x, y, z = c; m.boite(mat, (x, y, z - e / 2), (a, b, e), 0); k = a > b
    for t in (-1, 1): m.boite("Alu", (x + t * a * 0.4 * k, y + t * b * 0.4 * (not k), z - e / 2 - 0.00003), (a * 0.24 if k else a * 1.06, b * 1.06 if k else b * 0.24, e), 0)


def processeur(m, nom, support, ligne="Puce", large=False):
    """Un capot par famille : carré simple (A3), à ailettes de fixation (A4), en araignée avec ses condensateurs (B5), large plaque dans son cadre (C6)."""
    import random; g = random.Random(sum(map(ord, nom + support))); pro = support == "C6"; pcb = "CircuitVert" if support in ("A3", "A4") else "CircuitNoir"
    m.boite(pcb, (0, 0, -0.0006), (0.04, 0.04, 0.0012), 0.0002, 1); z = -0.0012
    haut = -0.0040; grave = haut - 0.00003; r = 0.00005
    def capot(points, bas, mat="AluBrosse", retrait=0.955):
        """Capot fraisé : le flanc, un chanfrein poli, puis le dessus brossé."""
        m.decoupe("Alu", points, "z", bas, haut + 0.0005); m.decoupe("Alu", [(x * (1 + retrait) / 2, y * (1 + retrait) / 2) for x, y in points], "z", haut + 0.0005, haut + 0.0002); m.decoupe(mat, [(x * retrait, y * retrait) for x, y in points], "z", haut + 0.0002, haut)
    if support == "A3":
        capot(arrondi(0.029, 0.029, 0.0016), z); bords = [(s * 0.0172, -0.012 + i * 0.0034) for s in (-1, 1) for i in range(8)]
        for i, (x, y) in enumerate(bords): cms(m, (x, y, z), 0.001, 0.0018, "Bronze" if i % 3 else "Puce")
    elif support == "A4":
        m.decoupe("Alu", arrondi(0.0365, 0.0215, 0.0012), "z", z, z - 0.0011); capot(arrondi(0.031, 0.031, 0.0018), z - 0.0002)
        for s in (-1, 1):
            for i in range(4): cms(m, (s * 0.0172, (13.2 + i * 1.7) * 0.001 * 0.98, z), 0.0016, 0.0009); cms(m, (s * 0.0172, -(13.2 + i * 1.7) * 0.001 * 0.98, z), 0.0016, 0.0009, "Puce")
            for i in range(9): cms(m, (-0.013 + i * 0.0032, s * 0.0176, z), 0.0018, 0.001, g.choice(("Bronze", "Bronze", "Puce")))
    elif support == "B5":
        # Araignée : huit pattes, et entre elles des creux où l'on voit les condensateurs
        c, q, d = 0.0186, 0.0139, 0.0036; pts = []
        for k in range(4):
            t = k * math.pi / 2; u = lambda x, y: (x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t))
            pts += [u(c, -0.0035), u(c, 0.0035), u(q, 0.0042), u(q, 0.0088), u(c, 0.0095), u(c, 0.0152), u(c - 0.0014, 0.0166), u(0.0152 + 0.0014, c - 0.0), u(0.0095, c), u(0.0088, q), u(0.0042, q), u(0.0035, c)][0:11]
        capot(pts, z)
        for k in range(4):
            t = k * math.pi / 2
            for s in (-1, 1):
                for i in range(2):
                    for j in range(3): x, y = 0.0158 + i * 0.0021, s * 0.0065 + (j - 1) * 0.0015; cms(m, (x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t), z), 0.0015 if k % 2 == 0 else 0.0009, 0.0009 if k % 2 == 0 else 0.0015, "Bronze" if (i + j) % 3 else "Puce")
    else:
        # Processeur de calcul : cadre de transport coloré, capot large, liseré doré
        teinte = ligne if ligne in ("Bronze", "Or", "Polaire") else "Bronze"; m.decoupe("Noir", arrondi(0.0398, 0.0398, 0.0012), "z", z, z - 0.0009)
        for s in (-1, 1): m.boite(teinte, (s * 0.0186, 0, z - 0.0013), (0.0022, 0.03, 0.0012), 0.0004); m.boite(teinte, (0, s * 0.0186, z - 0.0013), (0.03, 0.0022, 0.0012), 0.0004); [m.boite("Puce", (s * 0.0186, -0.0105 + i * 0.0015, z - 0.00193), (0.0014, 0.0006, 0.0001), 0) for i in range(15)]
        capot(arrondi(0.0345, 0.0345, 0.0032), z - 0.0006)
        for a, b in ((0.0305, 0.00025), (0.0295, 0.00012)): [m.boite(teinte if b > 0.0002 else "Puce", c, d, 0) for q in (-1, 1) for c, d in (((q * a / 2, 0, grave), (b, a - 0.004, r)), ((0, q * a / 2, grave), (a - 0.004, b, r)))]
        for sx in (-1, 1):
            for sy in (-1, 1): m.anneau(teinte, (sx * 0.0141, sy * 0.0141, grave), 0.0006, 0.0010, r, "z", 20)
    # Gravure laser
    encre = "Puce"; fin = 0.00005
    m.texte(encre, "NIVOR", (-0.0002, 0.0078, grave), 0.0052, relief=fin); m.texte(ligne, nom, (0, 0.0008, grave), 0.0078 if len(nom) < 5 else 0.0062, relief=fin)
    m.boite(ligne, (0, -0.0040, grave), (0.018, 0.00035, r), 0); m.texte(encre, support + "   2026", (-0.0035, -0.0063, grave), 0.0021, relief=fin); m.texte(encre, "%d%s%04d" % (24 + len(nom), "KXRT"[len(nom) % 4], g.randrange(10000)), (-0.0035, -0.0091, grave), 0.0017, relief=fin); m.lignes(encre, (-0.0022, -0.0111, grave), 0.0085, 1, 0.001, h=0.00025)
    datamatrix(m, (0.0088, -0.0083, grave), 0.0046, 12, g.randrange(999)); m.cyl("Or", (-0.0182, -0.0182, z - 0.00005), 0.0011, 0.0002, "z", 3)
    # Dessous doré
    for i in range(24):
        for j in range(24):
            if abs(i - 11.5) > 5 or abs(j - 11.5) > 5: m.boite("Or", (-0.0184 + i * 0.0016, -0.0184 + j * 0.0016, 0.00005), (0.001, 0.001, 0.0002), 0)


def refroidisseur(m, tours, hauteur=1.0, socle="Cuivre", ailettes="Alu", pale="Gris", eclaire=False, led="Led", sommet="NoirMetal", petit=False):
    m.led = led
    if tours == 0:
        m.cyl(socle, (0, 0, -0.003), 0.017, 0.006, "z", 40)
        for i in range(36):
            a = i * math.pi / 18; m.boite("Alu", (0.029 * math.cos(a), 0.029 * math.sin(a), -0.022), (0.026, 0.0012, 0.032), 0, rot=Matrix.Rotation(-a, 3, "Y"))
        m.cyl("Alu", (0, 0, -0.022), 0.017, 0.032, "z", 40)
        for a in (0.785, 2.356, 3.927, 5.498):
            x, y = 0.0565 * math.cos(a), 0.0565 * math.sin(a); m.boite("Noir", (x * 0.86, y * 0.86, -0.012), (0.03, 0.008, 0.005), 0.001, rot=Matrix.Rotation(-a, 3, "Y")); m.cyl("Noir", (x, y, -0.008), 0.005, 0.02, "z", 20); m.cyl("Acier", (x, y, -0.019), 0.0032, 0.003, "z", 12)
        m.tuyau("CableNoir", [(0.03, 0.03, -0.045), (0.045, 0.036, -0.03), (0.05, 0.02, -0.018), (0.046, 0.0, -0.012)], 0.0012); m.boite("Etiquette", (0.046, -0.004, -0.011), (0.0045, 0.01, 0.006), 0.0005)
        for a in range(4): t = a * math.pi / 2; m.boite("Etiquette", (0.044 * math.cos(t + 0.35), 0.044 * math.sin(t + 0.35), -0.0375), (0.0075, 0.0028, 0.0004), 0, rot=Matrix.Rotation(-t - 0.35, 3, "Y"))
        for i in range(36): t = (i + 0.5) * math.pi / 18; m.boite("Alu", (0.0235 * math.cos(t), 0.0235 * math.sin(t), -0.019), (0.0125, 0.0009, 0.024), 0, rot=Matrix.Rotation(-t, 3, "Y"))
        m.ventilateur((0, 0, -0.047), 0.08 if petit else 0.09, "z", -1, pales=7, epaisseur=0.018, pale=pale)
    else:
        m.boite("Cuivre", (0, 0, -0.004), (0.036, 0.036, 0.008), 0.001); m.boite("Alu", (0, 0, -0.012), (0.038, 0.04, 0.01), 0.002)
        for s in (-1, 1): m.boite("Acier", (0, s * 0.036, -0.009), (0.012, 0.036, 0.003), 0.0008); m.cyl("Acier", (0, s * 0.048, -0.013), 0.0032, 0.012, "z", 20); m.vis((0, s * 0.048, -0.019), 0.0052); [m.anneau("Alu", (0, s * 0.048, -0.0105 - k * 0.0018), 0.0036, 0.0046, 0.0007, "z", 18) for k in range(4)]
        n = int(34 * hauteur); fin = -0.036 - n * 0.0029; dec = 0.0 if tours == 1 else 0.036
        for cx in ((0.0,) if tours == 1 else (-dec, dec)):
            for i in range(n):
                # ailette estampée : bord d'attaque en dents, coins coupés, une sur deux légèrement plus courte
                d = 0.0022 if i % 2 else 0.0; bord = [(0.023 - d - (0.0034 if k % 2 else 0.0), -0.050 + k * 0.0125) for k in range(9)]; q = [(cx + u, v) for u, v in [(0.014, -0.059)] + bord + [(0.014, 0.059)]]; q += [(cx - (u - cx), v) for u, v in q[::-1]]
                m.decoupe(ailettes, q, "z", -0.036 - i * 0.0029, -0.0365 - i * 0.0029)
                for y in (-0.061, 0.061): m.boite(ailettes, (cx, y * 0.965, -0.0353 - i * 0.0029), (0.03, 0.0006, 0.0018), 0)
            for k, y in enumerate((-0.045, -0.026, 0.026, 0.045)):
                e = 0.012 * (-1) ** k; m.tuyau(socle, [(e * 0.4, y * 0.25, -0.01), (cx * 0.5 + e * 0.6, y * 0.6, -0.018), (cx + e, y, -0.032), (cx + e, y, fin + 0.001)], 0.003); m.cyl(socle, (cx + e, y, fin - 0.004), 0.003, 0.006, "z", 16, r2=0.0015)
            m.boite("AluBrosse" if sommet == "NoirMetal" and not eclaire else sommet, (cx, 0, fin), (0.05, 0.121, 0.004), 0.0015); [m.vis((cx + a * 0.019, b * 0.052, fin - 0.002), 0.0022) for a in (-1, 1) for b in (-1, 1)]; [m.boite("Puce", (cx, 0.034 + k * 0.004, fin - 0.0021), (0.03, 0.0012, 0.0004), 0.0001, 1) for k in range(3)]; m.texte("Etiquette" if sommet != "Blanc" else "Puce", "BRISE", (cx, 0, fin - 0.0022), 0.013)
            if eclaire: m.boite(m.led, (cx, -0.018, fin - 0.0023), (0.03, 0.0016, 0.0005), 0)
            # capot : gorge fraisée, plaque en retrait et bagues serties au passage des caloducs
            for s in (-1, 1): m.boite("Puce", (cx + s * 0.0215, 0, fin - 0.0021), (0.0007, 0.104, 0.0003), 0); m.boite("Puce", (cx, s * 0.0565, fin - 0.0021), (0.038, 0.0007, 0.0003), 0)
            for k, y in enumerate((-0.045, -0.026, 0.026, 0.045)): m.anneau("Acier", (cx + 0.012 * (-1) ** k, y, fin - 0.0022), 0.0030, 0.0044, 0.0008, "z", 20)
            m.lignes("Etiquette" if sommet != "Blanc" else "Puce", (cx, 0.0135, fin - 0.0021), 0.02, 2, 0.0022, h=0.0005)
        # semelle : plaque polie, ressorts, câble du ventilateur jusqu'à sa prise
        for a in (-1, 1): [m.vis((a * 0.0155, b * 0.0165, -0.0172), 0.0017) for b in (-1, 1)]
        xc = 0.036 if tours == 1 else dec + 0.036; m.tuyau("CableNoir", [(xc, -0.052, (fin - 0.036) / 2), (xc + 0.004, -0.062, -0.052), (xc - 0.006, -0.066, -0.026), (xc - 0.016, -0.062, -0.012)], 0.0014); m.boite("Puce", (xc - 0.018, -0.0605, -0.0105), (0.0104, 0.0045, 0.006), 0.0005)
        mil = (fin - 0.036) / 2 - 0.002
        for y in (-0.04, 0.04): m.tuyau("Acier", [(0.05 if tours == 1 else 0.086, y * 1.38, mil - 0.03), (0.03 if tours == 1 else 0.066, y * 1.52, mil - 0.02), (0.03 if tours == 1 else 0.066, y * 1.52, mil + 0.02), (0.05 if tours == 1 else 0.086, y * 1.38, mil + 0.03)], 0.0009)
        m.ventilateur((0.036 if tours == 1 else 0, 0, mil), min(0.118, -fin - 0.024), "x", 1, led=eclaire, epaisseur=0.023, pale=pale)
        if tours == 2: m.ventilateur((dec + 0.036, 0, mil), min(0.118, -fin - 0.024), "x", 1, led=eclaire, epaisseur=0.023, pale=pale)


def watercooling(m, corps="NoirMetal", tuyaux="Caoutchouc", pale="Gris", led="Led", acc="Alu", ecran=None, epais=0.024):
    """Pompe sur le processeur, radiateur de 240 mm sous le toit du boîtier. L'origine est le processeur, à 103 mm du toit."""
    m.led = led; haut = 0.098; xr = 0.075; zr = -0.108; lr, pr = 0.272, 0.114
    # pompe : semelle de cuivre, corps tourné, tête lumineuse ou écran
    m.cyl("Cuivre", (0, 0, -0.002), 0.026, 0.004, "z", 48); m.boite(corps, (0, 0, -0.009), (0.066, 0.066, 0.011), 0.008, 4); m.cyl(corps, (0, 0, -0.026), 0.032, 0.026, "z", 64, biseau=0.002); m.anneau(acc, (0, 0, -0.037), 0.0315, 0.0335, 0.005, "z", 64)
    for a in (-1, 1):
        for b in (-1, 1): m.boite(acc, (a * 0.034, b * 0.034, -0.008), (0.016, 0.016, 0.004), 0.003, 3); m.cyl("Acier", (a * 0.04, b * 0.04, -0.012), 0.0042, 0.008, "z", 20, biseau=0.0008); m.vis((a * 0.04, b * 0.04, -0.016), 0.003)
    m.cyl("Laque", (0, 0, -0.0398), 0.0305, 0.002, "z", 64)
    if ecran:
        m.anneau(m.led, (0, 0, -0.041), 0.0255, 0.0275, 0.0008, "z", 64); m.texte(m.led, ecran, (0, 0.002, -0.0409), 0.018, relief=0.0002); m.texte("Etiquette", "BANQUISE", (0, -0.0125, -0.0409), 0.0052, relief=0.0002); [m.boite(m.led, (-0.0105 + i * 0.003, 0.0165, -0.0409), (0.0018, 0.002 + 0.0035 * abs(math.sin(i * 1.3)), 0.0003), 0) for i in range(8)]
    else:
        for i in range(3): m.anneau(m.led, (0, 0, -0.041), 0.026 - i * 0.0065, 0.0272 - i * 0.0065, 0.0008, "z", 64)
        m.texte("Etiquette", "B", (0, 0, -0.0409), 0.012, relief=0.0002)
    # radiateur : deux collecteurs, ailettes plissées entre des tubes plats
    yr = haut - epais / 2
    for a in (-1, 1): m.boite(corps, (xr + a * (lr / 2 - 0.009), yr, zr), (0.018, epais, pr), 0.003, 3); m.boite(corps, (xr, yr, zr + a * (pr / 2 - 0.002)), (lr - 0.03, epais, 0.004), 0.001)
    for i in range(9): m.boite("Puce", (xr, yr, zr - pr / 2 + 0.009 + i * (pr - 0.018) / 8), (lr - 0.034, epais - 0.003, 0.0022), 0)
    n = 78
    for i in range(n): m.boite("Gris" if corps != "Blanc" else "Etiquette", (xr - lr / 2 + 0.02 + i * (lr - 0.04) / (n - 1), yr, zr), (0.0005, epais - 0.004, pr - 0.01), 0)
    m.texte("Etiquette" if corps != "Blanc" else "Puce", "BANQUISE", (xr, yr, zr - pr / 2 - 0.0002), 0.013, relief=0.0002)
    for a in (-1, 1): m.ventilateur((xr + a * 0.0595, haut - epais - 0.0125, zr), 0.115, "y", -1, led=True, cadre="Blanc" if corps == "Blanc" else "Noir", pale=pale)
    # tuyaux gainés, raccords coudés
    for i, z in enumerate((zr + 0.02, zr - 0.02)):
        x = xr + lr / 2 - 0.009; m.cyl(acc, (x, yr - epais / 2 - 0.006, z), 0.0085, 0.014, "y", 28, biseau=0.0012); m.cyl(acc, (0.030, 0.012 - i * 0.024, -0.026), 0.0075, 0.02, "x", 28, biseau=0.0012)
        m.tuyau(tuyaux, [(0.038, 0.012 - i * 0.024, -0.026), (0.085 + i * 0.018, 0.004 - i * 0.03, -0.060 - i * 0.010), (x - 0.02 + i * 0.012, -0.012 - i * 0.022, zr + 0.026 - i * 0.03), (x, yr - epais / 2 - 0.012, z)], 0.0062)
        m.tresse("Gris" if tuyaux != "Blanc" else "Alu", 0.0064)
        for k in range(3): m.anneau("Puce", (x, yr - epais / 2 - 0.004 - k * 0.0032, z), 0.0084, 0.0088, 0.0008, "y", 28); m.anneau("Puce", (0.0245 + k * 0.0045, 0.012 - i * 0.024, -0.026), 0.0074, 0.0078, 0.0009, "x", 28)
    for a in (-1, 1): m.vis((xr + a * (lr / 2 - 0.0085), yr + epais * 0.22, zr - pr / 2), 0.003); m.vis((xr + a * (lr / 2 - 0.0085), yr - epais * 0.22, zr - pr / 2), 0.003)
    m.cyl(acc, (xr - lr / 2, yr, zr + 0.03), 0.0058, 0.003, "x", 24, biseau=0.0006); m.boite("Puce", (xr - lr / 2 - 0.0016, yr, zr + 0.03), (0.0004, 0.0070, 0.0013), 0)
    for k in range(40): t = k * math.pi / 20; m.boite("Puce", (0.0321 * math.cos(t), 0.0321 * math.sin(t), -0.0245), (0.0006, 0.0014, 0.014), 0, rot=Matrix.Rotation(-t, 3, "Y"))
    m.tuyau("CableNoir", [(-0.030, -0.010, -0.018), (-0.044, -0.018, -0.016), (-0.050, -0.034, -0.010)], 0.0013); m.boite("Puce", (-0.0505, -0.038, -0.009), (0.0104, 0.008, 0.005), 0.0005)


def memoire(m, n, h=0.032, coque=None, acc="Alu", eclaire=False, pas=0.0095, pcb="CircuitVert", led="Led"):
    """Barrettes : puces nues et étiquette, ou dissipateur en deux plaques fraisées sous une barre de lumière."""
    m.led = led; L = 0.133; ddr = "DDR5" if pas > 0.01 else "DDR4" if h > 0.031 else "DDR3"
    encre = "Puce" if coque in ("Blanc", "Glace", "Or", "Alu") else "Etiquette"; forme = {"NoirMetal": 1, "Blanc": 2, "Nuit": 1, "Laque": 0, "Or": 2, "Bronze": 0, "Violet": 1, "Glace": 3, "Polaire": 3}.get(coque, 0)
    for i in range(n):
        x = i * pas; m.boite(pcb, (x, 0, -h * 0.5 if coque is None else -h * 0.42), (0.0013, L, h if coque is None else h * 0.84), 0.0002, 1)
        for j in range(60):
            y = -0.0625 + j * 0.00212
            if abs(y - 0.0095) > 0.0018: [m.boite("Or", (x + s * 0.0007, y, -0.0021), (0.0002, 0.0013, 0.0032), 0) for s in (-1, 1)]
        m.boite("Puce", (x, 0.0095, -0.0018), (0.0021, 0.0022, 0.0042), 0)                                   # détrompeur
        for s in (-1, 1): [m.cyl("Puce", (x, s * (L / 2 - 0.0002), -0.012 - k * 0.006), 0.0012, 0.0016, "x", 12) for k in range(1)]; [m.boite("Bronze" if j % 4 else "Puce", (x + s * 0.0009, -0.058 + j * 0.0044, -0.0056), (0.0006, 0.0016, 0.0009), 0) for j in range(27)]
        if coque is None:
            for s in (-1, 1):
                for j in range(8):
                    y = -0.0545 + j * 0.0154 + (0.002 if j > 3 else 0); m.boite("Puce", (x + s * 0.0012, y, -0.017), (0.0011, 0.0095, 0.0125), 0.00025)
                    [m.boite("Alu", (x + s * 0.0008, y + t * 0.005, -0.0125 - k * 0.0018), (0.0004, 0.0008, 0.0006), 0) for t in (-1, 1) for k in range(6)]; m.cyl("Gris", (x + s * 0.00177, y - 0.0036, -0.0219), 0.0005, 0.0001, "x", 10)
                    for k in range(3): m.boite("Gris", (x + s * 0.00178, y, -0.0135 - k * 0.0022), (0.0001, 0.0052 - k * 0.001, 0.0005), 0)
            for j in range(16): m.boite("Bronze", (x + 0.0009, -0.057 + j * 0.0076, -0.0265), (0.0006, 0.0018, 0.0009), 0)
            m.boite("Puce", (x + 0.0011, 0.0022, -0.0255), (0.0009, 0.005, 0.003), 0.0001)
            m.boite("Etiquette", (x + 0.0019, 0.0125, -0.0182), (0.0002, 0.05, 0.0135), 0); m.boite("Bleu", (x + 0.00202, 0.0345, -0.0182), (0.0002, 0.006, 0.0135), 0)
            m.texte("Puce", "LUMEN", (x + 0.0021, 0.0275, -0.0182), 0.0033, "x", 0.00005); m.texte("Bleu", ddr, (x + 0.0021, 0.0222, -0.0182), 0.0033, "x", 0.00005)
            for j in range(18): m.boite("Puce", (x + 0.0021, -0.009 + j * 0.0011, -0.0212), (0.0001, 0.0004 + 0.0003 * (j * 7 % 3 == 0), 0.0036), 0)
            for k in range(3): m.boite("Puce", (x + 0.0021, 0.0168 - k * 0.0014, -0.0182), (0.0001, 0.0005, 0.0095 - k * 0.002), 0)
            continue
        # Dissipateur : silhouette découpée, plaque de dessus, rainures
        z0, z1 = -0.0075, -h + 0.0035; y0 = L / 2 - 0.0012; e = 0.004
        ligne = {0: [(-y0, z1 + 0.004), (-y0 + 0.006, z1), (-0.018, z1), (-0.012, z1 + 0.0035), (0.012, z1 + 0.0035), (0.018, z1), (y0 - 0.006, z1), (y0, z1 + 0.004)],
                 1: [(-y0, z1 + 0.007), (-0.044, z1), (-0.012, z1), (-0.004, z1 + 0.004), (0.036, z1 + 0.004), (0.044, z1), (y0 - 0.004, z1), (y0, z1 + 0.003)],
                 2: [(-y0, z1), (-0.03, z1), (-0.024, z1 + 0.0028), (0.024, z1 + 0.0028), (0.03, z1), (y0, z1)],
                 3: [(-y0, z1 + 0.003)] + [(-y0 + (k + 0.5) * 2 * y0 / 9, z1 + (0.0 if k % 2 else 0.0045)) for k in range(9)] + [(y0, z1 + 0.003)]}[forme]
        def plaque(mat, pts, xa, xb):
            """Contour (y, z) découpé puis couché : « decoupe » compte en (z, y)."""
            m.decoupe(mat, [(zz, yy) for yy, zz in pts], "x", xa, xb)
        bas = [(y0, z0 - 0.002), (y0 - 0.003, z0), (0.02, z0), (0.016, z0 - 0.0016), (0.003, z0 - 0.0016), (-0.001, z0), (-y0 + 0.003, z0), (-y0, z0 - 0.002)]; mil = (z0 + z1) / 2 + 0.0012
        for s in (-1, 1):
            plaque(coque, ligne + bas, x + s * 0.0016, x + s * 0.0030); m.boite("Puce", (x + s * 0.0011, 0, mil), (0.001, L - 0.008, (z0 - z1) * 0.7), 0)
            # Plaque rapportée, en biais, posée sur la première
            t = 0.0065; dessus = [(-0.047, mil + t), (-0.050, mil - t * 0.6), (-0.045, mil - t), (0.020, mil - t), (0.031, mil + t)] if forme != 2 else [(-0.050, mil + t), (-0.050, mil - t), (0.026, mil - t), (0.026, mil + t)]
            plaque(coque if coque in ("Laque", "Or", "Polaire", "Glace") else "NoirMetal" if coque not in ("NoirMetal", "Blanc") else "Gris" if coque == "NoirMetal" else "Alu", [(yy * s, zz) for yy, zz in dessus], x + s * 0.0030, x + s * 0.0036)
            for k in range(7): yy = s * (0.036 + k * 0.0036); m.boite("Puce", (x + s * 0.0030, yy, mil + 0.0003), (0.0003, 0.0014, (z0 - z1) * 0.42 - abs(k - 3) * 0.0012), 0); m.boite(acc, (x + s * 0.00303, yy + 0.0009, mil + 0.0003), (0.0003, 0.0003, (z0 - z1) * 0.42 - abs(k - 3) * 0.0012), 0)
            m.boite(acc, (x + s * 0.0037, s * -0.012, mil + t * 0.78), (0.0003, 0.066, 0.0005), 0)
            for yy in (-0.056, 0.0625 - 0.0015): m.cyl("Acier", (x + s * 0.0031, yy * s, z0 - 0.0035), 0.0013, 0.0004, "x", 18); m.cyl("Puce", (x + s * 0.00332, yy * s, z0 - 0.0035), 0.0007, 0.0002, "x", 6)
        nuit = "Etiquette" if coque not in ("Blanc", "Glace", "Or") else "Puce"
        m.texte(nuit, "LUMEN", (x + 0.0038, -0.0255, mil - 0.0006), 0.0040, "x", 0.00008); m.texte(nuit, ddr, (x + 0.0038, -0.0335, mil - 0.0006), 0.0042, "x", 0.00008); m.lignes(nuit, (x + 0.0038, -0.0385, mil - 0.0006), 0.010, 2, 0.0016, "x", 1, h=0.0004)
        # Barre de lumière dépolie, ses embouts et ses crans
        if eclaire:
            m.boite("Noir", (x, 0, z1 + 0.0012), (0.0032, L - 0.006, 0.005), 0.0005); m.boite(m.led, (x, 0, -h + 0.0008), (0.0044, L - 0.012, 0.0034), 0.0012, 3)
            for s in (-1, 1): m.boite(coque, (x, s * (L / 2 - 0.0042), -h + 0.0014), (0.0058, 0.0062, 0.0042), 0.0008)
            for k in range(1, 4): m.boite(coque, (x, -L / 2 + k * L / 4, -h + 0.0018), (0.0056, 0.0018, 0.0036), 0.0004)
        else:
            for s in (-1, 1): [m.boite(coque, (x + s * 0.0023, -0.052 + k * 0.0104, z1 - 0.0011), (0.0012, 0.0078, 0.003), 0.0003) for k in range(11)]
            m.boite(acc, (x, 0, z1 + 0.0004), (0.0034, L - 0.016, 0.0012), 0.0003)


def stockage(m, go, radiateur=None, acc="Bleu"):
    """Barrette M.2 : l'origine est le connecteur ; elle part vers +X. Puces apparentes, ou radiateur fraisé."""
    import random; g = random.Random(go); m.boite("CircuitNoir", (0.04, 0, -0.0005), (0.08, 0.022, 0.001), 0.0002, 1)
    for j in range(34):
        if not 22 < j < 27: [m.boite("Or", (0.0021, -0.0097 + j * 0.000585, -0.0005 + s * 0.00052), (0.0036, 0.00036, 0.0001), 0) for s in (-1, 1)]
    m.boite("Puce", (0.0012, 0.0048, -0.0005), (0.0032, 0.0016, 0.00125), 0); m.anneau("Or", (0.0795, 0, -0.00055), 0.0021, 0.0038, 0.0011, "z", 28)
    def petits(n, x0, x1):
        for _ in range(n): x, y = g.uniform(x0, x1), g.choice((-1, 1)) * g.uniform(0.0086, 0.0101); cms(m, (x, y, -0.001), *g.choice(((0.0014, 0.0007), (0.0007, 0.0013))), g.choice(("Bronze", "Puce", "Bronze")), 0.0006)
    if radiateur is None:
        petits(34, 0.007, 0.074)
        m.boite("Alu", (0.0165, 0, -0.0017), (0.0118, 0.0135, 0.0014), 0.0004); m.boite("Puce", (0.0165, 0, -0.00245), (0.0096, 0.0112, 0.0001), 0); m.texte("Etiquette", "GX%d" % (len(str(go))), (0.0165, 0.0018, -0.0025), 0.0028, relief=0.00004); m.lignes("Gris", (0.0165, -0.0014, -0.0025), 0.0075, 3, 0.0011, h=0.0003)   # contrôleur
        m.puce((0.0275, 0.0035, -0.001), 0.0075, 0.0105, 0.0011, 4, False)
        for x in (0.0415, 0.0605): m.boite("Puce", (x, 0, -0.0018), (0.0155, 0.0175, 0.0016), 0.0003); [m.boite("Alu", (x + s * 0.0079, -0.0075 + k * 0.0015, -0.0012), (0.0006, 0.0006, 0.0004), 0) for s in (-1, 1) for k in range(11)]
        for k, (y, a, b) in enumerate(((-0.0045, 0.003, 0.002), (-0.0085, 0.0022, 0.0022))): m.boite("Gris", (0.0285, y, -0.0016), (a, b, 0.0012), 0.0002)
        m.boite("Etiquette", (0.051, 0, -0.0027), (0.0375, 0.0165, 0.00015), 0); m.boite(acc, (0.0335, 0, -0.0028), (0.0025, 0.0165, 0.0001), 0); m.texte(acc, "GALET", (0.0432, 0.0045, -0.0029), 0.0042, relief=0.00005); m.texte("Puce", "%d Go" % go if go < 1000 else "%d To" % (go // 1000), (0.0602, 0.0045, -0.0029), 0.0040, relief=0.00005)
        m.lignes("Puce", (0.0445, 0.0004, -0.0029), 0.016, 4, 0.0013, h=0.0004); m.code_barres((0.0605, -0.0022, -0.0029), 0.012, 0.0036, graine=go); datamatrix(m, (0.0385, -0.0063, -0.0029), 0.0028, 8, go)
        for k in range(4): m.anneau("Puce", (0.0445 + k * 0.0042, -0.0066, -0.00287), 0.0010, 0.0013, 0.00005, "z", 14)
    else:
        petits(12, 0.006, 0.075); lam = radiateur if radiateur not in ("Glace",) else "Glace"
        m.boite("NoirMetal" if radiateur != "NoirMetal" else "Gris", (0.041, 0, -0.0022), (0.0705, 0.0232, 0.0022), 0.0005); m.boite("Bleu" if acc == "Alu" else "Gris", (0.041, 0, -0.0035), (0.068, 0.0212, 0.0004), 0)   # berceau et coussin thermique
        # Bloc fraisé : plateau gravé à gauche, ailettes coupées en biais à droite
        plateau = [(0.0065, -0.0112), (0.0425, -0.0112), (0.0335, 0.0112), (0.0065, 0.0112)]; m.decoupe(lam, plateau, "z", -0.0036, -0.0082); m.decoupe(lam, [(0.0072 + (x - 0.0065) * 0.965, y * 0.94) for x, y in plateau], "z", -0.0082, -0.0085)
        m.boite(lam, (0.056, 0, -0.0042), (0.0405, 0.0225, 0.0014), 0.0002)
        for i in range(10): x = 0.0405 + i * 0.0031; m.decoupe(lam, [(x + 0.0032, -0.0112), (x + 0.0046, -0.0112), (x - 0.0044, 0.0112), (x - 0.0058, 0.0112)], "z", -0.0049, -0.0085)
        m.decoupe(acc, [(0.0436, -0.0112), (0.0443, -0.0112), (0.0353, 0.0112), (0.0346, 0.0112)], "z", -0.0049, -0.0088)
        for x, y in ((0.0098, 0.0085), (0.0098, -0.0085), (0.0722, 0.0078)): m.vis((x, y, -0.0085 if x < 0.05 else -0.0050), 0.0014)
        clair = lam in ("Blanc", "Or", "Glace"); m.texte(acc if acc not in ("Puce", "Laque") or not clair else "Puce", "GALET", (0.0222, 0.0030, -0.00855), 0.0066, relief=0.00008); m.texte("Puce" if clair else "Etiquette", "%d To" % (go // 1000), (0.0215, -0.0038, -0.00855), 0.0044, relief=0.00008); m.boite(acc, (0.0215, -0.0003, -0.00855), (0.017, 0.00035, 0.0001), 0); m.lignes("Puce" if clair else "Gris", (0.0215, -0.0078, -0.00855), 0.013, 1, 0.001, h=0.0003)
        for s in (-1, 1): m.boite("Acier", (0.030, s * 0.0118, -0.0036), (0.009, 0.0006, 0.0034), 0.0002); m.boite("Acier", (0.064, s * 0.0118, -0.0036), (0.009, 0.0006, 0.0034), 0.0002)   # clips
    m.cyl("Acier", (0.0795, 0, -0.0016), 0.0031, 0.0012, "z", 20, biseau=0.0002); m.boite("Puce", (0.0795, 0, -0.00222), (0.0038, 0.0006, 0.0001), 0); m.boite("Puce", (0.0795, 0, -0.00222), (0.0006, 0.0038, 0.0001), 0)


def carte_graphique(m, nom, L, ep, P, n, acc="Bleu", coque="Noir", rang=1, pcb="CircuitNoir", led="Led", soufflante=False, style=None, marque="ORÉA"):
    """rang 0 : carte nue ; 1 : avec plaque arrière et éclairage ; 2 : anneaux lumineux."""
    m.led = led
    z0 = -0.012; zc = z0 - P / 2; bas = -ep
    m.boite(pcb, (L / 2, 0, zc + 0.002), (L - 0.004, 0.0016, P - 0.002), 0.0003, 1); m.boite("Or", (0.092, 0, -0.0045), (0.084, 0.0016, 0.011), 0)
    if rang: m.boite("NoirMetal" if coque != "Blanc" else "Blanc", (L / 2 + 0.002, 0.0035, zc), (L - 0.004, 0.0028, P), 0.001)        # plaque arrière
    if rang:
        dos = "NoirMetal" if coque != "Blanc" else "Blanc"; lx = min(0.062, L * 0.24); mx = L * 0.78
        m.boite("Puce", (mx, 0.0050, zc), (lx, 0.0003, P * 0.66), 0); m.maille("Gris" if coque != "Blanc" else "Alu", (mx, 0.0054, zc), (lx, P * 0.66), 0.0062, 0.0014, 0.0009, "y")
        for q in (-1, 1): m.boite(dos, (mx + q * lx / 2, 0.0055, zc), (0.0022, 0.0014, P * 0.68), 0.0004); m.boite(dos, (mx, 0.0055, zc + q * P * 0.33), (lx + 0.002, 0.0014, 0.0022), 0.0004)
        # filets en biais et trait de couleur
        for k in range(5): m.boite(acc if k == 2 else "Gris", (L * 0.565 + k * 0.0042, 0.0050, zc), (0.0011, 0.0004, P * 0.86), 0, rot=Matrix.Rotation(0.32, 3, "Z"))
        for q in (-1, 1): m.boite("Gris", (L * 0.28, 0.0050, zc + q * P * 0.36), (L * 0.40, 0.0004, 0.0008), 0)
        # cadre de maintien derrière la puce graphique et son étiquette de série
        for q in (-1, 1): m.boite("Acier", (L * 0.4 + q * 0.034, 0.0052, zc), (0.0034, 0.0008, 0.050), 0.0003); m.boite("Acier", (L * 0.4, 0.0052, zc + q * 0.026), (0.066, 0.0008, 0.0034), 0.0003)
        m.boite("Etiquette", (0.036, 0.00505, zc - P * 0.24), (0.034, 0.0002, 0.015), 0); [m.boite("Puce", (0.0225 + i * 0.0014, 0.0052, zc - P * 0.24 + 0.0015), (0.0005 + 0.0004 * (i * 5 % 3 == 0), 0.0002, 0.0062), 0) for i in range(20)]; m.boite("Puce", (0.034, 0.0052, zc - P * 0.24 - 0.0045), (0.024, 0.0002, 0.0008), 0)
        m.texte("Etiquette" if coque != "Blanc" else "Puce", marque, (L * 0.4, 0.0050, zc), P * 0.26, "y", 0.0002)
        for x in (0.02, L * 0.35, L * 0.62, L - 0.014):
            for z in (-1, 1): m.vis((x, 0.0049, zc + z * P * 0.42), 0.0026, "y", 1)
        for x in (-1, 1):
            for z in (-1, 1): m.vis((L * 0.4 + x * 0.034, 0.0049, zc + z * 0.026), 0.0034, "y", 1)
    else:
        # carte nue : le dos montre le circuit, les soudures et la croix de maintien
        import random; g = random.Random(int(L * 1000))
        for _ in range(90): m.boite(g.choice(("Bronze", "Puce", "Alu")), (g.uniform(0.012, L - 0.01), 0.0012, zc + g.uniform(-0.42, 0.42) * P), (0.0018, 0.0008, 0.001), 0)
        for a in (0.785, -0.785): m.boite("Acier", (L * 0.42, 0.0022, zc), (0.062, 0.002, 0.006), 0.0006, rot=Matrix.Rotation(a, 3, "Z"))
        for x in (-1, 1):
            for z in (-1, 1): m.vis((L * 0.42 + x * 0.02, 0.0032, zc + z * 0.02), 0.003, "y", 1)
    nb = int((L - 0.02) / 0.0034)                                                                             # radiateur
    for i in range(nb): m.boite("Alu", (0.012 + i * 0.0034, bas * 0.5 + 0.001, zc), (0.0005, ep * 0.6, P - 0.01), 0)
    for k in range(min(4, rang + n)): m.tuyau("Cuivre", [(0.02, bas * 0.45, z0 - P + 0.006 + k * 0.006), (L * 0.5, bas * 0.4, z0 - P + 0.003 + k * 0.006), (L - 0.012, bas * 0.45, z0 - P + 0.006 + k * 0.006)], 0.0028)
    for s in (-1, 1): m.boite("Alu", (L / 2, bas * 0.24, zc + s * (P / 2 - 0.0052)), (L - 0.03, 0.0012, 0.0008), 0.0002); m.boite("Alu", (L / 2, bas * 0.66, zc + s * (P / 2 - 0.0052)), (L - 0.03, 0.0012, 0.0008), 0.0002)
    m.boite("NoirMetal", (L * 0.42, bas * 0.12, zc), (min(0.09, L * 0.44), 0.0024, P * 0.78), 0.0006)                            # semelle
    for i in range(int(L / 0.024) - 1):                                                                           # bobines et condensateurs au bord du circuit
        x = 0.02 + i * 0.024
        if abs(x - L * 0.82) > 0.026: m.boite("Ferrite", (x, -0.0036, z0 - P + 0.0062), (0.0068, 0.0052, 0.0068), 0.0006); m.cyl("Alu", (x + 0.0085, -0.0040, z0 - P + 0.0050), 0.0024, 0.0064, "y", 14, biseau=0.0003); m.cyl("Alu", (x + 0.0145, -0.0040, z0 - P + 0.0050), 0.0024, 0.0064, "y", 14, biseau=0.0003)
    # coque autour des ventilateurs (face vers -Y)
    d = min(P * 0.88, (L - 0.012) / n * 0.94); yf = bas + 0.006
    if style == "passive":
        # accélérateur sans ventilateur : un bloc d'ailettes dorées sous un capot ajouré
        m.boite(coque, (L / 2, yf + 0.004, zc), (L, 0.004, P), 0.0015)
        for i in range(int(P / 0.0042)): m.boite(acc, (L * 0.5, bas + 0.003, zc - P / 2 + 0.004 + i * 0.0042), (L * 0.9, 0.013, 0.0012), 0)
        for x in (0.0, 0.5, 1.0): m.boite(coque, (0.01 + x * (L - 0.02), bas + 0.002, zc), (0.02, 0.017, P), 0.003, 3)
        m.boite("Laque", (L * 0.5, bas - 0.0062, zc), (0.07, 0.002, P * 0.42), 0.002); m.texte(acc, nom.split()[-1], (L * 0.5, bas - 0.0076, zc), 0.026, "-y"); m.anneau(m.led, (L * 0.5, bas - 0.0066, zc), 0.031, 0.0325, 0.0014, "y", 64); n = 0
    for s in (-1, 1) if n else (): m.boite(coque, (L / 2, yf, zc + s * (P / 2 - (P - d) / 4 + 0.001)), (L, 0.013, (P - d) / 2 + 0.002), 0.003, 3)
    if style == "facettes":
        # plaques taillées en biais entre les ventilateurs, coupées d'un trait de lumière
        for i in range(1, n):
            x = 0.006 + (L - 0.012) * i / n; sens = 1 if i % 2 else -1; tour = Matrix.Rotation(sens * 0.36, 3, "Z")
            m.boite(coque, (x, bas - 0.0012, zc), (0.024, 0.006, P * 1.0), 0.0018, 2, rot=tour); m.boite(m.led, (x, bas - 0.0046, zc), (0.0026, 0.0012, P * 0.92), 0.0004, 1, rot=tour)
            for k in (-1, 1): m.boite("Gris" if coque == "Blanc" else acc, (x + k * 0.0075, bas - 0.0046, zc), (0.0012, 0.0008, P * 0.8), 0.0002, 1, rot=tour)
        for s in (-1, 1):
            # joues biseautées aux deux bouts, avec leur ouïe
            m.boite(coque, (L / 2 + s * (L / 2 - 0.007), bas - 0.0012, zc), (0.014, 0.006, P), 0.002, 1); m.boite(m.led, (L / 2 + s * (L / 2 - 0.007), bas - 0.0046, zc), (0.0022, 0.0012, P * 0.5), 0.0004, 1)
            for k in range(3): m.boite("Puce", (L / 2 + s * (L / 2 - 0.007), bas - 0.0044, zc + s * P * (0.32 + k * 0.05)), (0.009, 0.0006, 0.0024), 0.0002, 1)
    if style == "epure":
        # dessin sobre : cadre d'aluminium brossé, ailettes en V au centre
        for s in (-1, 1): m.boite("AluBrosse", (L / 2, bas - 0.0012, zc + s * (P / 2 - 0.003)), (L, 0.006, 0.006), 0.0015, 3); m.boite("AluBrosse", (L / 2 + s * (L / 2 - 0.003), bas - 0.0012, zc), (0.006, 0.006, P), 0.0015, 3)
        for s in (-1, 1): m.boite("AluBrosse", (L / 2, bas - 0.0014, zc), (P * 1.18, 0.006, 0.006), 0.0015, 3, rot=Matrix.Rotation(s * 1.06, 3, "Z"))
        for i in range(16): m.boite(coque, (L / 2, bas + 0.001, zc - P * 0.4 + i * P * 0.8 / 15), (abs(i - 7.5) / 7.5 * P * 0.5 + 0.004, 0.006, 0.0012), 0)
    if style == "ecran":
        # petit écran sur la tranche visible
        zt0 = z0 - P; m.boite("Laque", (L * 0.52, bas * 0.5, zt0 - 0.0036), (0.074, ep * 0.52, 0.0025), 0.0012); m.texte(m.led, "62°  %s" % nom.split()[0], (L * 0.52, bas * 0.44, zt0 - 0.005), ep * 0.24); [m.boite(m.led, (L * 0.52 - 0.028 + i * 0.004, bas * 0.68, zt0 - 0.005), (0.0026, ep * (0.03 + 0.09 * abs(math.sin(i * 1.1))), 0.0002), 0) for i in range(15)]
    if style in ("glacier", "aurore"):
        # crête enneigée le long de la tranche visible, sous une aurore
        zt0 = z0 - P; m.boite("Nuit" if style == "aurore" else coque, (L * 0.62, bas * 0.5, zt0 - 0.0034), (L * 0.68, ep * 0.86, 0.003), 0.0012); u0, u1 = L * 0.3, L * 0.94; y0 = bas * 0.9
        m.aurore(u0, u1, bas * 0.56, ep * 0.07, ep * 0.2, "z", zt0 - 0.0053, ("LedCyan", "Led") if style == "glacier" else ("LedVerte", "LedCyan", "LedViolette"), 64)
        m.montagnes("Glace" if style == "glacier" else "Bleu", u0, u1, y0, bas * 0.78, bas * 0.34, "z", zt0 - 0.0072, zt0 - 0.0058, 12, "Neige", 21); m.montagnes("Givre" if style == "glacier" else "Laque", u0, u1, y0, bas * 0.86, bas * 0.64, "z", zt0 - 0.0092, zt0 - 0.0078, 21, None, 27)
        for i in range(1, max(n, 1)):
            # éclats taillés entre les ventilateurs
            x = 0.006 + (L - 0.012) * i / n
            for k, (dx, h) in enumerate(((-0.012, 0.6), (0.0, 1.0), (0.012, 0.72))): m.boite("Glace" if style == "glacier" else "Nuit", (x + dx, bas - 0.0012, zc + (k - 1) * P * 0.08), (0.0095, 0.006, P * h), 0.0022, 1, rot=Matrix.Rotation(0.16 * (k - 1), 3, "Y")); m.boite(m.led, (x + dx * 0.5, bas - 0.0038, zc), (0.0014, 0.0012, P * 0.7), 0.0003, 1)
    m.boite(coque, (0.004, yf, zc), (0.008, 0.013, P), 0.002); m.boite(coque, (L - 0.004, yf, zc), (0.008, 0.013, P), 0.002)
    if soufflante:
        # carte de calcul : coque pleine, une seule turbine au bout, rainures
        m.boite(coque, (L * 0.4, yf, zc), (L * 0.78, 0.014, P), 0.003); m.texte(acc, "ORÉA PRO", (L * 0.4, bas - 0.0012, zc), 0.022, "-y")
        for i in range(12): m.boite("Puce", (L * 0.1 + i * L * 0.052, bas - 0.0003, zc + P * 0.36), (L * 0.03, 0.001, 0.0035), 0); m.boite(acc, (L * 0.1 + i * L * 0.052, bas - 0.0003, zc - P * 0.36), (L * 0.03, 0.001, 0.0012), 0)
        m.ventilateur((L - d * 0.0 - P * 0.36, yf - 0.001, zc), min(P * 0.62, L * 0.2 * 1.6), "y", -1, pales=19, epaisseur=0.012, carre=False, cadre="Puce"); n = 0
    for i in range(n):
        cx = 0.006 + (L - 0.012) * (i + 0.5) / n
        m.ventilateur((cx, yf, zc), d, "y", -1, pales=11, epaisseur=0.012, carre=False, led=rang == 2, cadre="NoirMetal", pale="Gris" if coque != "Blanc" else "Blanc")
        if i:
            for s in (-1, 1): m.boite(coque, (cx - (L - 0.012) / n / 2, yf, zc + s * d * 0.34), (d * 0.34, 0.012, d * 0.3), 0.003)
    # facettes et vis de la coque, contre-plaque striée
    for i in range(n + 1):
        x = min(max(0.006 + (L - 0.012) * i / max(n, 1), 0.009), L - 0.009)
        for z in (-1, 1): m.vis((x, bas - 0.0005, zc + z * (P / 2 - 0.006)), 0.0022, "y", -1)
    m.boite("Puce", (0.0655, 0, -0.0045), (0.0022, 0.0021, 0.0116), 0)
    if rang:
        for s in (-1, 1):
            for i in range(5): m.boite(acc if i == 0 else "Puce", (L * 0.5 + s * (L * 0.36 + i * 0.005), bas * 0.52, z0 - P - 0.003), (0.002, ep * 0.34, 0.001), 0, rot=Matrix.Rotation(0.35, 3, "Y"))
    # tranche visible à travers la vitre (-Z)
    zt = z0 - P
    if style not in ("glacier", "aurore"): m.boite(coque, (L / 2, bas * 0.52, zt - 0.0008), (L * 0.97, ep * 0.5, 0.004), 0.0014); m.texte("Etiquette" if coque != "Blanc" else "Puce", marque, (L * 0.24, bas * 0.52, zt - 0.003), ep * 0.3); m.texte(acc, nom, (L * 0.24 + ep * (0.75 + 0.105 * len(nom)), bas * 0.52, zt - 0.003), ep * 0.3)
    m.boite(m.led if rang else acc, (L * 0.5, bas * 0.83, zt - 0.0024), (L * 0.88, 0.0018, 0.0016), 0.0004)
    m.boite("Puce", (L * 0.82, -0.006, zt - 0.001), (0.0195 + 0.012 * (rang == 2), 0.0115, 0.009), 0.0008)
    # équerre : lèvre pliée, encoche et pattes de fixation
    m.boite("Acier", (-0.0048, bas * 0.42, z0 + 0.0010 - P * 0.0 + 0.0024), (0.0092, ep * 0.95, 0.0012), 0.0002); m.boite("Puce", (-0.0052, bas * 0.30, z0 + 0.0042), (0.0044, 0.0050, 0.0003), 0)
    for q in (-1, 1): m.vis((-0.0015, bas * 0.08, zc + q * (P * 0.44)), 0.0018, "x", -1)
    m.boite("Acier", (-0.0008, bas * 0.42, zc + 0.002), (0.0012, ep * 0.95, P + 0.004), 0.0002)
    for i in range(3): m.prise((-0.0012, bas * 0.22, zc + 0.028 - i * 0.024), "video")
    if ep > 0.033:
        for i in range(12): m.boite("Puce", (-0.0014, bas * 0.7, zc - P * 0.4 + i * P * 0.07), (0.001, ep * 0.26, 0.0032), 0.0004, 1)
    for i in range(4 + 2 * (rang == 2)):
        for j in (-1, 1): m.boite("Noir", (L * 0.82 + (i - (1.5 + (rang == 2))) * 0.0042, -0.006 + j * 0.0026, zt - 0.0056), (0.0032, 0.0036, 0.0006), 0.0003, 1)
    for j in range(20): m.boite("Puce", (0.054 + j * 0.0042, 0, -0.0045), (0.0011, 0.0018, 0.0112), 0)
    m.points = {"Prise": (L * 0.82, -0.006, zt - 0.0055)}


def cables(m, couleur):
    """Gaines de câbles, tenues en main ou posées. Une fois montées, elles colorent les câbles de la machine."""
    for i in range(6):
        d = (i - 2.5) * 0.0056
        for e in (0, 0.0056): m.tuyau(couleur, [(-0.1, 0.03 + d, -e), (-0.03, 0.034 + d, -0.012 - e), (0.03 + d * 0.3, -0.03 + d, -0.03 - e), (0.1, -0.02 + d, -e)], 0.0026)
    for x, y in ((-0.108, 0.03), (0.108, -0.02)):
        m.boite("Noir", (x, y, -0.0028), (0.022, 0.038, 0.014), 0.0012)
        for i in range(6): m.boite("Puce", (x + (0.0112 if x > 0 else -0.0112), y + (i - 2.5) * 0.0056, -0.0028), (0.0006, 0.004, 0.009), 0)
    for x, y in ((-0.05, 0.034), (0.055, -0.026)): m.boite("Puce", (x, y, -0.012 if x < 0 else -0.022), (0.006, 0.037, 0.016), 0.001)


def rouleau(m, couleur, rayon, tours, r, sorties):
    """Câble enroulé à plat, tenu par une attache : plusieurs tours légèrement décalés."""
    pts = []; n = int(tours * 14)
    for i in range(n + 1):
        a = i * 2 * math.pi / 14; k = i / 14; pts.append((math.cos(a) * (rayon + r * 1.5 * math.sin(k * 2.4)), math.sin(a) * (rayon + r * 1.5 * math.sin(k * 2.4 + 1)) * 0.86, -r - (k % 3) * r * 1.75))
    (dx, dy, dz), (fx, fy, fz) = sorties
    m.tuyau(couleur, [(dx, dy, dz), (dx * 0.8 + rayon * 0.25, dy * 0.55, -r * 1.4)] + pts + [(fx * 0.8 + rayon * 0.25, fy * 0.6, -r * 1.4), (fx, fy, fz)], r)
    m.boite("Caoutchouc", (-rayon, 0, -r * 3), (r * 6.5, 0.014, r * 7.5), 0.0015)


def fiche_secteur(m, c, s=1, couleur="CableNoir"):
    """Fiche à deux broches et trou de terre, tournée vers s * X."""
    x, y, z = c; m.cyl(couleur, (x, y, z), 0.0185, 0.016, "x", 40, biseau=0.0025); m.cyl(couleur, (x - s * 0.016, y, z), 0.0125, 0.02, "x", 28, r2=0.0165 if s < 0 else 0.0165, biseau=0.001)
    for i in range(5): m.anneau("Caoutchouc", (x - s * (0.03 + i * 0.004), y, z), 0.003, 0.0068 - i * 0.0005, 0.0024, "x", 20)
    m.cyl("Puce", (x + s * 0.0081, y, z), 0.014, 0.0006, "x", 32); m.anneau("Alu", (x + s * 0.0084, y - 0.009, z), 0.0022, 0.003, 0.0006, "x", 16)
    for d in (-1, 1): m.cyl("Alu", (x + s * 0.017, y, z + d * 0.0095), 0.0023, 0.018, "x", 18, biseau=0.0006)


def fiche_appareil(m, c, s=1):
    """Connecteur trois trous, côté ordinateur, tourné vers s * X."""
    x, y, z = c; m.boite("CableNoir", (x, y, z), (0.024, 0.0155, 0.0215), 0.0028, 3); m.boite("CableNoir", (x - s * 0.017, y, z), (0.018, 0.011, 0.013), 0.003, 3)
    for i in range(5): m.anneau("Caoutchouc", (x - s * (0.027 + i * 0.004), y, z), 0.003, 0.0062 - i * 0.0004, 0.0024, "x", 20)
    for d, e in ((-0.006, -0.0018), (0.006, -0.0018), (0, 0.0028)): m.boite("Puce", (x + s * 0.0121, y + e, z + d), (0.0004, 0.0045, 0.0021), 0)
    for t in (-1, 1): m.lignes("Gris", (x - 0.002, y + 0.001, z + t * 0.0109), 0.01, 2, 0.002, "z", t)


def fiche_reseau(m, c, s=1, couleur="CableBleu"):
    x, y, z = c; m.boite("Translucide", (x, y, z), (0.021, 0.0082, 0.0116), 0.0006); m.boite("Translucide", (x - s * 0.002, y + 0.0056, z), (0.015, 0.0011, 0.0058), 0.0004, rot=Matrix.Rotation(s * -0.16, 3, "Y"))
    for i in range(8): m.boite("Or", (x + s * 0.0085, y - 0.0042, z - 0.0043 + i * 0.00123), (0.0042, 0.0004, 0.0006), 0)
    m.boite(couleur, (x - s * 0.015, y, z), (0.016, 0.0098, 0.0122), 0.0024, 3); m.boite(couleur, (x - s * 0.013, y + 0.0062, z), (0.012, 0.003, 0.0064), 0.0012)
    for i in range(3): m.anneau(couleur, (x - s * (0.0245 + i * 0.003), y, z), 0.0025, 0.0048 - i * 0.0005, 0.0018, "x", 18)


def cordon(m, metres, couleur="CableNoir"):
    rouleau(m, couleur, 0.052 + metres * 0.003, 3 + metres * 0.8, 0.0036, ((0.092, 0.052, -0.009), (0.094, -0.042, -0.0186)))
    fiche_appareil(m, (0.13, 0.052, -0.009)); fiche_secteur(m, (0.13, -0.042, -0.0186))


def reseau(m, metres, couleur="CableBleu"):
    rouleau(m, couleur, 0.044 + metres * 0.0016, 3 + metres * 0.45, 0.0027, ((0.076, 0.034, -0.0062), (0.076, -0.03, -0.0062)))
    fiche_reseau(m, (0.104, 0.034, -0.0062), couleur=couleur); fiche_reseau(m, (0.104, -0.03, -0.0062), couleur=couleur)


def module_prise(m, mat, x, y, z, cote=0.044, h=0.011, r=0.0196, incline=0.0):
    """Prise française d'une multiprise : bloc carré au puits rond, broche de terre et volets. Regarde vers -Z ; z est sa base."""
    n = 72; bm = bmesh.new(); co, si = math.cos(incline), math.sin(incline)
    def rang(rayon, prof, carre):
        q = []
        for i in range(n):
            a = 2 * math.pi * (i + 0.5) / n; c, s = math.cos(a), math.sin(a)
            k = rayon / (abs(c) ** 7 + abs(s) ** 7) ** (1 / 7) if carre else rayon   # carré aux coins ronds
            q.append(bm.verts.new((x + c * k, z - prof, y + s * k)))
        return q
    c = cote / 2
    rangs = [rang(c, 0, True), rang(c, h - 0.0016, True), rang(c - 0.0005, h - 0.0005, True), rang(c - 0.0016, h, True), rang(r + 0.0012, h, False), rang(r + 0.0004, h - 0.0004, False), rang(r, h - 0.0014, False), rang(r - 0.0006, 0.0006, False)]
    for p, q in zip(rangs, rangs[1:]):
        for i in range(n): bm.faces.new((p[i], p[(i + 1) % n], q[(i + 1) % n], q[i]))
    m._objet(bm, mat); m.cyl(mat, (x, y, z - 0.0004), r, 0.0008, "z", 48)
    for t in (-1, 1):
        u, v = 0.0095 * t * co, 0.0095 * t * si
        m.anneau("Gris", (x + u, y + v, z - 0.0009), 0.0024, 0.0033, 0.0008, "z", 24); m.cyl("Puce", (x + u, y + v, z - 0.0009), 0.0024, 0.0004, "z", 20)
    m.cyl("Alu", (x - 0.0098 * si, y + 0.0098 * co, z - 0.0062), 0.0023, 0.0125, "z", 20, biseau=0.0008)


def multiprise(m, prises, corps="Blanc", bloc="Blanc", interrupteur="LedRouge", accent=None, usb=0, incline=0.0, jauge=False):
    """Multiprise couchée, prises vers -Z. Le câble sort à gauche ; « Prise1 » est du côté de l'interrupteur."""
    pas, tete = 0.0475, 0.056 + (0.034 if usb else 0) + (0.03 if jauge else 0); bout = 0.014
    longueur = tete + prises * pas + bout; large, haut = 0.058, 0.026; x0 = -longueur / 2; metal = corps in ("AluBrosse", "Alu")
    m.boite(corps, (0, 0, -haut / 2 - 0.003), (longueur, large, haut), 0.003 if metal else 0.0075, 4)
    if metal:
        for t in (-1, 1): m.boite("NoirMetal", (t * (longueur / 2 - 0.004), 0, -haut / 2 - 0.0032), (0.0095, large + 0.0016, haut + 0.0018), 0.002, 3)
        for y in (-0.0245, 0.0245): m.boite("Gris", (0, y, -haut - 0.0031), (longueur - 0.022, 0.0012, 0.0004), 0)
    for x in (-1, 1):
        for y in (-1, 1): m.cyl("Caoutchouc", (x * (longueur / 2 - 0.02), y * 0.019, -0.0015), 0.006, 0.003, "z", 24, biseau=0.0006)
    if accent: m.boite(accent, (x0 + tete - 0.006, 0, -haut - 0.0032), (0.0022, large - 0.012, 0.0008), 0.0003)
    face = -haut - 0.003
    # interrupteur à bascule, éclairé
    xi = x0 + 0.029
    m.boite("Puce", (xi, 0, face - 0.0006), (0.0225, 0.033, 0.0022), 0.0016, 3)
    m.boite("NoirMetal" if metal else "Gris", (xi, 0.0068, face - 0.0024), (0.0175, 0.014, 0.004), 0.0012, 3, rot=Matrix.Rotation(math.radians(7), 3, "X"))
    m.boite(interrupteur, (xi, -0.0068, face - 0.0018), (0.0175, 0.0138, 0.003), 0.0012, 3, rot=Matrix.Rotation(math.radians(7), 3, "X"))
    m.boite("Etiquette", (xi, 0.0068, face - 0.0047), (0.0012, 0.006, 0.0002), 0, rot=Matrix.Rotation(math.radians(7), 3, "X"))
    x = xi + 0.031
    for i in range(usb):
        y = (i - (usb - 1) / 2) * 0.017
        m.boite("Alu", (x, y, face - 0.0004), (0.0145, 0.0072, 0.0014), 0.0006); m.boite("Puce", (x, y, face - 0.0011), (0.0125, 0.0052, 0.0004), 0.0002); m.boite("Blanc" if i else "Bleu", (x, y + 0.001, face - 0.0013), (0.0105, 0.0016, 0.0005), 0.0002)
    if usb: x += 0.03
    if jauge:   # protection contre la foudre : cinq témoins
        m.boite("Puce", (x, 0, face - 0.0005), (0.0165, 0.036, 0.0016), 0.0012, 3)
        for i in range(5): m.boite("LedCyan" if i < 4 else "LedBlanche", (x, -0.0125 + i * 0.00625, face - 0.0014), (0.0092, 0.0024, 0.0006), 0.0003)
    for i in range(prises):
        px = x0 + tete + pas * (i + 0.5); module_prise(m, bloc, px, 0, face + 0.0004, incline=incline); m.points[f"Prise{i + 1}"] = (px, 0, face - 0.0006)
    # sortie du câble, côtelée
    gaine = "CableNoir" if corps != "Blanc" else "CableBlanc"
    m.cyl(gaine, (x0 - 0.004, 0, -0.0145), 0.0078, 0.016, "x", 28, biseau=0.0012)
    for i in range(6): m.anneau(gaine, (x0 - 0.0145 - i * 0.0042, 0, -0.0145), 0.0032, 0.0066 - i * 0.0004, 0.0027, "x", 24)
    m.points["Cable"] = (x0 - 0.036, 0, -0.0145)


# Fiches seules, au bout des câbles branchés : l'origine est la face qui entre dans la prise, tournée vers +X.
def bout_secteur(m): fiche_secteur(m, (-0.008, 0, 0))
def bout_appareil(m): fiche_appareil(m, (-0.006, 0, 0))
def bout_reseau(m): fiche_reseau(m, (-0.006, 0, 0))


# ---------- Équipements de la chambre : posés au sol ou au mur (fond en Z = 0) ----------

def ventilateur_pied(m):
    m.cyl("Blanc", (0, 0.012, 0), 0.19, 0.024, "y", 64, r2=0.17, biseau=0.004); m.cyl("Gris", (0, 0.03, 0), 0.05, 0.02, "y", 40, r2=0.03, biseau=0.003)
    m.cyl("Alu", (0, 0.45, 0), 0.0125, 0.86, "y", 28); m.cyl("Blanc", (0, 0.47, 0), 0.019, 0.46, "y", 28, biseau=0.002); m.cyl("Gris", (0, 0.70, 0), 0.024, 0.03, "y", 28, biseau=0.004)
    y, zt = 1.08, -0.06; R = 0.215
    m.cyl("Blanc", (0, 0.92, 0), 0.03, 0.13, "y", 36, r2=0.024, biseau=0.006); m.boite("Blanc", (0, 0.985, 0.012), (0.066, 0.05, 0.07), 0.012, 4)
    m.cyl("Blanc", (0, y, 0.045), 0.062, 0.12, "z", 48, biseau=0.016); m.cyl("Gris", (0, y, 0.108), 0.045, 0.012, "z", 40, biseau=0.004); m.boite("Blanc", (0, 1.03, 0.04), (0.04, 0.1, 0.05), 0.008, 3)
    for i in range(4): m.boite("Puce", (0, y - 0.018 + i * 0.012, 0.1146), (0.05, 0.003, 0.001), 0)
    m.boite("Gris", (0, 0.92, -0.028), (0.034, 0.085, 0.012), 0.005, 3)
    for i in range(3): m.cyl("Etiquette", (0, 0.90 + i * 0.02, -0.0345), 0.006, 0.004, "z", 20, biseau=0.001)
    m.boite("Led", (0, 0.955, -0.0345), (0.008, 0.003, 0.0015), 0.0004)
    # grille en fil d'acier : couronne, rayons bombés, cercles de renfort
    m.anneau("Blanc", (0, y, zt), R - 0.004, R + 0.004, 0.018, "z", 96)
    for sens, creux in ((-1, 0.055), (1, 0.05)):
        for i in range(36):
            a = i * 2 * math.pi / 36; c, s = math.cos(a), math.sin(a)
            m.tuyau("Alu", [(c * r, y + s * r, zt + sens * creux * (1 - (r / R) ** 2.4) + sens * 0.006) for r in (0.045, 0.11, 0.17, R)], 0.0013)
        for r in (0.09, 0.15): m.anneau("Alu", (0, y, zt + sens * (creux * (1 - (r / R) ** 2.4) + 0.006)), r - 0.0015, r + 0.0015, 0.003, "z", 72)
        m.cyl("Blanc", (0, y, zt + sens * (creux + 0.006)), 0.05, 0.008, "z", 48, biseau=0.003)
    m.cyl("Bleu", (0, y, zt - 0.0665), 0.03, 0.002, "z", 40, biseau=0.0006)
    m.ventilateur((0, y, zt), 0.392, "z", -1, pales=5, cadre="Blanc", pale="Bleu", epaisseur=0.05, carre=False)
    m.tuyau("Blanc", [(0, 0.02, 0.18), (0.02, 0.006, 0.24), (0.08, 0.006, 0.30), (0.16, 0.006, 0.33)], 0.0035)


def climatiseur(m):
    """Bloc mural : le fond touche le mur, l'air sort en bas."""
    l, h, p = 0.84, 0.29, 0.2
    m.boite("Blanc", (0, 0.012, -p / 2), (l, h - 0.024, p), 0.028, 6); m.boite("Blanc", (0, 0.03, -p - 0.002), (l - 0.012, h - 0.075, 0.016), 0.0075, 4)
    m.boite("Gris", (0, -0.078, -p - 0.003), (l - 0.03, 0.0022, 0.012), 0.0005)
    for i in range(30): m.boite("Puce", (-l / 2 + 0.05 + i * (l - 0.1) / 29, h / 2 - 0.0115, -p / 2), (0.016, 0.002, p * 0.7), 0.0008, 1)
    m.boite("Puce", (0, -0.112, -p + 0.012), (l - 0.09, 0.046, 0.06), 0.004)
    m.boite("Blanc", (0, -0.121, -p - 0.012), (l - 0.1, 0.005, 0.062), 0.002, 3, rot=Matrix.Rotation(math.radians(-16), 3, "X"))
    for i in range(16): m.boite("Gris", (-0.33 + i * 0.044, -0.108, -p + 0.0), (0.002, 0.036, 0.03), 0.0005)
    m.boite("Led", (l / 2 - 0.11, -0.055, -p - 0.0105), (0.03, 0.004, 0.0012), 0.0005); m.boite("Led", (l / 2 - 0.075, -0.055, -p - 0.0105), (0.004, 0.004, 0.0012), 0.0005)
    m.texte("Gris", "Givre", (-l / 2 + 0.09, -0.053, -p - 0.0102), 0.026)


def tableau(m):
    """Installation électrique complète : panneau de contrôle (compteur communicant, disjoncteur de branchement) et coffret à deux
    rangées. Le jeu ajoute ce qui bouge : chiffres de l'écran, voyants, levier du disjoncteur."""
    m.boite("Blanc", (0, 0, -.009), (.35, .72, .018), .005, 3); m.boite("Gris", (0, .02, -.0186), (.34, .004, .0012), .0004)
    # ---- Compteur ----
    x, y, z = -.066, .222, -.018
    m.boite("Etiquette", (x, y, z - .026), (.172, .226, .052), .012, 5); m.boite("Blanc", (x, y + .02, z - .056), (.16, .172, .012), .006, 4); m.boite("Menthe", (x, y - .077, z - .0535), (.164, .056, .009), .004, 3)
    m.boite("NoirMetal", (x, y + .062, z - .0628), (.132, .062, .004), .003, 4); m.boite("Puce", (x, y + .062, z - .0652), (.122, .052, .001), .0004)   # écran
    m.boite("Puce", (x, y + .019, z - .0624), (.132, .015, .002), .001, 2)   # barre de voyants
    for d, signe in ((-.021, "\u2212"), (.021, "+")): m.boite("Gris", (x + d, y - .008, z - .0636), (.034, .016, .005), .0024, 3); m.texte("Etiquette", signe, (x + d, y - .008, z - .0663), .014)
    m.boite("Translucide", (x + .062, y - .008, z - .063), (.008, .008, .004), .002, 3); m.boite("Gris", (x - .062, y - .008, z - .0626), (.012, .012, .002), .001, 2)
    m.boite("Papier", (x, y - .038, z - .0622), (.13, .022, .0008), .0002)
    for i, w in enumerate((2, 1, 3, 1, 1, 2, 1, 3, 2, 1, 1, 2, 3, 1, 2, 1, 1, 3, 1, 2, 2, 1)): m.boite("Puce", (x - .058 + i * .0036, y - .035, z - .0627), (.0007 * w, .011, .0003), 0)
    m.texte("Puce", "N\u00b0 0747 2026 118", (x - .02, y - .0455, z - .0627), .0052); m.texte("Puce", "230 V~  50 Hz", (x + .045, y - .033, z - .0627), .0055); m.texte("Puce", "90 A", (x + .045, y - .042, z - .0627), .0055)
    m.texte("Etiquette", "COMPTEUR", (x, y - .066, z - .0582), .0092); m.texte("Etiquette", "relev\u00e9 \u00e0 distance", (x, y - .078, z - .0582), .0056)
    for d in (-.07, .07):   # vis plombées
        m.anneau("Gris", (x + d, y - .092, z - .0585), .0046, .0066, .003, "z", 24); m.vis((x + d, y - .092, z - .058), .0044)
    m.tuyau("Acier", [(x + .07, y - .092, z - .061), (x + .064, y - .104, z - .066), (x + .052, y - .102, z - .066), (x + .046, y - .094, z - .063)], .0006); m.cyl("Alu", (x + .057, y - .106, z - .066), .0055, .003, "z", 20, biseau=.0006)
    for i in range(9): m.boite("Gris", (x - .064 + i * .016, y + .1145, z - .026), (.009, .002, .03), .0008)   # aération
    # ---- Disjoncteur de branchement ----
    x, y = .096, .222
    m.boite("Etiquette", (x, y, z - .022), (.108, .206, .044), .006, 4); m.boite("Blanc", (x, y + .004, z - .047), (.1, .15, .014), .004, 3); m.boite("NoirMetal", (x, y + .008, z - .0545), (.062, .07, .003), .003, 3); m.boite("Puce", (x, y + .008, z - .0563), (.046, .056, .001), .0004)
    m.texte("Etiquette", "I", (x - .0265, y + .03, z - .0562), .009); m.texte("Etiquette", "O", (x - .0265, y - .014, z - .0562), .009)
    m.cyl("Clignotant", (x + .03, y - .046, z - .056), .0068, .006, "z", 28, biseau=.0012); m.texte("Puce", "TEST", (x + .03, y - .058, z - .0542), .0056)
    m.texte("Puce", "DISJONCTEUR", (x - .006, y + .066, z - .0542), .0078); m.texte("Puce", "500 mA  s\u00e9lectif", (x - .006, y + .056, z - .0542), .0055)
    m.boite("Papier", (x - .018, y - .05, z - .0541), (.046, .018, .0006), .0002); m.texte("Puce", "15 / 30 / 45 A", (x - .018, y - .05, z - .0546), .0058)
    for d in (-.04, .04):
        for e in (-.092, .092): m.anneau("Gris", (x + d, y + e, z - .0442), .0042, .006, .002, "z", 24); m.vis((x + d, y + e, z - .0438), .004)
    for d in (-.024, .024): m.tuyau("CableBleu" if d < 0 else "Fonte", [(-.066 + d, .108, z - .02), (-.066 + d, .094, z - .021), (.02 + d * .4, .088 - d * .12, z - .022), (x + d, .096, z - .021), (x + d, .118, z - .02)], .0042)
    for d in (-.024, .024): m.tuyau("CableBleu" if d < 0 else "Fonte", [(x + d * .5 + .004, .12, z - .012), (x + d * .5 + .004, .06, z - .012)], .0042)
    # ---- Coffret ----
    y, h = -.148, .39; m.boite("Etiquette", (0, y, -.018 - .034), (.336, h, .068), .01, 4)
    m.boite("Blanc", (0, y, -.0865), (.324, h - .014, .003), .0014, 2)
    f = -.088
    for r, rang in enumerate((-.045, -.215)):
        # ouverture du plastron, rail et rangée de treize modules
        m.boite("Puce", (0, rang, f - .0002), (.292, .056, .0008), .0003); [m.boite("Gris", (0, rang + d, f - .0008), (.298, .0024, .0018), .0006) for d in (-.0292, .0292)]
        m.boite("Papier", (0, rang + .041, f - .0006), (.292, .0145, .0008), .0002); m.boite("Translucide", (0, rang + .041, f - .0014), (.294, .0165, .0006), .0002)
        noms = ("PRISES", "BUREAU", "SERVEURS", "LUMI\u00c8RE", "CLIM.", "VOLETS") if r == 0 else ("CUISINE", "FOUR", "LAVAGE", "EAU CH.", "GARAGE", "")
        w = .0218; x0 = -6 * w
        # interrupteur différentiel : deux modules
        cx = x0 + w * .5; m.boite("Blanc", (cx, rang, f - .009), (w * 2 - .0008, .054, .019), .0016, 2); m.boite("Blanc", (cx, rang, f - .021), (w * 2 - .0012, .03, .008), .0014, 2)
        m.boite("Bleu", (cx + .009, rang + .004, f - .0285), (.018, .011, .011), .002, 3); m.boite("Clignotant", (cx - .013, rang + .006, f - .0262), (.009, .009, .004), .0014, 2); m.texte("Puce", "T", (cx - .013, rang + .006, f - .0284), .0055); m.texte("Puce", "30 mA", (cx, rang - .01, f - .0252), .0048); m.texte("Puce", "40 A", (cx, rang - .0205, f - .0188), .0046); m.texte("Puce", "DIFF.", (cx, rang + .041, f - .0012), .0056)
        for k in range(2):
            for d in (-.022, .022): m.cyl("Puce", (cx + (k - .5) * w, rang + d, f - .0186), .0036, .0006, "z", 18); m.vis((cx + (k - .5) * w, rang + d, f - .0184), .0028)
        for i in range(11):
            cx = x0 + (i + 2) * w; vide = (r == 1 and i > 8)
            if vide: m.boite("Etiquette", (cx, rang, f - .004), (w - .0008, .05, .009), .001); [m.boite("Gris", (cx, rang + d, f - .0088), (w - .006, .0014, .0004), 0) for d in (-.012, 0, .012)]; continue
            m.boite("Blanc", (cx, rang, f - .009), (w - .0008, .054, .019), .0014, 2); m.boite("Blanc", (cx, rang, f - .021), (w - .0012, .03, .008), .0012, 2); m.boite("NoirMetal", (cx, rang + .003, f - .0252), (.0115, .016, .001), .0004); m.boite("NoirMetal", (cx, rang + .0065, f - .029), (.0098, .0075, .009), .0016, 3); m.boite("Corail", (cx, rang - .0025, f - .0259), (.006, .0022, .0006), 0)
            cal = ("20", "20", "32", "10", "20", "16")[i // 2]; m.texte("Puce", f"C{cal}", (cx, rang - .0095, f - .0252), .0054)
            for d in (-.022, .022): m.cyl("Puce", (cx, rang + d, f - .0186), .0036, .0006, "z", 18); m.vis((cx, rang + d, f - .0184), .0028)
            if i % 2 == 0 and noms[i // 2]: m.texte("Puce", noms[i // 2], (cx + w * .5 * (i < 10), rang + .041, f - .0012), .0052)
            if i % 2 == 0 and i: m.boite("Gris", (cx - w / 2, rang + .041, f - .0013), (.0005, .012, .0002), 0)
    # prise de courant du coffret, notice, vis du plastron
    m.boite("Papier", (.09, -.303, f - .0008), (.1, .034, .0008), .0002); m.texte("Puce", "COUPEZ LE COURANT", (.09, -.297, f - .0014), .0062); m.texte("Puce", "avant toute intervention", (.09, -.308, f - .0014), .005)
    m.boite("AutoJaune", (-.11, -.303, f - .0008), (.03, .03, .0008), .0002); m.boite("Puce", (-.108, -.2975, f - .0014), (.0032, .013, .0004), 0, rot=None); m.boite("Puce", (-.1115, -.303, f - .0014), (.01, .0026, .0004), 0); m.boite("Puce", (-.112, -.309, f - .0014), (.0032, .013, .0004), 0)
    m.texte("Puce", "TABLEAU 26 MODULES", (-.03, -.303, f - .0014), .0056)
    for a in (-.152, .152):
        for b in (.028, -.13, -.326): m.vis((a, b, f), .0044)
    for i in range(6): m.boite("Gris", (-.05 + i * .02, y - h / 2 + .001, -.05), (.012, .002, .03), .0006)
    # ---- Goulotte ----
    m.boite("Blanc", (0, .66, -.022), (.2, .6, .044), .004, 3); [m.boite("Gris", (d, .66, -.0445), (.0012, .598, .0006), 0) for d in (-.082, .082)]; m.boite("Etiquette", (0, .368, -.024), (.21, .02, .05), .003, 2)


F = dict   # paramètres d'un modèle
COMPOSANTS = {
    "boitier-recup": (boitier, F(lx=0.36, hy=0.385, corps="Beige", cadre="Beige", board=0.244, facade="ancien", vitre=False, eclaire=False, pale="Gris")),
    "boitier-compact": (boitier, F(lx=0.36, hy=0.385, corps="NoirMetal", board=0.244, facade="pleine", vitre=False, ventilos=2, eclaire=False)),
    "boitier-air": (boitier, F(lx=0.36, hy=0.385, corps="Blanc", cadre="Blanc", board=0.244, facade="grille", ventilos=2, eclaire=False, pale="Blanc")),
    "boitier-standard": (boitier, F(lx=0.42, hy=0.46, eclaire=False)),
    "boitier-vision": (boitier, F(lx=0.42, hy=0.46, corps="Blanc", cadre="Blanc", pale="Blanc", led="LedRose")),
    "boitier-titan": (boitier, F(lx=0.45, hy=0.48, facade="grille", led="Led")),
    "boitier-monolithe": (boitier, F(lx=0.45, hy=0.48, facade="lames", led="LedAmbre", fin="Or")),
    "carte-mere-a3": (carte_mere, F(grand=False, gamme=0, nom="A3")), "carte-mere-a4": (carte_mere, F(grand=False, gamme=1, nom="A4-M")),
    "carte-mere-a4-plus": (carte_mere, F(grand=True, pcb="CircuitNoir", gamme=1, nom="A4+")), "carte-mere-b5": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="NoirMetal", gamme=2, nom="B5 PRO")),
    "carte-mere-b5-ultra": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Blanc", gamme=3, nom="B5 ULTRA", led="LedRose")), "carte-mere-c6": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Bronze", gamme=3, nom="C6 STATION", led="LedAmbre")),
    **{f"processeur-{n}": (processeur, F(nom=t, support=su, ligne=c)) for n, t, su, c in (("2", "2", "A3", "Puce"), ("3", "3", "A3", "Puce"), ("4", "4", "A4", "Puce"), ("6", "6", "A4", "Bleu"), ("8", "8", "A4", "Bleu"), ("10", "10", "B5", "Corail"), ("12", "12X", "B5", "Corail"), ("16", "16X", "B5", "Violet"), ("pro-32", "PRO 32", "C6", "Bronze"), ("pro-64", "PRO 64", "C6", "Bronze"))},
    "refroidisseur-xs": (refroidisseur, F(tours=0, socle="Alu", petit=True)), "refroidisseur-s": (refroidisseur, F(tours=0)), "refroidisseur-m": (refroidisseur, F(tours=1, hauteur=0.78)),
    "refroidisseur-l": (refroidisseur, F(tours=1, eclaire=True)), "refroidisseur-xl": (refroidisseur, F(tours=2, ailettes="NoirMetal", eclaire=True)), "refroidisseur-pro": (refroidisseur, F(tours=2, hauteur=1.06, eclaire=True, led="LedAmbre", sommet="Bronze", socle="Or", pale="Noir")),
    "memoire-ddr3-4": (memoire, F(n=1, h=0.03)), "memoire-ddr3-8": (memoire, F(n=2, h=0.03)), "memoire-ddr4-8": (memoire, F(n=1, pcb="CircuitNoir")), "memoire-ddr4-16": (memoire, F(n=2, h=0.036, coque="Bleu")),
    "memoire-ddr4-32": (memoire, F(n=2, h=0.04, coque="Corail", acc="NoirMetal")), "memoire-ddr5-32": (memoire, F(n=2, h=0.044, coque="NoirMetal", acc="Gris", eclaire=True, pas=0.019, pcb="CircuitNoir")),
    "memoire-ddr5-64": (memoire, F(n=2, h=0.046, coque="Blanc", acc="Gris", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedRose")), "memoire-ddr5-128": (memoire, F(n=2, h=0.048, coque="Bronze", acc="NoirMetal", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedAmbre")),
    "stockage-128": (stockage, F(go=128, acc="Puce")), "stockage-256": (stockage, F(go=256)), "stockage-512": (stockage, F(go=512, acc="Violet")), "stockage-1000": (stockage, F(go=1000, radiateur="NoirMetal", acc="Corail")), "stockage-2000": (stockage, F(go=2000, radiateur="Blanc", acc="Violet")), "stockage-4000": (stockage, F(go=4000, radiateur="Bronze", acc="Etiquette")),
    "alimentation-300": (alimentation, F(watts=300, coque="Tole", acc="Corail", prises=2)), "alimentation-400": (alimentation, F(watts=400, coque="Gris", prises=2)), "alimentation-550": (alimentation, F(watts=550, acc="Bleu", prises=3)), "alimentation-650": (alimentation, F(watts=650, acc="Corail")),
    "alimentation-850": (alimentation, F(watts=850, coque="Blanc", acc="Violet", prises=5)), "alimentation-1000": (alimentation, F(watts=1000, acc="Or", prises=5, fond="NoirMetal", encre="Etiquette")), "alimentation-1300": (alimentation, F(watts=1300, coque="NoirMetal", acc="Corail", prises=6, fond="Puce", encre="Etiquette")), "alimentation-1600": (alimentation, F(watts=1600, coque="NoirMetal", acc="Or", prises=6, fond="Bronze", encre="Etiquette")),
    "cables-blancs": (cables, F(couleur="Blanc")), "cables-corail": (cables, F(couleur="Corail")), "cables-bleus": (cables, F(couleur="Bleu")), "cables-or": (cables, F(couleur="Or")),
    "graphique-2": (carte_graphique, F(nom="2", L=0.15, ep=0.022, P=0.09, n=1, rang=0, pcb="CircuitVert")), "graphique-4": (carte_graphique, F(nom="4", L=0.17, ep=0.034, P=0.1, n=1, rang=0)), "graphique-6": (carte_graphique, F(nom="6", L=0.2, ep=0.036, P=0.105, n=2, rang=0, acc="Corail")),
    "graphique-8": (carte_graphique, F(nom="8", L=0.225, ep=0.04, P=0.11, n=2, coque="Blanc", acc="Violet", led="LedRose")), "graphique-12": (carte_graphique, F(nom="12", L=0.24, ep=0.044, P=0.112, n=2, acc="Corail")), "graphique-16": (carte_graphique, F(nom="16", L=0.28, ep=0.05, P=0.12, n=3, acc="Violet", rang=2, led="LedRose")),
    "graphique-24": (carte_graphique, F(nom="24 ULTRA", L=0.3, ep=0.056, P=0.126, n=3, acc="Or", coque="NoirMetal", rang=2)), "graphique-32": (carte_graphique, F(nom="32 TITAN", L=0.335, ep=0.062, P=0.132, n=3, acc="Or", coque="Bronze", rang=2, led="LedAmbre")),
    "graphique-pro-48": (carte_graphique, F(nom="PRO 48", L=0.27, ep=0.038, P=0.112, n=1, acc="Or", coque="NoirMetal", soufflante=True)), "graphique-pro-96": (carte_graphique, F(nom="PRO 96", L=0.3, ep=0.04, P=0.114, n=1, acc="Or", coque="Alu", soufflante=True, led="LedAmbre")),
    **{f"cordon-{n}": (cordon, F(metres=n)) for n in (2, 3, 5, 8, 12)}, **{f"reseau-{n}": (reseau, F(metres=n)) for n in (2, 5, 10, 20)},
    "cordon-corail-3": (cordon, F(metres=3, couleur="CableCorail")), "cordon-blanc-5": (cordon, F(metres=5, couleur="CableBlanc")), "reseau-blanc-5": (reseau, F(metres=5, couleur="CableBlanc")), "reseau-violet-10": (reseau, F(metres=10, couleur="CableViolet")),
    # Collection 0.7
    "cordon-violet-8": (cordon, F(metres=8, couleur="CableViolet")), "reseau-corail-5": (reseau, F(metres=5, couleur="CableCorail")), "reseau-blanc-20": (reseau, F(metres=20, couleur="CableBlanc")),
    "boitier-nomade": (boitier, F(lx=0.36, hy=0.385, corps="NoirMetal", board=0.244, facade="poignee", ventilos=2, eclaire=False, fin="Corail")),
    "boitier-nordique": (boitier, F(lx=0.42, hy=0.46, corps="Blanc", cadre="Blanc", facade="bois", fin="Bois", pale="Blanc", led="LedAmbre")),
    "boitier-aquarium": (boitier, F(lx=0.45, hy=0.48, facade="aquarium", led="LedCyan")),
    "boitier-aquarium-neige": (boitier, F(lx=0.45, hy=0.48, corps="Blanc", cadre="Blanc", facade="aquarium", pale="Blanc", led="LedViolette")),
    "boitier-squelette": (boitier, F(lx=0.45, hy=0.48, corps="NoirMetal", cadre="Corail", facade="squelette", fin="NoirMetal", led="LedAmbre")),
    "boitier-prisme": (boitier, F(lx=0.45, hy=0.48, facade="miroir", led="LedViolette")),
    "boitier-nova": (boitier, F(lx=0.45, hy=0.48, corps="Nuit", cadre="Nuit", facade="facettes", fin="Nuit", led="LedCyan")),
    "boitier-baie": (boitier, F(lx=0.45, hy=0.48, corps="NoirMetal", facade="serveur", fin="Corail", led="Led")),
    "boitier-couronne": (boitier, F(lx=0.45, hy=0.48, corps="NoirMetal", cadre="Laque", facade="couronne", fin="Or", led="LedAmbre")),
    "carte-mere-b5-mini": (carte_mere, F(grand=False, pcb="CircuitNoir", acc="Gris", gamme=2, nom="B5-M")), "carte-mere-a4-neige": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Blanc", gamme=2, nom="A4 NEIGE", led="LedViolette")),
    "carte-mere-b5-nova": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Nuit", gamme=3, nom="B5 NOVA", led="LedCyan")), "carte-mere-c6-apex": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Laque", gamme=3, nom="C6 APEX", led="LedAmbre")),
    **{f"processeur-{n}": (processeur, F(nom=t, support=su, ligne=c)) for n, t, su, c in (("5", "5", "A4", "Puce"), ("14", "14X", "B5", "Violet"), ("20", "20X", "B5", "Corail"), ("pro-24", "PRO 24", "C6", "Or"), ("pro-96", "PRO 96", "C6", "Or"))},
    "refroidisseur-neige": (refroidisseur, F(tours=1, ailettes="Blanc", sommet="Blanc", pale="Blanc", eclaire=True, led="LedViolette")), "refroidisseur-nova": (refroidisseur, F(tours=2, ailettes="Nuit", sommet="Nuit", eclaire=True, led="LedCyan")),
    "watercooling-240": (watercooling, F(led="LedCyan")), "watercooling-240-neige": (watercooling, F(corps="Blanc", tuyaux="CableBlanc", pale="Blanc", led="LedViolette")),
    "watercooling-ecran": (watercooling, F(led="LedCyan", ecran="42°")), "watercooling-pro": (watercooling, F(corps="Laque", tuyaux="Cuir", pale="Gris", led="LedAmbre", acc="Or", ecran="38°")),
    "memoire-ddr4-64": (memoire, F(n=2, h=0.042, coque="Violet", acc="Alu", eclaire=True, led="LedViolette")), "memoire-ddr5-48-neige": (memoire, F(n=2, h=0.046, coque="Blanc", acc="Alu", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedCyan")),
    "memoire-ddr5-96": (memoire, F(n=2, h=0.046, coque="Nuit", acc="Alu", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedCyan")), "memoire-ddr5-192": (memoire, F(n=2, h=0.048, coque="Laque", acc="Or", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedAmbre")), "memoire-ddr5-256": (memoire, F(n=2, h=0.048, coque="Or", acc="Laque", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedBlanche")),
    "stockage-3000": (stockage, F(go=3000, radiateur="Nuit", acc="Alu")), "stockage-8000": (stockage, F(go=8000, radiateur="Laque", acc="Or")), "stockage-16000": (stockage, F(go=16000, radiateur="Or", acc="Laque")),
    "alimentation-750": (alimentation, F(watts=750, coque="Blanc", acc="Bleu", prises=5)), "alimentation-1200": (alimentation, F(watts=1200, coque="Nuit", acc="Alu", prises=6, fond="Nuit", encre="Etiquette")), "alimentation-2000": (alimentation, F(watts=2000, coque="Laque", acc="Or", prises=6, fond="Laque", encre="Etiquette")),
    "graphique-3": (carte_graphique, F(nom="3", L=0.16, ep=0.03, P=0.096, n=1, rang=0, coque="Gris", acc="Corail")), "graphique-10": (carte_graphique, F(nom="10 NEIGE", L=0.23, ep=0.042, P=0.112, n=2, coque="Blanc", acc="Gris", led="LedCyan", style="facettes")),
    "graphique-14": (carte_graphique, F(nom="14", L=0.25, ep=0.042, P=0.114, n=2, coque="NoirMetal", acc="Alu", led="LedBlanche", style="epure")), "graphique-20": (carte_graphique, F(nom="20 NÉON", L=0.29, ep=0.05, P=0.122, n=3, coque="Noir", acc="Violet", rang=2, led="LedViolette", style="facettes")),
    "graphique-28": (carte_graphique, F(nom="28 GIVRE", L=0.31, ep=0.056, P=0.126, n=3, coque="Blanc", acc="Givre", rang=2, led="LedCyan", style="ecran")), "graphique-40": (carte_graphique, F(nom="40 NOVA", L=0.335, ep=0.062, P=0.132, n=3, coque="Nuit", acc="Alu", rang=2, led="LedCyan", style="ecran")),
    "graphique-pro-24": (carte_graphique, F(nom="PRO 24", L=0.25, ep=0.036, P=0.11, n=1, coque="Nuit", acc="Alu", led="LedCyan", soufflante=True)), "graphique-pro-128": (carte_graphique, F(nom="PRO 128", L=0.29, ep=0.04, P=0.114, n=1, coque="NoirMetal", acc="Cuivre", led="LedAmbre", style="passive")),
    "graphique-pro-192": (carte_graphique, F(nom="PRO 192", L=0.31, ep=0.044, P=0.118, n=1, coque="Laque", acc="Or", led="LedBlanche", style="passive")),
    "cables-noirs": (cables, F(couleur="Noir")), "cables-violets": (cables, F(couleur="Violet")), "cables-menthe": (cables, F(couleur="Menthe")), "cables-roses": (cables, F(couleur="Rose")),
    # Montagne (0.14)
    "boitier-chalet": (boitier, F(lx=0.42, hy=0.46, corps="NoirMetal", cadre="Meleze", facade="chalet", fin="Bois", pale="Gris", led="LedAmbre")),
    "boitier-glacier": (boitier, F(lx=0.45, hy=0.48, corps="Blanc", cadre="Blanc", facade="glacier", fin="Alu", pale="Blanc", led="LedCyan")),
    "boitier-aurore": (boitier, F(lx=0.45, hy=0.48, corps="Nuit", cadre="Nuit", facade="aurore", fin="Or", pale="Gris", led="LedVerte")),
    "carte-mere-b5-boreale": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Glace", gamme=3, nom="B5 BORÉALE", led="LedCyan")), "carte-mere-c6-sommet": (carte_mere, F(grand=True, pcb="CircuitNoir", acc="Polaire", gamme=3, nom="C6 SOMMET", led="LedVerte")),
    "processeur-28": (processeur, F(nom="28X", support="B5", ligne="Polaire")), "processeur-pro-128": (processeur, F(nom="PRO 128", support="C6", ligne="Polaire", large=True)),
    "watercooling-glacier": (watercooling, F(corps="Blanc", tuyaux="CableBlanc", pale="Blanc", led="LedCyan", acc="Glace", ecran="-8°")), "watercooling-sommet": (watercooling, F(corps="Nuit", tuyaux="Polaire", led="LedVerte", acc="Or", ecran="-21°")),
    "memoire-ddr5-128-givre": (memoire, F(n=2, h=0.048, coque="Glace", acc="Alu", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedCyan")), "memoire-ddr5-512": (memoire, F(n=2, h=0.05, coque="Polaire", acc="Or", eclaire=True, pas=0.019, pcb="CircuitNoir", led="LedVerte")),
    "stockage-6000": (stockage, F(go=6000, radiateur="Glace", acc="Alu")), "stockage-32000": (stockage, F(go=32000, radiateur="Polaire", acc="Or")),
    "alimentation-2800": (alimentation, F(watts=2800, coque="Nuit", acc="Polaire", prises=6, fond="Nuit", encre="Etiquette")),
    "graphique-56": (carte_graphique, F(nom="56 GLACIER", L=0.335, ep=0.064, P=0.134, n=3, coque="Blanc", acc="Glace", rang=2, led="LedCyan", style="glacier")), "graphique-pro-256": (carte_graphique, F(nom="PRO 256", L=0.325, ep=0.062, P=0.13, n=2, coque="Nuit", acc="Or", rang=2, led="LedVerte", style="aurore")),
    "cables-sapin": (cables, F(couleur="Sapin")), "cables-aurore": (cables, F(couleur="Polaire")),
    # PC jojolebg35120 (0.19), 50 exemplaires dans le monde
    "boitier-jojo": (boitier, F(lx=0.45, hy=0.48, corps="RougeMetal", cadre="RougeLaque", facade="jojo", fin="RougeMetal", pale="RougeLaque", led="LedRouge")),
    "alimentation-jojo": (alimentation, F(watts=3500, coque="RougeMetal", acc="RougeLaque", prises=6, fond="Laque", encre="Etiquette")),
    "carte-mere-jojo": (carte_mere, F(grand=True, pcb="CircuitRouge", acc="RougeMetal", gamme=3, nom="35120", led="LedRouge")),
    "processeur-jojo": (processeur, F(nom="35120", support="C6", ligne="RougeLaque", large=True)),
    "watercooling-jojo": (watercooling, F(corps="RougeMetal", tuyaux="CableRouge", pale="RougeLaque", led="LedRouge", acc="RougeLaque", ecran="35°")),
    "memoire-jojo": (memoire, F(n=2, h=0.05, coque="RougeMetal", acc="RougeLaque", eclaire=True, pas=0.019, pcb="CircuitRouge", led="LedRouge")),
    "stockage-jojo": (stockage, F(go=64000, radiateur="RougeMetal", acc="RougeLaque")),
    "graphique-jojo": (carte_graphique, F(nom="35120", L=0.335, ep=0.064, P=0.134, n=3, coque="RougeMetal", acc="RougeLaque", rang=2, pcb="CircuitRouge", led="LedRouge", style="facettes")),
    "cables-jojo": (cables, F(couleur="CableRouge")), "cordon-jojo": (cordon, F(metres=12, couleur="CableRouge")), "reseau-jojo": (reseau, F(metres=20, couleur="CableRouge")),
    # Multiprises (0.18)
    "multiprise-4": (multiprise, F(prises=4)), "multiprise-6": (multiprise, F(prises=6, corps="NoirMetal", bloc="Noir", interrupteur="LedAmbre", accent="Corail", usb=2, incline=math.radians(45))),
    "multiprise-8": (multiprise, F(prises=8, corps="AluBrosse", bloc="Noir", interrupteur="LedCyan", usb=2, jauge=True)),
    "fiche-secteur": (bout_secteur, F()), "fiche-appareil": (bout_appareil, F()), "fiche-reseau": (bout_reseau, F()),
    "ventilateur": (ventilateur_pied, F()), "climatiseur": (climatiseur, F()), "tableau": (tableau, F()),
}


def fusion(formes, nom, origine=(0, 0, 0)):
    bpy.ops.object.select_all(action="DESELECT")
    for o in formes: o.select_set(True)
    bpy.context.view_layer.objects.active = formes[0]
    if len(formes) > 1: bpy.ops.object.join()
    ob = formes[0]; ob.name = nom; ob.data.name = nom; ob.location = (origine[0], origine[2], origine[1]); return ob


def fabriquer(nom):
    bpy.ops.wm.read_factory_settings(use_empty=True); m = Modele(); f, a = COMPOSANTS[nom]; f(m, **a)
    objets = [fusion(m.formes, "Corps")] if m.formes else []
    for i, (c, axe, formes) in enumerate(m.rotors): objets.append(fusion(formes, f"Rotor_{axe}_{i + 1}", c))
    if m.panneau: objets.append(fusion(m.panneau, "Panneau"))
    for n, (c, formes) in m.pieces.items():   # ce qui s'ouvre ou se tourne : tracé en place, puis ramené autour de son pivot
        for o in formes: o.data.transform(Matrix.Translation((-c[0], -c[2], -c[1])))
        objets.append(fusion(formes, "Piece_" + n, c))
    return m, objets


def exporter(nom):
    m, objets = fabriquer(nom)
    for p, c in m.points.items():
        e = bpy.data.objects.new("Point_" + p, None); e.location = (c[0], c[2], c[1]); bpy.context.collection.objects.link(e); objets.append(e)
    # Unity retourne X et l'avant : un demi-tour préalable redonne exactement le repère du jeu.
    tour = Matrix.Rotation(math.pi, 4, "Z")
    for o in objets:
        if o.type == "MESH": o.data.transform(tour)
        o.location = tour @ o.location
    SORTIE.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(SORTIE / f"{nom}.fbx"), use_selection=False, object_types={"MESH", "EMPTY"}, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")
    print(nom, "triangles", sum(len(p.vertices) - 2 for o in objets if o.type == "MESH" for p in o.data.polygons))


# ---------- Photos ----------

VUES = {boitier: (0.62, -1.0, 0.34), carte_mere: (0.3, -1.0, 0.3), processeur: (0.34, -1.0, 0.42), refroidisseur: (0.75, -1.0, 0.5), watercooling: (-0.35, -1.0, -0.22), memoire: (0.9, -0.55, 0.32),
        stockage: (0.35, -1.0, 0.45), alimentation: (0.55, -1.0, 0.55), carte_graphique: (0.4, -0.75, -0.62), cables: (0.2, -1.0, 0.5), multiprise: (0.32, -1.0, 0.72), cordon: (0.25, -1.0, 0.62), reseau: (0.25, -1.0, 0.62), ventilateur_pied: (0.45, -1.0, 0.16), climatiseur: (0.4, -1.0, -0.12),
        **{n: (1.0, -0.9, 0.26) for n in ("boitier-chalet", "boitier-glacier", "boitier-aurore", "boitier-jojo")}}   # de face : leur façade fait tout


def zone(nom, position, cible, taille, energie, couleur=(1, 1, 1)):
    l = bpy.data.lights.new(nom, "AREA"); l.shape = "RECTANGLE"; l.size, l.size_y, l.energy, l.color = taille[0], taille[1], energie, couleur
    o = bpy.data.objects.new(nom, l); o.location = position; o.rotation_euler = (Vector(cible) - Vector(position)).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(o)


def rendu(largeur, hauteur, echantillons):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = echantillons; s.cycles.use_denoising = True; s.cycles.max_bounces = 6
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = largeur, hauteur, 100
    s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"; return s


def photo(nom):
    m, objets = fabriquer(nom); f = COMPOSANTS[nom][0]
    pts = [o.matrix_world @ Vector(c) for o in objets for c in o.bound_box] if bpy.context.view_layer.update() is None else []
    mn, mx = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts))); centre = (mn + mx) / 2; k = 1 / max(mx - mn)
    ech = Matrix.Scale(k, 4) @ Matrix.Translation(-centre)
    for o in objets: o.matrix_world = ech @ o.matrix_world
    pts = [ech @ p for p in pts]
    if nom == "ventilateur": pts = [Vector((p.x, p.y, max(p.z, (mx.z - 0.56 - centre.z) * k))) for p in pts]   # cadré sur la tête, le pied sort de l'image
    s = rendu(600, 468, 40); s.render.film_transparent = True
    w = bpy.data.worlds.new("m"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.74, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    d = Vector(VUES.get(nom, VUES[f])).normalized(); cam = bpy.data.cameras.new("c"); cam.lens = 85; co = bpy.data.objects.new("c", cam); bpy.context.collection.objects.link(co); s.camera = co
    co.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); r = co.rotation_euler.to_matrix(); droite, haut = r.col[0], r.col[1]
    # cadrage serré : on recule jusqu'à ce que chaque coin tienne dans l'image
    tx = 18 / 85 * 0.93; ty = tx * 468 / 600; u = [p.dot(droite) for p in pts]; v = [p.dot(haut) for p in pts]; dec = droite * ((min(u) + max(u)) / 2) + haut * ((min(v) + max(v)) / 2)
    dist = max(max(abs((p - dec).dot(droite)) / tx, abs((p - dec).dot(haut)) / ty) + p.dot(d) for p in pts); co.location = dec + d * dist
    cote = -1 if d.z < 0 else 1
    zone("cle", dec + droite * -1.6 + haut * 1.5 + d * 1.6, (0, 0, 0), (1.6, 1.6), 95, (1, 0.97, 0.93)); zone("bande", dec + droite * 1.9 + haut * 0.4 + d * 0.6, (0, 0, 0), (0.5, 2.4), 60, (0.86, 0.92, 1))
    zone("contre", dec + haut * 1.6 - d * 1.4, (0, 0, 0), (2.2, 0.7), 80); zone("dessous", dec - haut * 1.6 + d * 0.8, (0, 0, 0), (2, 1), 16, (0.8, 0.88, 1))
    PHOTOS.mkdir(parents=True, exist_ok=True); s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGBA"; s.render.filepath = str(PHOTOS / f"{nom}.png"); bpy.ops.render.render(write_still=True); print("photo", nom)


if __name__ == "__main__":
    action, noms = sys.argv[1], sys.argv[2:] or [n for n in COMPOSANTS if sys.argv[1] != "photos" or not n.startswith("fiche-")]
    if action == "textures":
        texture_circuit("CircuitVert", (18, 66, 50), (34, 92, 68), 1); texture_circuit("CircuitNoir", (21, 24, 30), (38, 43, 52), 2); texture_circuit("CircuitRouge", (70, 7, 12), (124, 16, 24), 3); texture_circuit("CircuitViolet", (34, 12, 66), (76, 34, 138), 4); texture_brosse()
    elif action == "modeles":
        for n in noms: exporter(n)
        ecrire_materiaux()
    else:
        for n in noms: photo(n)
