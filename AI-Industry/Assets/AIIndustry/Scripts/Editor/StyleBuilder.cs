using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Décrit l'apparence de chaque style et prépare les locaux à les recevoir.</summary>
    internal sealed class StyleBuilder : SceneBuilder
    {
        private static readonly string[] FacadeMaterials = { "Comp_EnduitCreme", "Comp_Brique", "Comp_BardageGris", "Comp_BardageSombre" };

        private readonly List<StyleLibrary.Look> _looks = new List<StyleLibrary.Look>();
        private readonly StyleLibrary _library;
        private readonly Material _lightOff;

        public StyleBuilder(ArtLibrary art, StyleLibrary library) : base(art)
        {
            _library = library;
            _lightOff = art.Lit("Style_Lumiere_Eteinte", new Color32(210, 212, 216, 255), 0.5f);

            Paint("pc-neige", 236, 239, 243, 0.55f);
            Paint("pc-noir", 26, 28, 33, 0.3f);
            Paint("pc-menthe", 128, 208, 180, 0.5f);
            Paint("pc-corail", 236, 104, 76, 0.5f);
            Paint("pc-nuit", 34, 48, 104, 0.62f);
            Paint("pc-or", 226, 178, 84, 0.72f, 1f);

            Lights("led-blanc", new Color32(255, 214, 160, 255));
            Lights("led-bleu", new Color32(70, 130, 255, 255));
            Lights("led-violet", new Color32(168, 92, 255, 255));
            Lights("led-corail", new Color32(255, 104, 72, 255));
            Lights("led-vert", new Color32(80, 240, 150, 255));

            Fabric("chaise-noire", 34, 36, 42);
            Fabric("chaise-rouge", 184, 44, 44);
            Fabric("chaise-bleue", 44, 84, 190);
            Fabric("chaise-creme", 226, 214, 192);

            Wall("mur-sauge", 158, 178, 150);
            Wall("mur-ciel", 164, 198, 220);
            Wall("mur-terre", 200, 122, 92);
            Wall("mur-nuit", 44, 58, 92);
            Textured("mur-brique", "Brique", new Color32(255, 246, 238, 255), 0.08f, 1.05f);
            Textured("mur-bois", "Planches", new Color32(255, 236, 210, 255), 0.25f, 0.6f);
            Textured("mur-beton", "Beton", new Color32(214, 216, 220, 255), 0.2f, 0.4f);

            Parquet("sol-noyer", 128, 92, 68);
            Parquet("sol-gris", 158, 160, 162);
            Fabric("sol-moquette", 62, 82, 124);
            Textured("sol-dalles", "Trottoir", new Color32(236, 230, 220, 255), 0.35f, 0.5f);
            Textured("sol-beton", "Beton", new Color32(168, 170, 174, 255), 0.55f, 0.3f, 0.18f);

            Textured("facade-blanche", "Enduit", new Color32(255, 253, 248, 255), 0.08f, 0.4f);
            Textured("facade-ocre", "Enduit", new Color32(236, 176, 98, 255), 0.08f, 0.4f);
            Textured("facade-bleue", "Enduit", new Color32(140, 166, 188, 255), 0.08f, 0.4f);
            Textured("facade-brique", "BriqueClaire", Color.white, 0.08f, 0.6f);
            Textured("facade-bois", "Planches", new Color32(232, 200, 160, 255), 0.15f, 0.5f);
            Textured("facade-sombre", "Bardage", new Color32(52, 56, 64, 255), 0.5f, 0.5f);

            Paint("porte-rouge", 178, 40, 38, 0.6f);
            Paint("porte-verte", 34, 84, 64, 0.6f);
            Paint("porte-bleue", 40, 88, 172, 0.6f);
            Paint("porte-noire", 28, 30, 34, 0.6f);

            Lights("guirlande-chaude", new Color32(255, 206, 140, 255));
            Lights("guirlande-bleue", new Color32(130, 200, 255, 255));
            Lights("guirlande-fete", new Color32(255, 176, 120, 255), new Color32(255, 70, 60, 255), new Color32(70, 220, 120, 255), new Color32(80, 130, 255, 255));

            string[] missing = StyleCatalog.All.Select(style => style.Id).Except(_looks.Select(look => look.id)).ToArray();
            if (missing.Length > 0) throw new InvalidOperationException("Styles sans apparence : " + string.Join(", ", missing));
            library.Define(_looks.ToArray(), _lightOff);
            EditorUtility.SetDirty(library);
        }

        // ---------- Apparences ----------

        private void Paint(string id, byte r, byte g, byte b, float smoothness, float metallic = 0f)
        {
            var color = new Color32(r, g, b, 255);
            Material material = _art.Lit("Style_" + id, color, smoothness, metallic);
            Add(id, color, null, material, material);
        }

        private void Wall(string id, byte r, byte g, byte b)
        {
            var color = new Color32(r, g, b, 255);
            Material material = _art.Lit("Style_" + id, color, 0.12f, normalMap: "Enduit_Normales", normalScale: 0.12f, tiling: 1.8f);
            Add(id, color, null, material, material);
        }

        private void Fabric(string id, byte r, byte g, byte b)
        {
            var color = new Color32(r, g, b, 255);
            Material material = _art.Lit("Style_" + id, color, 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f);
            Add(id, color, "Tissu", material, material);
        }

        private void Parquet(string id, byte r, byte g, byte b)
        {
            var color = new Color32(r, g, b, 255);
            Material material = _art.Lit("Style_" + id, color, 0.45f, texture: "Plancher", normalMap: "Plancher_Normales", normalScale: 0.6f, tiling: 0.62f);
            Add(id, color, "Plancher", material, material);
        }

        /// <param name="tiling">Répétitions par mètre. Dans les modèles Blender, l'image se répète dix fois plus.</param>
        private void Textured(string id, string image, Color32 tint, float smoothness, float tiling, float relief = 1f)
        {
            string texture = "Ext_" + image, normals = texture + "_Normales";
            Add(id, tint, texture, _art.Lit("Style_" + id, tint, smoothness, 0f, texture, normals, relief, tiling), _art.Lit("Style_" + id + "_Modele", tint, smoothness, 0f, texture, normals, relief, tiling / 10f));
        }

        private void Lights(string id, Color32 light, params Color32[] bulbs)
        {
            if (bulbs.Length == 0) bulbs = new[] { light };
            Material[] materials = bulbs.Select((color, index) => _art.Emissive($"Style_{id}_{index + 1}", color, 2.6f)).ToArray();
            _looks.Add(new StyleLibrary.Look { id = id, color = light, materials = materials, modelMaterial = materials[0] });
        }

        private void Add(string id, Color color, string texture, Material material, Material modelMaterial) =>
            _looks.Add(new StyleLibrary.Look { id = id, color = color, texture = texture != null ? ArtLibrary.Texture(texture) : null, materials = new[] { material }, modelMaterial = modelMaterial });

        // ---------- Locaux ----------

        /// <summary>Recense ce qui peut changer d'aspect dans un local et y ajoute les lumières et les caméras d'aperçu.</summary>
        public void Equip(PlayerSpaceView space)
        {
            var surfaces = new List<StyleView.Surface>();
            Transform root = space.transform, interior = root.Find("Habite/Interieur"), corner = interior.Find("Coin_Bureau"), desk = (interior.Find("Coin_Chambre") ?? corner).Find("Bureau"), building = root.Find("Batiment");
            void Take(StyleTarget target, Transform parent, Func<string, bool> isWanted)
            {
                int before = surfaces.Count;
                foreach (Renderer item in parent.GetComponentsInChildren<Renderer>(true))
                    if (isWanted(item.name)) surfaces.Add(new StyleView.Surface { target = target, renderer = item });
                if (surfaces.Count == before) throw new InvalidOperationException($"{space.name} : rien à personnaliser pour {target}.");
            }
            Take(StyleTarget.Computer, desk.Find("Ordinateur"), name => name == "Boitier" || name == "Facade" || name == "Bouton_Marche");
            Take(StyleTarget.Computer, desk.Find("Ecran"), name => name == "Pied" || name == "Coque");
            Take(StyleTarget.Computer, desk, name => name == "Socle_Clavier" || name == "Souris");
            Take(StyleTarget.Chair, desk.parent.Find("Chaise"), name => name == "Assise" || name == "Dossier");
            Take(StyleTarget.Walls, interior, name => name.StartsWith("Mur_"));
            Take(StyleTarget.Floor, interior, name => name == "Sol" || name == "Sol_Etage");
            Take(StyleTarget.Facade, building, name => name.StartsWith("Facade_"));
            Take(StyleTarget.Door, corner.Find("Porte"), name => name == "Battant");
            foreach (Renderer item in building.GetComponentsInChildren<Renderer>(true))
                for (int slot = 0; slot < item.sharedMaterials.Length; slot++)
                {
                    string material = item.sharedMaterials[slot].name;
                    if (FacadeMaterials.Contains(material)) surfaces.Add(new StyleView.Surface { target = StyleTarget.Facade, renderer = item, slot = slot, isModel = true });
                    else if (material == "Comp_VoletBleu") surfaces.Add(new StyleView.Surface { target = StyleTarget.Door, renderer = item, slot = slot, isModel = true });
                }

            DeviceView[] devices = space.GetComponentsInChildren<DeviceView>(true);
            Bounds front = FrontOf(building);
            StyleView.Lamp[] lamps = { BuildDeskLight(desk.gameObject, devices.First(device => device.DeviceId == "multiprise")), BuildGarland(root.Find("Habite").gameObject, front, devices.First(device => device.DeviceId == EnergyCatalog.BreakerId)) };
            space.gameObject.AddComponent<StyleView>().Define(_library, surfaces.ToArray(), lamps);
            BuildPreview(root, desk, interior, front);
        }

        /// <summary>Emprise de la façade sur rue, dans le repère du local.</summary>
        private static Bounds FrontOf(Transform building)
        {
            var bounds = new Bounds();
            bool isFirst = true;
            foreach (MeshFilter item in building.GetComponentsInChildren<MeshFilter>(true).Where(item => item.name.StartsWith("Facade_Sud")))
            {
                Bounds part = item.sharedMesh.bounds;
                part.center += item.transform.localPosition + building.localPosition;
                if (isFirst) bounds = part;
                else bounds.Encapsulate(part);
                isFirst = false;
            }
            return bounds;
        }

        private StyleView.Lamp BuildDeskLight(GameObject desk, DeviceView power)
        {
            GameObject group = Group(desk, "Lumiere_Bureau");
            GameObject strip = Part(group, "Ruban", Blocks("Bureau_Ruban", 0.003f, new Block(new Vector3(1.44f, 0.01f, 0.012f), new Vector3(0f, 0.756f, 0.338f)), new Block(new Vector3(1.44f, 0.01f, 0.012f), new Vector3(0f, 0.712f, -0.338f))), Vector3.zero, _lightOff);
            strip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light light = PointLight(group, "Lueur", new Vector3(0f, 0.92f, 0.24f), Color.white, 0.9f, 2.4f, false);
            group.SetActive(false);
            return new StyleView.Lamp { target = StyleTarget.DeskLight, root = group, bulbs = new[] { strip.GetComponent<Renderer>() }, light = light, power = power };
        }

        /// <summary>Guirlande tendue en haut de la façade, en trois séries d'ampoules pour en alterner les couleurs.</summary>
        private StyleView.Lamp BuildGarland(GameObject occupied, Bounds front, DeviceView power)
        {
            const float sag = 0.13f;
            GameObject group = Group(occupied, "Guirlande", new Vector3(front.center.x, front.max.y - 0.34f, front.min.z - 0.05f));
            float width = front.size.x - 0.1f;
            int spans = Mathf.Max(2, Mathf.RoundToInt(width / 1.2f)), count = spans * 5;
            Vector3 At(float ratio)
            {
                float inSpan = Mathf.Repeat(ratio * spans, 1f) * 2f - 1f;
                return new Vector3((ratio - 0.5f) * width, -sag * (1f - inSpan * inSpan), 0f);
            }
            Part(group, "Fil", Cable($"Guirlande_Fil_{width:0.0}", 0.005f, Enumerable.Range(0, spans * 6 + 1).Select(index => At(index / (spans * 6f))).ToArray()), Vector3.zero, _black);
            var bulbs = new Renderer[3];
            for (int series = 0; series < bulbs.Length; series++)
            {
                Block[] blocks = Enumerable.Range(0, count).Where(index => index % bulbs.Length == series).Select(index => new Block(new Vector3(0.046f, 0.06f, 0.046f), At((index + 0.5f) / count) + new Vector3(0f, -0.036f, 0f))).ToArray();
                bulbs[series] = Part(group, "Ampoules_" + (series + 1), Blocks($"Guirlande_{width:0.0}_{series}", 0.02f, blocks), Vector3.zero, _lightOff).GetComponent<Renderer>();
                bulbs[series].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Light light = PointLight(group, "Lueur", new Vector3(0f, -0.4f, -0.9f), Color.white, 1.3f, Mathf.Clamp(width, 5f, 11f), false);
            group.SetActive(false);
            return new StyleView.Lamp { target = StyleTarget.FacadeLights, root = group, bulbs = bulbs, light = light, power = power };
        }

        private static void BuildPreview(Transform root, Transform desk, Transform interior, Bounds front)
        {
            GameObject group = Group(root.Find("Habite").gameObject, "Apercu");
            Bounds floor = interior.GetComponentsInChildren<MeshFilter>(true).First(item => item.name == "Sol").sharedMesh.bounds;
            Transform Place(string name, Vector3 from, Vector3 to)
            {
                Transform place = Group(group, name).transform;
                place.localPosition = from;
                place.localRotation = Quaternion.LookRotation(to - from);
                return place;
            }
            Vector3 On(Vector3 point) => root.InverseTransformPoint(desk.TransformPoint(point));
            float x = floor.extents.x - 0.45f, z = floor.extents.z - 0.45f, far = Mathf.Max(5.6f, front.size.x * 0.72f);
            Transform atDesk = Place("Bureau", On(new Vector3(-0.35f, 1.5f, -1.55f)), On(new Vector3(0.08f, 0.88f, 0.1f)));
            Transform atChair = Place("Chaise", On(new Vector3(-0.75f, 1.45f, -1.75f)), On(new Vector3(-0.1f, 0.6f, -0.45f)));
            Transform inRoom = Place("Piece", new Vector3(root.GetComponentInChildren<UpperFloorView>(true) != null ? -x * 0.7f : -x, 1.75f, -z), new Vector3(x * 0.35f, 0.75f, z * 0.6f));
            Transform outside = Place("Facade", new Vector3(front.center.x + front.size.x * 0.3f, 1.7f, front.min.z - far), new Vector3(front.center.x - front.size.x * 0.06f, 1.75f, front.min.z));
            Transform door = Place("Porte", new Vector3(front.max.x - 0.2f, 1.6f, front.min.z - 3.4f), new Vector3(front.max.x - 1.5f, 1.3f, front.min.z));
            var preview = new GameObject("Camera_Apercu");
            preview.transform.SetParent(group.transform, false);
            var camera = preview.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 160f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            preview.AddComponent<StylePreview>().Set("places", new UnityEngine.Object[] { atDesk, atDesk, atChair, inRoom, inRoom, outside, door, outside });
        }
    }
}
