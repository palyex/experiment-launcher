using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Le bonhomme des joueurs, ses vêtements (Outils/blender/vetements.py) et le magasin qui les vend.</summary>
    internal sealed class AvatarBuilder : ShopBuilder
    {
        public AvatarBuilder(ArtLibrary art, ProductBuilder products) : base(art, products, "magasin") { }

        private static readonly Dictionary<string, Color32> Colours = new Dictionary<string, Color32>
        {
            ["peau-jaune"] = new Color32(255, 204, 38, 255), ["peau-orange"] = new Color32(255, 140, 50, 255), ["peau-corail"] = new Color32(240, 88, 72, 255), ["peau-rose"] = new Color32(255, 138, 190, 255), ["peau-violette"] = new Color32(150, 98, 240, 255),
            ["peau-bleue"] = new Color32(66, 132, 255, 255), ["peau-turquoise"] = new Color32(48, 206, 204, 255), ["peau-verte"] = new Color32(92, 196, 86, 255), ["peau-blanche"] = new Color32(238, 236, 230, 255), ["peau-noire"] = new Color32(48, 48, 54, 255),
            ["peau-menthe"] = new Color32(150, 226, 190, 255), ["peau-lavande"] = new Color32(194, 172, 246, 255), ["peau-chocolat"] = new Color32(122, 78, 52, 255), ["peau-sable"] = new Color32(232, 192, 150, 255), ["peau-argent"] = new Color32(206, 212, 220, 255), ["peau-or"] = new Color32(236, 184, 78, 255),
            ["teinture-brun"] = new Color32(92, 58, 36, 255), ["teinture-noir"] = new Color32(32, 30, 34, 255), ["teinture-blond"] = new Color32(232, 192, 104, 255), ["teinture-roux"] = new Color32(196, 92, 40, 255),
            ["teinture-blanc"] = new Color32(236, 234, 230, 255), ["teinture-rose"] = new Color32(246, 122, 176, 255), ["teinture-bleu"] = new Color32(62, 120, 232, 255), ["teinture-vert"] = new Color32(84, 190, 110, 255),
            ["tissu-blanc"] = new Color32(238, 238, 234, 255), ["tissu-noir"] = new Color32(34, 35, 40, 255), ["tissu-rouge"] = new Color32(196, 42, 44, 255), ["tissu-bleu"] = new Color32(44, 88, 178, 255), ["tissu-vert"] = new Color32(44, 122, 82, 255),
            ["tissu-violet"] = new Color32(116, 70, 184, 255), ["tissu-orange"] = new Color32(238, 122, 44, 255), ["tissu-or"] = new Color32(222, 172, 74, 255),
            ["bas-jean"] = new Color32(58, 84, 130, 255), ["bas-noir"] = new Color32(36, 37, 42, 255), ["bas-beige"] = new Color32(196, 172, 132, 255), ["bas-rouge"] = new Color32(176, 40, 42, 255), ["bas-gris"] = new Color32(132, 136, 144, 255), ["bas-blanc"] = new Color32(234, 232, 226, 255), ["bas-kaki"] = new Color32(98, 102, 68, 255),
            ["court-bleu"] = new Color32(40, 92, 176, 255), ["court-rouge"] = new Color32(190, 48, 46, 255), ["court-vert"] = new Color32(46, 130, 88, 255)
        };

        public AvatarLibrary BuildLibrary(AvatarLibrary library)
        {
            library.Set("skin", _products.Material("PullAmi")).Set("top", _products.Material("TissuHaut")).Set("bottom", _products.Material("TissuBas")).Set("hair", _products.Material("Cheveux"));
            library.Define(AvatarCatalog.All.Select(item => new AvatarLibrary.Entry
            {
                id = item.Id,
                material = Colours.TryGetValue(item.Id, out Color32 color) ? Fabric(item, color) : null,
                model = item.Id.EndsWith("-aucun") || item.Slot == AvatarSlot.Skin || item.Slot == AvatarSlot.TopColor || item.Slot == AvatarSlot.HairColor ? null
                    : _products.Prefab(item.Slot != AvatarSlot.Bottom ? item.Id : item.Id.StartsWith("court-") ? "bas-court" : "bas")
            }).ToArray());
            EditorUtility.SetDirty(library);
            return library;
        }

        private Material Fabric(AvatarItem item, Color32 color)
        {
            bool isMetal = item.Id == "tissu-or" || item.Id == "peau-or" || item.Id == "peau-argent";
            float smoothness = isMetal ? 0.6f : item.Slot == AvatarSlot.Skin ? 0.34f : item.Slot == AvatarSlot.HairColor ? 0.38f : 0.08f;
            return _art.Lit("Avatar_" + item.Id, color, smoothness, isMetal ? 0.75f : 0f);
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

        /// <summary>Position de la vitrine dans la scène.</summary>
        public static readonly Vector3 ShopFront = new Vector3(0f, -0.06f, 52.4f);

        private Transform Item(GameObject parent, string id, Vector3 position, float yaw, Vector3 size, string label = null) => Furniture(parent, id, position, yaw, size, label, "Essayer des tenues");

        /// <param name="front">Vitrine du magasin, dans la scène.</param>
        public ClothesShop BuildShop(AvatarView avatar, Vector3 front)
        {
            var root = new GameObject("Magasin_Vetements");
            root.transform.position = front;
            const float half = ShopWidth / 2f;
            Material plaster = _art.Lit("Magasin_Mur", new Color32(240, 234, 224, 255), 0.12f), accent = _art.Lit("Magasin_Accent", new Color32(176, 62, 48, 255), 0.16f), dark = _art.Lit("Magasin_Facade", new Color32(38, 40, 48, 255), 0.4f);
            Material parquet = _art.Lit("Magasin_Sol", new Color32(214, 184, 148, 255), 0.4f, texture: "Bois", tiling: 0.9f);
            GameObject shell = BuildShell(root, plaster, accent, dark, parquet, SoundId.PasBois);

            GameObject room = Group(root, "Interieur");
            Item(room, "portant-1", new Vector3(-half + 0.55f, 0.02f, 2.6f), 90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Item(room, "portant-2", new Vector3(-half + 0.55f, 0.02f, 4.7f), 90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Item(room, "portant-1", new Vector3(-3.1f, 0.02f, 3.5f), 0f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Item(room, "portant-2", new Vector3(-3.1f, 0.02f, 5.8f), 0f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            foreach (float x in new[] { -4.7f, -3f }) Shelf(room, new Vector3(x, 0.02f, ShopDepth - 0.3f));
            Item(room, "comptoir", new Vector3(4.5f, 0.02f, 2.8f), -90f, new Vector3(2.1f, 1.05f, 0.7f), "Comptoir");
            foreach (float x in new[] { 1.4f, 2.5f, 3.6f }) Item(room, "miroir", new Vector3(x, 0.02f, ShopDepth - 0.14f), 180f, new Vector3(1.06f, 2.1f, 0.08f));

            foreach (float z in new[] { 2f, 3.6f }) Item(room, "etagere", new Vector3(half - 0.3f, 0.02f, z), -90f, new Vector3(1.55f, 2f, 0.36f), "Étagère");
            Item(room, "portant-2", new Vector3(half - 0.55f, 0.02f, 6.2f), -90f, new Vector3(1.6f, 1.5f, 0.55f), "Portant");
            Box(room, "Tapis", new Vector3(3.6f, 0.012f, 2.6f), new Vector3(2.5f, 0.026f, 6.5f), _art.Lit("Magasin_Tapis", new Color32(74, 26, 28, 255), 0.03f), 0.004f);
            Box(room, "Allee", new Vector3(1.5f, 0.01f, 4.2f), new Vector3(0f, 0.024f, 3.6f), _art.Lit("Magasin_Paillasson", new Color32(52, 50, 50, 255), 0.03f), 0.004f);
            // Banquette, au milieu, pour attendre son tour
            Box(room, "Banquette_Assise", new Vector3(1.7f, 0.16f, 0.62f), new Vector3(-0.35f, 0.42f, 7.2f), accent, 0.05f, true);
            Box(room, "Banquette_Pied", new Vector3(1.5f, 0.32f, 0.46f), new Vector3(-0.35f, 0.18f, 7.2f), dark, 0.01f, true);
            // Fil rouge tendu au plafond, de l'entrée au miroir
            Box(room, "Fil", new Vector3(0.05f, 0.05f, ShopDepth - 0.4f), new Vector3(-1.9f, ShopHeight - 0.09f, ShopDepth / 2f), _art.Emissive("Magasin_Fil", new Color32(255, 64, 54, 255), 1.6f), 0f);
            Box(room, "Fil_Fond", new Vector3(0.05f, ShopHeight - 0.1f, 0.05f), new Vector3(-1.9f, ShopHeight / 2f, ShopDepth - 0.13f), _art.Emissive("Magasin_Fil", new Color32(255, 64, 54, 255), 1.6f), 0f);

            var stage = new Vector3(2.5f, 0.02f, 6.7f);
            Item(room, "socle", stage, 0f, new Vector3(0.84f, 1.7f, 0.84f), "Votre tenue");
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

            Vector2[] panels = { new Vector2(-4.2f, 2.4f), new Vector2(0f, 2.4f), new Vector2(4.2f, 2.4f), new Vector2(-4.2f, 6.2f), new Vector2(0.2f, 6.2f), new Vector2(4.2f, 6.2f) };
            ReflectionProbe probe = BuildLight(room, stage, 0.9f, panels);
            Vector3 feet = stage + Vector3.up * 0.12f;
            Transform whole = Eye(root, "Vue_En_Pied", feet + new Vector3(0f, 1.2f, -3.75f), feet + new Vector3(0f, 0.96f, 0f)), face = Eye(root, "Vue_Visage", feet + new Vector3(0f, 1.62f, -2.05f), feet + new Vector3(0f, 1.46f, 0f)), low = Eye(root, "Vue_Pieds", feet + new Vector3(0f, 0.72f, -1.7f), feet + new Vector3(0f, 0.2f, 0f));
            Camera camera = StageCamera(root);
            Finish(shell);
            return root.AddComponent<ClothesShop>().Set("mannequin", mannequin).Set("podium", turning.transform).Set("reflections", probe).Set("view", camera).Set("places", new Object[] { whole, face, low })
                .Define(Inside(front));
        }

        private void Shelf(GameObject room, Vector3 position) => Item(room, "etagere", position, 180f, new Vector3(1.55f, 2f, 0.36f), "Étagère");
    }
}
