"""Vues de contrôle : python vue.py DOSSIER identifiant oeil|coffre|arriere|cote"""
import sys, math, bpy
from mathutils import Vector, Matrix
import vehicules, composants as C
from carrosserie import V
d, nom, vue = sys.argv[1:4]; m, objets = C.fabriquer(nom)
for o in objets:
    n = o.name
    if vue in ("coffre", "arriere"):
        if n == "Piece_Hayon": o.rotation_euler = (math.radians(-78 if nom == "vehicule-voiture" else 88), 0, 0)
        if n.startswith("Piece_Porte"): o.rotation_euler = (0, 0, math.radians(105 if n.endswith("D") else -105))
s = C.rendu(640, 400, 14); w = bpy.data.worlds.new("m"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.62, .72, .86, 1); b.inputs[1].default_value = 1.1
l = bpy.data.lights.new("s", "SUN"); l.energy = 3; l.angle = .1; q = bpy.data.objects.new("s", l); q.rotation_euler = (.7, .35, .4); bpy.context.collection.objects.link(q)
p, t, f = {"oeil": (m.points["Oeil"], Vector(m.points["Oeil"]) + Vector((.12, -.24, 1)), 18), "bas": (m.points["Oeil"], Vector(m.points["Oeil"]) + Vector((.5, -.75, .7)), 18),
 "coffre": ((1.1, 2.0, -4.2), (0, .8, -1.5), 32), "arriere": ((-2.8, 1.8, -5.2), (0, .9, -1), 35), "cote": ((4.6, 2.1, 5.4), (0, .8, 0), 38), "loin": ((-5.5, 4.2, -9.5), (0, .9, -.5), 40), "proue": ((5.5, 3.0, 9.5), (0, .9, .3), 40), "dedans": ((-2.0, 1.5, .4), (0, .8, 0), 24)}[vue]
c = bpy.data.cameras.new("c"); c.lens = f; c.clip_start = .03; o = bpy.data.objects.new("c", c); o.location = V(p); o.rotation_euler = (V(t) - V(p)).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(o); s.camera = o
s.render.filepath = f"{d}/{nom}-{vue}.png"; bpy.ops.render.render(write_still=True)
