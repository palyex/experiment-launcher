"""Fonds d'écran de l'ordinateur du jeu, calculés avec Blender : python decors.py -> UI/Images/Fonds/*.jpg"""
import math
from pathlib import Path
import bpy
import bmesh
from composants import RACINE, lin, rendu, zone

FONDS = {  # couleur des lames (bas, haut), lumière chaude, lumière froide
    "Crepuscule": ((22, 34, 74), (250, 140, 96), (1, 0.56, 0.32), (0.3, 0.45, 1)),
    "Lagon": ((8, 52, 66), (120, 214, 196), (0.75, 1, 0.86), (0.1, 0.5, 0.9)),
    "Craie": ((176, 186, 204), (246, 244, 240), (1, 0.94, 0.88), (0.72, 0.84, 1)),
}
import sys
for nom, (bas, haut, chaud, froid) in FONDS.items():
    if len(sys.argv) > 1 and nom not in sys.argv[1:]: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    n = 30
    for k in range(n):
        t = k / (n - 1); bm = bmesh.new(); lignes = []
        for i in range(161):
            x = -9 + 18 * i / 160; y = -3.2 + 7.2 * t + 0.85 * math.sin(x * 0.42 + t * 2.6) + 0.35 * math.sin(x * 0.95 - t * 4)
            z = 0.9 * math.sin(x * 0.36 + t * 3.4) + 1.4 * t; lignes.append([bm.verts.new((x, y + s * 0.42, z + (s - 0.5) * 0.7)) for s in (0, 0.33, 0.66, 1)])
        for a, b in zip(lignes, lignes[1:]):
            for j in range(3): bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
        me = bpy.data.meshes.new("lame"); bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); ob = bpy.data.objects.new("lame", me); bpy.context.collection.objects.link(ob)
        ob.modifiers.new("e", "SOLIDIFY").thickness = 0.03
        m = bpy.data.materials.new("m"); m.use_nodes = True; p = next(q for q in m.node_tree.nodes if q.type == "BSDF_PRINCIPLED"); f = t ** 1.5
        p.inputs["Base Color"].default_value = (*[lin(b + (h - b) * f) for b, h in zip(bas, haut)], 1); p.inputs["Roughness"].default_value = 0.42; p.inputs["Sheen Weight"].default_value = 0.4; me.materials.append(m)
    s = rendu(1920, 1080, 64); w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*[lin(v) for v in bas], 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.5
    zone("chaud", (6, 5, 7), (0, 0, 0), (4, 4), 1500, chaud); zone("froid", (-8, -4, 6), (0, 0, 0), (5, 5), 900, froid); zone("rasante", (0, 7, 3), (0, 0, 0), (12, 1), 500, chaud)
    c = bpy.data.cameras.new("c"); c.lens = 42; o = bpy.data.objects.new("c", c); o.location = (0, 0.4, 13); bpy.context.collection.objects.link(o); s.camera = o
    (RACINE / "UI/Images/Fonds").mkdir(parents=True, exist_ok=True); s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 92; s.render.filepath = str(RACINE / f"UI/Images/Fonds/{nom}.jpg"); bpy.ops.render.render(write_still=True); print("fond", nom)
