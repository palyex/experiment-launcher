using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Les animaux (Outils/blender/animaux.py) et l'animalerie qui les confie (Outils/blender/animalerie.py).</summary>
    internal sealed class PetBuilder : ShopBuilder
    {
        public static readonly Vector3 ShopFront = new Vector3(-31f, -0.06f, 52.4f);

        private static readonly string[] Birds = { "perroquet", "hibou", "canard", "poussin", "pingouin" };

        public PetBuilder(ArtLibrary art, ProductBuilder products) : base(art, products, "animalerie") { }

        public PetLibrary BuildLibrary(PetLibrary library)
        {
            if (!AssetDatabase.IsValidFolder(ArtLibrary.Root + "/Prefabs/Animaux")) AssetDatabase.CreateFolder(ArtLibrary.Root + "/Prefabs", "Animaux");
            library.Set("pets", PetCatalog.All.Select(BuildPet).Cast<Object>().ToArray());
            EditorUtility.SetDirty(library);
            return library;
        }

        private PetView BuildPet(PetDefinition pet)
        {
            var root = new GameObject(pet.Name);
            Transform model = _products.Place("animal-" + pet.Id, root).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>());
            model.name = "Corps";
            Transform Part(int index) => model.Find("Rotor_x_" + index);
            root.AddComponent<PetView>().Set("petId", pet.Id).Set("body", model).Set("head", Part(1)).Set("tail", Part(6)).Set("foldsWings", Birds.Contains(pet.Id))
                .Set("legs", new Object[] { Part(2), Part(3), Part(4), Part(5) }).Set("wings", Part(7) != null ? new Object[] { Part(7), Part(8) } : new Object[0]);
            foreach (Transform item in root.GetComponentsInChildren<Transform>()) item.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ArtLibrary.Root}/Prefabs/Animaux/{pet.Id}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PetView>();
        }

        private Transform Item(GameObject parent, string id, Vector3 position, float yaw, Vector3 size, string label = null) =>
            Furniture(parent, id, position, yaw, size, label, "Voir les animaux", GameScreen.PetShop);

        /// <param name="front">Vitrine du magasin, dans la scène.</param>
        public PetShop BuildShop(PetLibrary library, Vector3 front)
        {
            var root = new GameObject("Animalerie");
            root.transform.position = front;
            const float half = ShopWidth / 2f, ground = 0.02f;
            Material plaster = _art.Lit("Animalerie_Mur", new Color32(246, 238, 220, 255), 0.12f), teal = _art.Lit("Animalerie_Accent", new Color32(24, 104, 100, 255), 0.2f), dark = _art.Lit("Animalerie_Facade", new Color32(18, 66, 66, 255), 0.4f);
            Material floor = _art.Lit("Animalerie_Sol", new Color32(226, 204, 170, 255), 0.42f, texture: "Bois", tiling: 0.9f), honey = _art.Lit("Animalerie_Miel", new Color32(242, 180, 62, 255), 0.12f);
            GameObject shell = BuildShell(root, plaster, teal, dark, floor, SoundId.PasBois);
            // Bande miel à mi-hauteur : elle fait le tour de la pièce et porte des empreintes sur le mur du fond.
            foreach (float side in new[] { -1f, 1f }) Box(shell, "Frise_" + side, new Vector3(0.02f, 0.16f, ShopDepth - 0.3f), new Vector3(side * (half - 0.1f), 2.3f, ShopDepth / 2f), honey, 0f);
            Box(shell, "Frise_Fond", new Vector3(ShopWidth - 0.2f, 0.16f, 0.02f), new Vector3(0f, 2.3f, ShopDepth - 0.1f), honey, 0f);

            GameObject room = Group(root, "Interieur");
            var residents = new System.Collections.Generic.List<Object>();
            void Resident(string id, Vector3 position, float yaw, float hover = 0f)
            {
                var pet = (PetView)PrefabUtility.InstantiatePrefab(library.Find(id), room.transform);
                pet.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                pet.Set("hover", hover);
                residents.Add(pet);
            }

            const float straw = ground + 0.08f;
            Item(room, "enclos-3", new Vector3(-3.7f, ground, 2.5f), 0f, new Vector3(2.6f, 0.52f, 1.7f), "Petit parc");
            Resident("lapin", new Vector3(-4.4f, straw, 2.7f), 160f);
            Resident("poussin", new Vector3(-3.6f, straw, 2.15f), 200f);
            Resident("poussin", new Vector3(-3.3f, straw, 2.45f), 130f);
            Resident("herisson", new Vector3(-2.95f, straw, 2.1f), 175f);
            Resident("hamster", new Vector3(-3.9f, straw, 1.95f), 190f);
            Item(room, "enclos-1", new Vector3(-half + 0.8f, ground, 5.6f), -90f, new Vector3(1.7f, 0.52f, 1.2f), "Enclos des chiens");
            Resident("chien-shiba", new Vector3(-half + 0.85f, straw, 5.25f), 100f);
            Resident("chien-dalmatien", new Vector3(-half + 0.75f, straw, 5.95f), 75f);
            Item(room, "enclos-2", new Vector3(-2.6f, ground, 5.4f), 0f, new Vector3(1.7f, 0.52f, 1.2f), "Enclos de la ferme");
            Resident("cochon", new Vector3(-3f, straw, 5.5f), 165f);
            Resident("mouton", new Vector3(-2.3f, straw, 5.35f), 200f);

            foreach (float x in new[] { -5.3f, -3.7f }) Item(room, x < -5f ? "rayon-1" : "rayon-2", new Vector3(x, ground, ShopDepth - 0.34f), 0f, new Vector3(1.55f, 2f, 0.42f), "Rayon");
            Item(room, "aquarium", new Vector3(-1.95f, ground, ShopDepth - 0.4f), 0f, new Vector3(1.36f, 1.44f, 0.54f));
            Item(room, "arbre", new Vector3(-0.3f, ground, ShopDepth - 0.5f), 0f, new Vector3(0.86f, 1.3f, 0.62f), "Arbre à chats");
            Resident("chat-noir", new Vector3(-0.04f, ground + 1.165f, ShopDepth - 0.45f), 195f);
            Resident("chat-roux", new Vector3(-0.62f, ground + 1.62f, ShopDepth - 0.36f), 170f);
            Item(room, "niche", new Vector3(half - 0.75f, ground, 7.9f), 90f, new Vector3(0.8f, 1.05f, 0.95f));
            Item(room, "perchoir", new Vector3(half - 0.7f, ground, 5f), 90f, new Vector3(0.5f, 1.2f, 0.5f), "Perchoir");
            Item(room, "perchoir", new Vector3(half - 0.7f, ground, 6.2f), 90f, new Vector3(0.5f, 1.2f, 0.5f), "Perchoir");
            Resident("perroquet", new Vector3(half - 0.7f, ground + 1.235f, 4.98f), -100f);
            Resident("hibou", new Vector3(half - 0.7f, ground + 1.235f, 6.18f), -80f);
            Item(room, "comptoir", new Vector3(4.6f, ground, 2.8f), 90f, new Vector3(2.1f, 1.05f, 0.7f), "Comptoir");
            Item(room, "panier-1", new Vector3(3.1f, ground, 0.9f), 0f, new Vector3(0.7f, 0.22f, 0.56f));
            Resident("renard", new Vector3(3.1f, ground + 0.17f, 0.88f), 190f);
            Item(room, "panier-2", new Vector3(2.1f, ground, 0.8f), 0f, new Vector3(0.7f, 0.22f, 0.56f));
            Item(room, "bac", new Vector3(-1.75f, ground, 0.7f), 0f, new Vector3(0.62f, 0.5f, 0.46f), "Bac à balles");
            Resident("panda-roux", new Vector3(0.9f, ground, 8.1f), 200f);

            Item(room, "empreintes", new Vector3(0.05f, 0.0212f, 1.25f), 24f, Vector3.zero);
            Box(room, "Tapis", new Vector3(3.6f, 0.012f, 2.6f), new Vector3(2.5f, 0.026f, 6.5f), honey, 0.004f);
            var stage = new Vector3(2.5f, ground, 6.7f);
            Item(room, "socle", stage, 0f, new Vector3(1f, 0.8f, 1f), "Podium");
            GameObject turning = Group(room, "Podium", stage + Vector3.up * 0.153f, 180f), pivot = Group(turning, "Rotation");
            Vector2[] panels = { new Vector2(-4.2f, 2.4f), new Vector2(0f, 2.4f), new Vector2(4.2f, 2.4f), new Vector2(-4.2f, 6.2f), new Vector2(0.2f, 6.2f), new Vector2(4.2f, 6.2f) };
            ReflectionProbe probe = BuildLight(room, stage, 0.35f, panels);

            Vector3 feet = stage + Vector3.up * 0.153f;
            Transform eye = Eye(root, "Vue", feet + new Vector3(0f, 0.62f, -2.05f), feet + new Vector3(0f, 0.27f, 0f));
            Camera camera = StageCamera(root);
            camera.transform.SetPositionAndRotation(eye.position, eye.rotation);
            Object.DestroyImmediate(eye.gameObject);
            Finish(shell);
            return root.AddComponent<PetShop>().Set("library", library).Set("residents", residents.ToArray()).Set("podium", pivot.transform).Set("reflections", probe).Set("view", camera).Define(Inside(front));
        }
    }
}
