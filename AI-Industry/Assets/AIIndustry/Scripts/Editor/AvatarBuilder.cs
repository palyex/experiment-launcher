using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AIIndustry.Editor
{
    /// <summary>Le bonhomme des joueurs, ses vêtements (Outils/blender/vetements.py) et le magasin qui les vend.</summary>
    internal sealed class AvatarBuilder : SceneBuilder
    {
        private readonly ProductBuilder _products;

        public AvatarBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        private static readonly Dictionary<string, Color32> Colours = new Dictionary<string, Color32>
        {
            ["peau-jaune"] = new Color32(255, 204, 38, 255), ["peau-orange"] = new Color32(255, 140, 50, 255), ["peau-corail"] = new Color32(240, 88, 72, 255), ["peau-rose"] = new Color32(255, 138, 190, 255), ["peau-violette"] = new Color32(150, 98, 240, 255),
            ["peau-bleue"] = new Color32(66, 132, 255, 255), ["peau-turquoise"] = new Color32(48, 206, 204, 255), ["peau-verte"] = new Color32(92, 196, 86, 255), ["peau-blanche"] = new Color32(238, 236, 230, 255), ["peau-noire"] = new Color32(48, 48, 54, 255),
            ["tissu-blanc"] = new Color32(238, 238, 234, 255), ["tissu-noir"] = new Color32(34, 35, 40, 255), ["tissu-rouge"] = new Color32(196, 42, 44, 255), ["tissu-bleu"] = new Color32(44, 88, 178, 255), ["tissu-vert"] = new Color32(44, 122, 82, 255),
            ["tissu-violet"] = new Color32(116, 70, 184, 255), ["tissu-orange"] = new Color32(238, 122, 44, 255), ["tissu-or"] = new Color32(222, 172, 74, 255),
            ["bas-jean"] = new Color32(58, 84, 130, 255), ["bas-noir"] = new Color32(36, 37, 42, 255), ["bas-beige"] = new Color32(196, 172, 132, 255), ["bas-rouge"] = new Color32(176, 40, 42, 255)
        };

        public AvatarLibrary BuildLibrary(AvatarLibrary library)
        {
            library.Set("skin", _products.Material("PullAmi")).Set("top", _products.Material("TissuHaut")).Set("bottom", _products.Material("TissuBas"));
            library.Define(AvatarCatalog.All.Select(item => new AvatarLibrary.Entry
            {
                id = item.Id,
                material = Colours.TryGetValue(item.Id, out Color32 color)
                    ? item.Slot == AvatarSlot.Skin ? _art.Lit("Avatar_" + item.Id, color, 0.34f) : _art.Lit("Avatar_" + item.Id, color, item.Id == "tissu-or" ? 0.6f : 0.08f, item.Id == "tissu-or" ? 0.75f : 0f) : null,
                model = item.Id.EndsWith("-aucun") || item.Slot == AvatarSlot.Skin || item.Slot == AvatarSlot.TopColor ? null : _products.Prefab(item.Slot == AvatarSlot.Bottom ? "bas" : item.Id)
            }).ToArray());
            EditorUtility.SetDirty(library);
            return library;
        }

        public AvatarView BuildAvatar(AvatarLibrary library)
        {
            var root = new GameObject("Personnage");
            Transform body = _products.Place("ami", root).transform;
            PrefabUtility.UnpackPrefabInstance(body.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(body.GetComponent<ProductModel>());
            Transform Limb(int index) => root.transform.Find("Rotor_x_" + index);
            foreach (Transform part in body.Cast<Transform>().ToArray()) part.SetParent(root.transform, false);
            Object.DestroyImmediate(body.gameObject);
            root.AddComponent<AvatarView>().Set("library", library).Set("skull", Limb(1)).Set("leftArm", Limb(2)).Set("rightArm", Limb(3)).Set("leftLeg", Limb(4)).Set("rightLeg", Limb(5));
            foreach (Transform item in root.GetComponentsInChildren<Transform>()) item.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ArtLibrary.Root + "/Prefabs/Personnage.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<AvatarView>();
        }

        // ---------- Magasin ----------

        /// <summary>Dimensions du magasin, et position de sa vitrine dans la scène.</summary>
        public const float ShopWidth = 13f, ShopDepth = 9f, ShopHeight = 3.6f;
        public static readonly Vector3 ShopFront = new Vector3(0f, -0.06f, 52.4f);

        private Transform Furniture(GameObject parent, string id, Vector3 position, float yaw, Vector3 size, string label = null)
        {
            ProductModel model = _products.Place("magasin-" + id, parent);
            Transform item = model.transform;
            Object.DestroyImmediate(model);
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (size != Vector3.zero) Collider(item.gameObject, size, new Vector3(0f, size.y / 2f, 0f));
            if (label != null) item.gameObject.AddComponent<ScreenInteractable>().Set("displayName", label).Set("actionText", "Essayer des tenues").Set("screen", GameScreen.Wardrobe);
            return item;
        }

        public ClothesShop BuildShop(AvatarView avatar)
        {
            var root = new GameObject("Magasin_Vetements");
            root.transform.position = ShopFront;
            const float half = ShopWidth / 2f, wall = 0.18f, door = 2.4f;
            Material plaster = _art.Lit("Magasin_Mur", new Color32(240, 234, 224, 255), 0.12f), accent = _art.Lit("Magasin_Accent", new Color32(176, 62, 48, 255), 0.16f), dark = _art.Lit("Magasin_Facade", new Color32(38, 40, 48, 255), 0.4f);
            Material parquet = _art.Lit("Magasin_Sol", new Color32(214, 184, 148, 255), 0.4f, texture: "Bois", tiling: 0.9f), glass = _products.Material("Verre");

            GameObject shell = Group(root, "Murs");
            Surface(Box(shell, "Sol", new Vector3(ShopWidth, 0.12f, ShopDepth), new Vector3(0f, 0.02f - 0.06f, ShopDepth / 2f), parquet, 0f, true), SoundId.PasBois);
            Box(shell, "Plafond", new Vector3(ShopWidth + 0.5f, 0.24f, ShopDepth + 0.5f), new Vector3(0f, ShopHeight + 0.12f, ShopDepth / 2f), plaster, 0f, true);
            Box(shell, "Toit", new Vector3(ShopWidth + 0.7f, 0.5f, ShopDepth + 0.7f), new Vector3(0f, ShopHeight + 0.45f, ShopDepth / 2f), dark, 0.02f);
            Box(shell, "Fond", new Vector3(ShopWidth, ShopHeight, wall), new Vector3(0f, ShopHeight / 2f, ShopDepth), accent, 0f, true, true);
            foreach (float side in new[] { -1f, 1f })
            {
                string name = side < 0f ? "Ouest" : "Est";
                Box(shell, "Mur_" + name, new Vector3(wall, ShopHeight, ShopDepth), new Vector3(side * half, ShopHeight / 2f, ShopDepth / 2f), plaster, 0f, true, true);
                Box(shell, "Bardage_" + name, new Vector3(0.05f, ShopHeight, ShopDepth + 0.3f), new Vector3(side * (half + wall / 2f + 0.03f), ShopHeight / 2f, ShopDepth / 2f), dark, 0f);
                // Vitrine : grande vitre, montants fins
                float width = half - door / 2f, middle = side * (door / 2f + width / 2f);
                Box(shell, "Vitre_" + name, new Vector3(width, 2.7f, 0.03f), new Vector3(middle, 0.2f + 1.35f, 0f), glass, 0f, true);
                Box(shell, "Socle_" + name, new Vector3(width, 0.22f, 0.24f), new Vector3(middle, 0.11f, 0f), dark, 0.01f, true);
                for (int i = 0; i < 3; i++) Box(shell, $"Montant_{name}_{i}", new Vector3(0.07f, 2.9f, 0.1f), new Vector3(side * (door / 2f + i * (width - 0.04f) / 2f), 1.45f, 0f), dark, 0.008f, true);
            }
            Box(shell, "Bandeau", new Vector3(ShopWidth + 0.4f, 1.2f, 0.32f), new Vector3(0f, 2.9f + 0.6f, -0.02f), dark, 0.01f, true);
            Furniture(root, "enseigne", new Vector3(0f, 3.48f, -0.25f), 0f, Vector3.zero);
            Box(root, "Auvent", new Vector3(3.4f, 0.08f, 1.1f), new Vector3(0f, 2.86f, -0.6f), dark, 0.01f);
            Box(root, "Paillasson", new Vector3(1.9f, 0.015f, 0.9f), new Vector3(0f, 0.022f, 0.7f), _art.Lit("Magasin_Paillasson", new Color32(52, 50, 50, 255), 0.03f), 0.004f);

            GameObject room = Group(root, "Interieur");
            Furniture(room, "portant-1", new Vector3(-half + 0.55f, 0.02f, 2.6f), 90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Furniture(room, "portant-2", new Vector3(-half + 0.55f, 0.02f, 4.7f), 90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Furniture(room, "portant-1", new Vector3(-3.1f, 0.02f, 3.5f), 0f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Furniture(room, "portant-2", new Vector3(-3.1f, 0.02f, 5.8f), 0f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            foreach (float x in new[] { -4.7f, -3f }) Shelf(room, new Vector3(x, 0.02f, ShopDepth - 0.3f));
            Furniture(room, "comptoir", new Vector3(4.5f, 0.02f, 2.8f), -90f, new Vector3(2.1f, 1.05f, 0.7f), "Comptoir");
            foreach (float x in new[] { 1.4f, 2.5f, 3.6f }) Furniture(room, "miroir", new Vector3(x, 0.02f, ShopDepth - 0.14f), 180f, new Vector3(1.06f, 2.1f, 0.08f));

            foreach (float z in new[] { 2f, 3.6f }) Furniture(room, "etagere", new Vector3(half - 0.3f, 0.02f, z), -90f, new Vector3(1.55f, 2f, 0.36f), "Étagère");
            Furniture(room, "portant-2", new Vector3(half - 0.55f, 0.02f, 6.2f), -90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Box(room, "Tapis", new Vector3(3.6f, 0.012f, 2.6f), new Vector3(2.5f, 0.026f, 6.5f), _art.Lit("Magasin_Tapis", new Color32(74, 26, 28, 255), 0.03f), 0.004f);
            Box(room, "Allee", new Vector3(1.5f, 0.01f, 4.2f), new Vector3(0f, 0.024f, 3.6f), _art.Lit("Magasin_Paillasson", new Color32(52, 50, 50, 255), 0.03f), 0.004f);
            // Banquette, au milieu, pour attendre son tour
            Box(room, "Banquette_Assise", new Vector3(1.7f, 0.16f, 0.62f), new Vector3(-0.35f, 0.42f, 7.2f), accent, 0.05f, true);
            Box(room, "Banquette_Pied", new Vector3(1.5f, 0.32f, 0.46f), new Vector3(-0.35f, 0.18f, 7.2f), dark, 0.01f, true);
            // Fil rouge tendu au plafond, de l'entrée au miroir
            Box(room, "Fil", new Vector3(0.05f, 0.05f, ShopDepth - 0.4f), new Vector3(-1.9f, ShopHeight - 0.09f, ShopDepth / 2f), _art.Emissive("Magasin_Fil", new Color32(255, 64, 54, 255), 1.6f), 0f);
            Box(room, "Fil_Fond", new Vector3(0.05f, ShopHeight - 0.1f, 0.05f), new Vector3(-1.9f, ShopHeight / 2f, ShopDepth - 0.13f), _art.Emissive("Magasin_Fil", new Color32(255, 64, 54, 255), 1.6f), 0f);

            var stage = new Vector3(2.5f, 0.02f, 6.7f);
            Furniture(room, "socle", stage, 0f, new Vector3(0.84f, 1.7f, 0.84f), "Votre tenue");
            GameObject pivot = Group(room, "Mannequin", stage + Vector3.up * 0.12f, 180f), turning = Group(pivot, "Rotation");
            var mannequin = (AvatarView)PrefabUtility.InstantiatePrefab(avatar, turning.transform);
            mannequin.transform.localPosition = Vector3.zero;

            // Vêtements exposés en vitrine et sur les étagères
            foreach ((string id, Vector3 position, float yaw) in new[] { ("tete-casquette", new Vector3(-5.1f, 0.62f, 8.7f), 180f), ("tete-bonnet", new Vector3(-4.3f, 0.62f, 8.7f), 180f), ("tete-haut-de-forme", new Vector3(-3.35f, 1.0f, 8.7f), 180f), ("tete-chantier", new Vector3(-2.65f, 1.0f, 8.7f), 180f) })
            {
                Transform hat = _products.Place(id, room).transform;
                Object.DestroyImmediate(hat.GetComponent<ProductModel>());
                hat.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            }

            Material tube = _art.Emissive("Magasin_Spot", new Color32(255, 240, 218, 255), 3.2f);
            foreach (Vector2 place in new[] { new Vector2(-4.2f, 2.4f), new Vector2(0f, 2.4f), new Vector2(4.2f, 2.4f), new Vector2(-4.2f, 6.2f), new Vector2(0.2f, 6.2f), new Vector2(4.2f, 6.2f) })
            {
                Box(room, $"Dalle_{place.x}_{place.y}", new Vector3(1.3f, 0.03f, 0.3f), new Vector3(place.x, ShopHeight - 0.02f, place.y), tube, 0f);
                PointLight(room, "Lumiere", new Vector3(place.x, ShopHeight - 1.35f, place.y), new Color(1f, 0.92f, 0.82f), 4.2f, 7f, false);
            }
            Light key = Group(room, "Projecteur", stage + new Vector3(-1.4f, 3.1f, -2.6f)).AddComponent<Light>();
            key.transform.LookAt(root.transform.TransformPoint(stage + Vector3.up * 0.9f));
            key.type = LightType.Spot;
            key.spotAngle = 52f;
            key.innerSpotAngle = 24f;
            key.range = 8f;
            key.intensity = 46f;
            key.color = new Color(1f, 0.96f, 0.9f);
            key.shadows = LightShadows.Soft;

            var probe = Group(room, "Reflets", new Vector3(0f, 1.7f, ShopDepth / 2f)).AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(ShopWidth, ShopHeight + 0.6f, ShopDepth);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.importance = 2;

            Transform Eye(string name, Vector3 from, Vector3 to)
            {
                Transform eye = Group(root, name, from).transform;
                eye.LookAt(root.transform.TransformPoint(to));
                return eye;
            }
            Vector3 feet = stage + Vector3.up * 0.12f;
            Transform whole = Eye("Vue_En_Pied", feet + new Vector3(0f, 1.2f, -3.75f), feet + new Vector3(0f, 0.96f, 0f)), face = Eye("Vue_Visage", feet + new Vector3(0f, 1.62f, -2.05f), feet + new Vector3(0f, 1.46f, 0f));
            var camera = Group(root, "Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 36f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Finish(shell);
            Vector3 middleOfShop = ShopFront + new Vector3(0f, ShopHeight / 2f, ShopDepth / 2f);
            return root.AddComponent<ClothesShop>().Set("mannequin", mannequin).Set("podium", turning.transform).Set("reflections", probe).Set("view", camera).Set("places", new Object[] { whole, face })
                .Define(new Bounds(middleOfShop, new Vector3(ShopWidth, ShopHeight + 1f, ShopDepth)));
        }

        private void Shelf(GameObject room, Vector3 position) => Furniture(room, "etagere", position, 180f, new Vector3(1.55f, 2f, 0.36f), "Étagère");
    }
}
