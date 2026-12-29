"""Arbres vus de loin : chaque arbre du quartier photographié de profil, quatre par image.

    python forets.py            -> Assets/AIIndustry/Art/Textures/Plante_Foret.png
    python forets.py jungle     -> Plante_Jungle.png, pour les collines des îles
"""
import sys, tempfile
from pathlib import Path
import bpy
from mathutils import Vector
import composants as C, exterieur, tropiques  # noqa: F401  (déclare les arbres)

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
ARBRES = (("rue-sapin-2", 12.0), ("rue-sapin-1", 9.4), ("rue-arbre-4", 8.8), ("rue-arbre-2", 11.4))   # modèle, hauteur couverte par l'image

JUNGLE = (("rue-arbre-2", 11.6), ("rue-arbre-4", 9.0), ("rue-palmier-3", 8.4))   # le palmier est large : il prend deux places


def vue(nom, haut, sortie):
    large = "palmier" in nom; _, objets = C.fabriquer(nom); s = C.rendu(1024 if large else 512, 1024, 8); s.render.film_transparent = True
    w = bpy.data.worlds.new("m"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.5
    cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = haut; co = bpy.data.objects.new("c", cam); bpy.context.collection.objects.link(co); s.camera = co
    co.location = (.7 if large else 0, -40, haut / 2); co.rotation_euler = Vector((0, 1, 0)).to_track_quat("-Z", "Y").to_euler(); s.view_settings.view_transform = "Standard"
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGBA"; s.render.filepath = str(sortie); bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    from PIL import Image
    import matieres
    jungle = "jungle" in sys.argv; arbres = JUNGLE if jungle else ARBRES
    with tempfile.TemporaryDirectory() as d:
        planche = Image.new("RGBA", (2048, 1024))
        for i, (nom, haut) in enumerate(arbres): f = Path(d) / f"{i}.png"; vue(nom, haut, f); planche.paste(Image.open(f), (i * 512, 0))
    # De loin, une ombre n'est jamais noire : on la remonte vers le vert.
    planche = Image.merge("RGBA", [c.point(lambda v, b=b: int(min(255, b + v * 1.25 * (1 - b / 255)))) for c, b in zip(planche.split()[:3], (30, 58, 22) if jungle else (24, 42, 26))] + [planche.getchannel("A")])
    a = planche.getchannel("A").point(lambda v: 255 if v > 90 else 0); planche.putalpha(a)
    matieres._finir(planche, "Jungle" if jungle else "Foret", (2048, 1024))
