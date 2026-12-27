using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit la chambre de départ. Repère : X vers l'est, Z vers le nord, origine au centre du sol.
    /// La fenêtre est au nord, le bureau à l'est, le lit à l'ouest, la porte au sud.
    /// </summary>
    internal sealed class BedroomBuilder : SceneBuilder
    {
        private const float HalfX = 2.2f, HalfZ = 1.9f, Height = 2.5f, Wall = 0.16f;

        private readonly HardwareBuilder _hardware;
        private readonly OutsideBuilder _outside;
        private readonly ProductBuilder _products;
        private DeviceView _breaker;

        public BedroomBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art)
        {
            _products = products;
            _hardware = hardware;
            _outside = outside;
        }

        public PlayerSpaceView Build()
        {
            var root = new GameObject("Espace_Chambre");
            BuildShell(Group(root, "Structure"));
            _breaker = BuildPowerPanel(Group(root, "Tableau_Electrique", new Vector3(0.42f, 1.5f, -HalfZ), 180f)); // tout le reste en dépend
            BuildWindow(Group(root, "Fenetre", new Vector3(0.45f, 0f, HalfZ)));
            BuildDoor(Group(root, "Porte", new Vector3(-0.9f, 0f, -HalfZ), 180f));
            BuildBed(Group(root, "Lit", new Vector3(-1.66f, 0f, 0.86f)));
            BuildNightstand(Group(root, "Chevet", new Vector3(-0.88f, 0f, 1.66f)));
            BuildWardrobe(Group(root, "Armoire", new Vector3(1.66f, 0f, -1.59f), 180f));
            BuildBoxes(Group(root, "Cartons", new Vector3(-1.84f, 0f, -1.5f)));
            BuildDecoration(Group(root, "Decoration"));
            BuildDesk(Group(root, "Bureau", new Vector3(1.79f, 0f, 0.1f), 90f));
            BuildChair(Group(root, "Chaise", new Vector3(1.12f, 0f, 0.3f), 68f));
            BuildCeilingLight(Group(root, "Plafonnier", new Vector3(0f, Height, 0f)));
            BuildElectricity(root);
            BuildCooling(root);
            BuildAmbience(Group(root, "Ambiance"));
            _outside.BuildPlayerPlot(root);
            _hardware.BuildWorkbench(Group(root, "Etabli", new Vector3(1.55f, 0f, 1.5f)));

            var spawn = new GameObject("Point_Depart");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.SetPositionAndRotation(new Vector3(-0.75f, 0.02f, -1.2f), Quaternion.Euler(0f, 58f, 0f));

            Finish(root);

            return root.AddComponent<PlayerSpaceView>().Set("displayName", "Chambre").Set("spawnPoint", spawn.transform);
        }

        // ---------- Structure ----------

        private void BuildShell(GameObject parent)
        {
            Material floor = _art.Lit("Plancher", new Color32(226, 214, 200, 255), 0.42f, texture: "Plancher", normalMap: "Plancher_Normales", normalScale: 0.6f, tiling: 0.62f);
            float outerX = HalfX * 2f + Wall * 2f, midY = Height / 2f;
            Surface(Box(parent, "Sol", new Vector3(outerX, 0.1f, HalfZ * 2f + Wall * 2f), new Vector3(0f, -0.05f, 0f), floor, 0f, true), SoundId.PasBois);
            Box(parent, "Plafond", new Vector3(outerX, 0.1f, HalfZ * 2f + Wall * 2f), new Vector3(0f, Height + 0.05f, 0f), _white, 0f, true);
            Box(parent, "Mur_Est", new Vector3(Wall, Height, HalfZ * 2f), new Vector3(HalfX + Wall / 2f, midY, 0f), _wall, 0f, true);
            Box(parent, "Mur_Ouest", new Vector3(Wall, Height, HalfZ * 2f), new Vector3(-HalfX - Wall / 2f, midY, 0f), _accentWall, 0f, true);

            // Mur nord : ouverture de 1,40 x 1,25 m pour la fenêtre. Mur sud : 0,86 x 2,06 m pour la porte.
            WallWithOpening(parent, "Mur_Nord", HalfZ + Wall / 2f, 0.45f, 1.4f, 0.9f, 2.15f);
            WallWithOpening(parent, "Mur_Sud", -HalfZ - Wall / 2f, -0.9f, 0.86f, 0f, 2.06f);

            var skirting = new List<Block>
            {
                new Block(new Vector3(0.014f, 0.08f, HalfZ * 2f), new Vector3(HalfX - 0.007f, 0.04f, 0f)),
                new Block(new Vector3(0.014f, 0.08f, HalfZ * 2f), new Vector3(-HalfX + 0.007f, 0.04f, 0f)),
                new Block(new Vector3(HalfX * 2f, 0.08f, 0.014f), new Vector3(0f, 0.04f, HalfZ - 0.007f)),
                new Block(new Vector3(0.80f, 0.08f, 0.014f), new Vector3(-1.80f, 0.04f, -HalfZ + 0.007f)),
                new Block(new Vector3(2.60f, 0.08f, 0.014f), new Vector3(0.90f, 0.04f, -HalfZ + 0.007f))
            };
            Part(parent, "Plinthes", Blocks("Plinthes", 0.003f, skirting.ToArray()), Vector3.zero, _white);
        }

        private void WallWithOpening(GameObject parent, string name, float z, float centerX, float width, float bottom, float top)
        {
            float left = -HalfX - Wall, right = HalfX + Wall, a = centerX - width / 2f, b = centerX + width / 2f;
            Box(parent, name + "_Gauche", new Vector3(a - left, Height, Wall), new Vector3((a + left) / 2f, Height / 2f, z), _wall, 0f, true);
            Box(parent, name + "_Droite", new Vector3(right - b, Height, Wall), new Vector3((b + right) / 2f, Height / 2f, z), _wall, 0f, true);
            Box(parent, name + "_Haut", new Vector3(width, Height - top, Wall), new Vector3(centerX, (Height + top) / 2f, z), _wall, 0f, true);
            if (bottom > 0f) Box(parent, name + "_Bas", new Vector3(width, bottom, Wall), new Vector3(centerX, bottom / 2f, z), _wall, 0f, true);
        }

        private void BuildWindow(GameObject parent)
        {
            Part(parent, "Cadre", Blocks("Fenetre_Cadre", 0.006f,
                new Block(new Vector3(1.4f, 0.06f, 0.07f), new Vector3(0f, 0.93f, 0.09f)),
                new Block(new Vector3(1.4f, 0.06f, 0.07f), new Vector3(0f, 2.12f, 0.09f)),
                new Block(new Vector3(0.06f, 1.25f, 0.07f), new Vector3(-0.67f, 1.525f, 0.09f)),
                new Block(new Vector3(0.06f, 1.25f, 0.07f), new Vector3(0.67f, 1.525f, 0.09f)),
                new Block(new Vector3(0.09f, 1.25f, 0.07f), new Vector3(0f, 1.525f, 0.09f)),
                new Block(new Vector3(0.018f, 0.1f, 0.03f), new Vector3(0f, 1.5f, 0.04f))), Vector3.zero, _white);
            Box(parent, "Appui", new Vector3(1.5f, 0.03f, 0.2f), new Vector3(0f, 0.9f, 0f), _white, 0.006f, true);
            Box(parent, "Vitre", new Vector3(1.3f, 1.16f, 0.008f), new Vector3(0f, 1.525f, 0.1f),
                _art.Transparent("Vitre", new Color(0.8f, 0.9f, 0.95f, 0.06f), 0.95f, true), 0f, true)
                .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Tringle et rideaux
            Material linen = _art.Lit("Tissu_Rideau", new Color32(206, 200, 184, 255), 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.4f, tiling: 4f, doubleSided: true);
            Part(parent, "Tringle", Cable("Tringle", 0.011f, new Vector3(-1.05f, 2.27f, -0.09f), new Vector3(1.05f, 2.27f, -0.09f)), Vector3.zero, _metal);
            Mesh curtain = Curtain("Rideau", 0.36f, 1.62f, 5, 0.03f);
            Part(parent, "Rideau_Gauche", curtain, new Vector3(-0.86f, 2.28f, -0.09f), linen);
            Part(parent, "Rideau_Droit", curtain, new Vector3(0.86f, 2.28f, -0.09f), linen);

            // Radiateur
            var fins = new List<Block>();
            for (int i = 0; i < 13; i++) fins.Add(new Block(new Vector3(0.062f, 0.52f, 0.07f), new Vector3(-0.42f + i * 0.07f, 0.42f, -0.07f)));
            fins.Add(new Block(new Vector3(0.9f, 0.03f, 0.05f), new Vector3(0f, 0.2f, -0.07f)));
            GameObject radiator = Part(parent, "Radiateur", Blocks("Radiateur", 0.014f, fins.ToArray()), Vector3.zero, _white);
            Collider(radiator, new Vector3(0.92f, 0.56f, 0.09f), new Vector3(0f, 0.42f, -0.07f));
        }

        private void BuildDoor(GameObject parent)
        {
            Part(parent, "Encadrement", Blocks("Porte_Encadrement", 0.005f,
                new Block(new Vector3(0.08f, 2.13f, 0.2f), new Vector3(-0.44f, 1.065f, 0.08f)),
                new Block(new Vector3(0.08f, 2.13f, 0.2f), new Vector3(0.44f, 1.065f, 0.08f)),
                new Block(new Vector3(0.96f, 0.08f, 0.2f), new Vector3(0f, 2.09f, 0.08f))), Vector3.zero, _white);

            // Le battant tourne autour de ses gonds et s'ouvre vers l'extérieur.
            GameObject hinge = Group(parent, "Gonds", new Vector3(0.4f, 0f, 0.05f));
            GameObject door = Part(hinge, "Battant", Blocks("Porte_Battant", 0.006f,
                new Block(new Vector3(0.80f, 2.04f, 0.035f), new Vector3(0f, 1.025f, 0.05f)),
                new Block(new Vector3(0.56f, 0.70f, 0.055f), new Vector3(0f, 0.52f, 0.05f)),
                new Block(new Vector3(0.56f, 0.86f, 0.055f), new Vector3(0f, 1.45f, 0.05f))), new Vector3(-0.4f, 0f, -0.05f), _wood);
            Collider(hinge, new Vector3(0.80f, 2.04f, 0.05f), new Vector3(-0.4f, 1.025f, 0f));
            Mesh rosette = Lathe("Poignee_Rosace", 24, new Vector2(0f, 0.014f), new Vector2(0.024f, 0.014f), new Vector2(0.026f, 0.01f), new Vector2(0.026f, 0f));
            Mesh lever = Cable("Poignee_Bequille", 0.009f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, -0.05f), new Vector3(0.02f, 0f, -0.06f), new Vector3(0.11f, 0f, -0.06f));
            foreach (float side in new[] { 1f, -1f })
            {
                GameObject handle = Group(door, side > 0f ? "Poignee_Interieure" : "Poignee_Exterieure", new Vector3(-0.33f, 1.02f, 0.05f - side * 0.018f));
                handle.transform.localScale = new Vector3(1f, 1f, side);
                Part(handle, "Rosace", rosette, Vector3.zero, _metal).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Part(handle, "Bequille", lever, Vector3.zero, _metal);
            }
            DeviceView device = Device(hinge, "porte", "la porte", null, false, true).Set("turnOnText", "Ouvrir").Set("turnOffText", "Fermer")
                .Set("onSound", SoundId.PorteOuvre).Set("offSound", SoundId.PorteFerme);
            hinge.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", hinge.transform)
                .Set("onAngles", new Vector3(0f, 88f, 0f)).Set("offAngles", Vector3.zero).Set("duration", 0.4f);
        }

        // ---------- Mobilier ----------

        private void BuildBed(GameObject parent)
        {
            GameObject frame = Part(parent, "Cadre", Blocks("Lit_Cadre", 0.012f,
                new Block(new Vector3(1.04f, 0.16f, 2.04f), new Vector3(0f, 0.25f, 0f)),
                new Block(new Vector3(1.04f, 0.72f, 0.05f), new Vector3(0f, 0.52f, 1.0f)),
                new Block(new Vector3(0.06f, 0.18f, 0.06f), new Vector3(-0.47f, 0.09f, -0.96f)),
                new Block(new Vector3(0.06f, 0.18f, 0.06f), new Vector3(0.47f, 0.09f, -0.96f)),
                new Block(new Vector3(0.06f, 0.18f, 0.06f), new Vector3(-0.47f, 0.09f, 0.96f)),
                new Block(new Vector3(0.06f, 0.18f, 0.06f), new Vector3(0.47f, 0.09f, 0.96f))), Vector3.zero, _wood);
            Collider(frame, new Vector3(1.06f, 0.56f, 2.04f), new Vector3(0f, 0.28f, 0f));
            Collider(frame, new Vector3(1.04f, 0.88f, 0.05f), new Vector3(0f, 0.44f, 1.0f));
            Part(parent, "Matelas", Soft("Matelas", new Vector3(0.98f, 0.2f, 1.94f), 0.05f), new Vector3(0f, 0.42f, -0.01f), _sheet);
            Part(parent, "Couette", Soft("Couette", new Vector3(1.07f, 0.2f, 1.36f), 0.07f, 0.018f), new Vector3(0f, 0.455f, -0.32f), _duvet);
            Part(parent, "Revers", Soft("Couette_Revers", new Vector3(1.075f, 0.13f, 0.26f), 0.06f, 0.01f), new Vector3(0f, 0.505f, 0.32f), _sheet);
            Part(parent, "Oreiller", Soft("Oreiller", new Vector3(0.66f, 0.1f, 0.4f), 0.05f, 0.045f), new Vector3(0f, 0.585f, 0.72f), _sheet)
                .transform.localRotation = Quaternion.Euler(-7f, 4f, 0f);
        }

        private void BuildNightstand(GameObject parent)
        {
            GameObject body = Part(parent, "Meuble", Blocks("Chevet", 0.006f,
                new Block(new Vector3(0.42f, 0.025f, 0.38f), new Vector3(0f, 0.488f, 0f)),
                new Block(new Vector3(0.02f, 0.34f, 0.36f), new Vector3(-0.19f, 0.305f, 0f)),
                new Block(new Vector3(0.02f, 0.34f, 0.36f), new Vector3(0.19f, 0.305f, 0f)),
                new Block(new Vector3(0.40f, 0.02f, 0.36f), new Vector3(0f, 0.145f, 0f)),
                new Block(new Vector3(0.36f, 0.15f, 0.018f), new Vector3(0f, 0.395f, -0.172f)),
                new Block(new Vector3(0.36f, 0.33f, 0.01f), new Vector3(0f, 0.31f, 0.17f)),
                new Block(new Vector3(0.03f, 0.14f, 0.03f), new Vector3(-0.17f, 0.07f, -0.15f)),
                new Block(new Vector3(0.03f, 0.14f, 0.03f), new Vector3(0.17f, 0.07f, -0.15f)),
                new Block(new Vector3(0.03f, 0.14f, 0.03f), new Vector3(-0.17f, 0.07f, 0.15f)),
                new Block(new Vector3(0.03f, 0.14f, 0.03f), new Vector3(0.17f, 0.07f, 0.15f))), Vector3.zero, _wood);
            Collider(body, new Vector3(0.42f, 0.5f, 0.38f), new Vector3(0f, 0.25f, 0f));
            Part(parent, "Bouton", Soft("Bouton_Tiroir", Vector3.one * 0.026f, 0.013f), new Vector3(0f, 0.395f, -0.19f), _metal);
            Part(parent, "Livre", Blocks("Livre_Chevet", 0.003f, new Block(new Vector3(0.13f, 0.024f, 0.19f), Vector3.zero)), new Vector3(0.1f, 0.513f, -0.07f), _art.Lit("Livre_Vert", new Color32(74, 106, 88, 255), 0.25f))
                .transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

            GameObject lamp = Group(parent, "Lampe_Chevet", new Vector3(-0.06f, 0.5f, 0.05f));
            Part(lamp, "Pied", Lathe("Chevet_Pied", 32, new Vector2(0f, 0.17f), new Vector2(0.012f, 0.17f), new Vector2(0.016f, 0.15f), new Vector2(0.05f, 0.11f), new Vector2(0.066f, 0.07f), new Vector2(0.058f, 0.025f), new Vector2(0.04f, 0f), new Vector2(0f, 0f)),
                Vector3.zero, _art.Lit("Ceramique_Bleue", new Color32(70, 98, 116, 255), 0.7f));
            GameObject shade = Part(lamp, "Abat_Jour", Lathe("Chevet_Abat_Jour", 40, new Vector2(0.115f, 0.16f), new Vector2(0.078f, 0.32f)), Vector3.zero, _shade);
            shade.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light light = PointLight(lamp, "Lumiere", new Vector3(0f, 0.25f, 0f), new Color(1f, 0.72f, 0.44f), 0.9f, 3.2f, true);
            Collider(lamp, new Vector3(0.24f, 0.34f, 0.24f), new Vector3(0f, 0.17f, 0f));
            DeviceView device = Device(lamp, "lampe-chevet", "Lampe de chevet", _breaker, false, true, 9);
            lamp.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { light });
            Glow(shade, device, "Abat_Jour_Allume", new Color32(255, 206, 140, 255), 1.5f, _shade);
        }

        private void BuildWardrobe(GameObject parent)
        {
            GameObject body = Part(parent, "Corps", Blocks("Armoire", 0.006f,
                new Block(new Vector3(1.0f, 1.98f, 0.54f), new Vector3(0f, 1.05f, 0.01f)),
                new Block(new Vector3(1.04f, 0.03f, 0.60f), new Vector3(0f, 2.055f, 0f)),
                new Block(new Vector3(0.94f, 0.06f, 0.5f), new Vector3(0f, 0.03f, 0.02f))), Vector3.zero, _wood);
            Collider(body, new Vector3(1.04f, 2.07f, 0.6f), new Vector3(0f, 1.035f, 0f));
            Part(parent, "Portes", Blocks("Armoire_Portes", 0.005f,
                new Block(new Vector3(0.485f, 1.90f, 0.02f), new Vector3(-0.247f, 1.06f, -0.272f)),
                new Block(new Vector3(0.485f, 1.90f, 0.02f), new Vector3(0.247f, 1.06f, -0.272f))), Vector3.zero, _white);
            Part(parent, "Poignees", Blocks("Armoire_Poignees", 0.004f,
                new Block(new Vector3(0.012f, 0.18f, 0.022f), new Vector3(-0.045f, 1.08f, -0.292f)),
                new Block(new Vector3(0.012f, 0.18f, 0.022f), new Vector3(0.045f, 1.08f, -0.292f))), Vector3.zero, _metal);
            parent.AddComponent<StorageView>().Set("displayName", "Armoire");
        }

        private void BuildBoxes(GameObject parent)
        {
            Material cardboard = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f);
            Material tape = _art.Lit("Ruban_Adhesif", new Color32(208, 180, 134, 255), 0.55f);
            CardboardBox(parent, "Carton_Grand", new Vector3(0.52f, 0.38f, 0.42f), new Vector3(0f, 0.19f, 0f), 6f, cardboard, tape);
            CardboardBox(parent, "Carton_Moyen", new Vector3(0.38f, 0.28f, 0.32f), new Vector3(-0.03f, 0.52f, 0.01f), -11f, cardboard, tape);
        }

        private void CardboardBox(GameObject parent, string name, Vector3 size, Vector3 center, float yaw, Material cardboard, Material tape)
        {
            GameObject box = Box(parent, name, size, center, cardboard, 0.005f, true);
            box.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Part(box, "Ruban", Blocks(name + "_Ruban", 0f,
                new Block(new Vector3(size.x + 0.002f, 0.001f, 0.05f), new Vector3(0f, size.y / 2f + 0.0006f, 0f)),
                new Block(new Vector3(0.001f, 0.09f, 0.05f), new Vector3(size.x / 2f + 0.0006f, size.y / 2f - 0.044f, 0f)),
                new Block(new Vector3(0.001f, 0.09f, 0.05f), new Vector3(-size.x / 2f - 0.0006f, size.y / 2f - 0.044f, 0f))), Vector3.zero, tape);
        }

        private void BuildDecoration(GameObject parent)
        {
            GameObject rug = Part(parent, "Tapis", Picture("Tapis", 1.75f, 1.2f), new Vector3(-0.15f, 0.009f, 0.1f),
                _art.Lit("Tapis", new Color32(236, 236, 236, 255), 0.03f, texture: "Tapis"));
            rug.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Box(parent, "Tapis_Epaisseur", new Vector3(1.75f, 0.008f, 1.2f), new Vector3(-0.15f, 0.004f, 0.1f), _sheet, 0.002f);

            GameObject poster = Group(parent, "Affiche", new Vector3(-HalfX + 0.012f, 1.56f, 0.55f), -90f);
            Part(poster, "Image", Picture("Affiche", 0.5f, 0.703f), new Vector3(0f, 0f, -0.006f), _art.Lit("Affiche", new Color32(240, 240, 240, 255), 0.2f, texture: "Affiche"));
            Part(poster, "Cadre", Blocks("Affiche_Cadre", 0.003f,
                new Block(new Vector3(0.54f, 0.02f, 0.024f), new Vector3(0f, 0.3615f, 0f)),
                new Block(new Vector3(0.54f, 0.02f, 0.024f), new Vector3(0f, -0.3615f, 0f)),
                new Block(new Vector3(0.02f, 0.74f, 0.024f), new Vector3(-0.26f, 0f, 0f)),
                new Block(new Vector3(0.02f, 0.74f, 0.024f), new Vector3(0.26f, 0f, 0f))), Vector3.zero, _darkWood);

            GameObject shelf = Group(parent, "Etagere", new Vector3(HalfX - 0.11f, 1.5f, 0.1f), 90f);
            Box(shelf, "Planche", new Vector3(1.2f, 0.028f, 0.22f), Vector3.zero, _wood, 0.004f, true);
            Part(shelf, "Equerres", Blocks("Etagere_Equerres", 0.002f,
                new Block(new Vector3(0.02f, 0.012f, 0.18f), new Vector3(-0.45f, -0.02f, 0.02f)), new Block(new Vector3(0.02f, 0.14f, 0.012f), new Vector3(-0.45f, -0.084f, 0.104f)),
                new Block(new Vector3(0.02f, 0.012f, 0.18f), new Vector3(0.45f, -0.02f, 0.02f)), new Block(new Vector3(0.02f, 0.14f, 0.012f), new Vector3(0.45f, -0.084f, 0.104f))), Vector3.zero, _metal);

            Color32[] covers = { new Color32(74, 106, 88, 255), new Color32(168, 78, 58, 255), new Color32(46, 62, 84, 255), new Color32(212, 164, 84, 255), new Color32(198, 190, 174, 255) };
            string[] names = { "Livre_Vert", "Livre_Rouge", "Livre_Bleu", "Livre_Jaune", "Livre_Creme" };
            var stacks = new List<Block>[covers.Length];
            var random = new System.Random(4);
            float x = -0.55f;
            for (int i = 0; i < 15; i++)
            {
                float thickness = 0.018f + (float)random.NextDouble() * 0.022f, height = 0.17f + (float)random.NextDouble() * 0.07f;
                int color = (i * 3 + random.Next(2)) % covers.Length;
                (stacks[color] ??= new List<Block>()).Add(new Block(new Vector3(thickness, height, 0.14f), new Vector3(x + thickness / 2f, 0.014f + height / 2f, 0.01f)));
                x += thickness + 0.0015f;
            }
            for (int i = 0; i < covers.Length; i++)
                if (stacks[i] != null) Part(shelf, names[i], Blocks("Etagere_" + names[i], 0.003f, stacks[i].ToArray()), Vector3.zero, _art.Lit(names[i], covers[i], 0.25f));

            GameObject plant = Group(shelf, "Cactus", new Vector3(0.38f, 0.014f, 0f));
            Part(plant, "Pot", Lathe("Cactus_Pot", 32, new Vector2(0f, 0.07f), new Vector2(0.046f, 0.07f), new Vector2(0.046f, 0.082f), new Vector2(0.054f, 0.082f), new Vector2(0.038f, 0f), new Vector2(0f, 0f)), Vector3.zero, _art.Lit("Terre_Cuite", new Color32(188, 108, 74, 255), 0.15f));
            Material green = _art.Lit("Cactus", new Color32(86, 128, 78, 255), 0.2f);
            Part(plant, "Tige", Soft("Cactus_Tige", new Vector3(0.05f, 0.15f, 0.05f), 0.025f), new Vector3(0f, 0.14f, 0f), green);
            Part(plant, "Bras", Soft("Cactus_Bras", new Vector3(0.028f, 0.065f, 0.028f), 0.014f), new Vector3(0.036f, 0.15f, 0f), green).transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
        }

        private void BuildChair(GameObject parent)
        {
            Material fabric = _art.Lit("Tissu_Chaise", new Color32(66, 78, 90, 255), 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f);
            Part(parent, "Assise", Soft("Chaise_Assise", new Vector3(0.46f, 0.08f, 0.45f), 0.036f, 0.008f), new Vector3(0f, 0.47f, 0f), fabric);
            Part(parent, "Dossier", Soft("Chaise_Dossier", new Vector3(0.42f, 0.48f, 0.065f), 0.03f), new Vector3(0f, 0.82f, -0.23f), fabric).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Part(parent, "Support", Cable("Chaise_Support", 0.016f, new Vector3(0f, 0.42f, -0.05f), new Vector3(0f, 0.42f, -0.24f), new Vector3(0f, 0.5f, -0.28f), new Vector3(0f, 0.8f, -0.275f)), Vector3.zero, _metal);
            Part(parent, "Colonne", Lathe("Chaise_Colonne", 20, new Vector2(0.08f, 0.44f), new Vector2(0.08f, 0.42f), new Vector2(0.024f, 0.41f), new Vector2(0.024f, 0.1f), new Vector2(0.04f, 0.1f), new Vector2(0.04f, 0.06f)), Vector3.zero, _metal);
            Mesh leg = Blocks("Chaise_Pied", 0.008f, new Block(new Vector3(0.036f, 0.028f, 0.27f), new Vector3(0f, 0.075f, 0.15f)));
            Mesh wheel = Soft("Chaise_Roulette", new Vector3(0.036f, 0.056f, 0.056f), 0.018f);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 36f + i * 72f, 0f);
                Part(parent, "Pied_" + (i + 1), leg, Vector3.zero, _metal).transform.localRotation = turn;
                Part(parent, "Roulette_" + (i + 1), wheel, turn * new Vector3(0f, 0.029f, 0.265f), _black).transform.localRotation = turn;
            }
            Collider(parent, new Vector3(0.48f, 0.52f, 0.48f), new Vector3(0f, 0.26f, 0f));
            Collider(parent, new Vector3(0.42f, 0.5f, 0.1f), new Vector3(0f, 0.82f, -0.24f));
        }

        // ---------- Bureau et ordinateur : posés face au joueur (-Z local) ----------

        private void BuildDesk(GameObject parent)
        {
            GameObject desk = Part(parent, "Plateau", Blocks("Bureau_Plateau", 0.006f, new Block(new Vector3(1.5f, 0.03f, 0.7f), new Vector3(0f, 0.735f, 0f))), Vector3.zero, _wood);
            Collider(desk, new Vector3(1.5f, 0.03f, 0.7f), new Vector3(0f, 0.735f, 0f));
            GameObject legs = Part(parent, "Pietement", Blocks("Bureau_Pietement", 0.004f,
                new Block(new Vector3(0.035f, 0.72f, 0.035f), new Vector3(0.71f, 0.36f, -0.31f)),
                new Block(new Vector3(0.035f, 0.72f, 0.035f), new Vector3(0.71f, 0.36f, 0.31f)),
                new Block(new Vector3(0.035f, 0.035f, 0.6f), new Vector3(0.71f, 0.7f, 0f)),
                new Block(new Vector3(1.1f, 0.05f, 0.02f), new Vector3(0.15f, 0.68f, 0.3f))), Vector3.zero, _metal);
            Collider(legs, new Vector3(0.05f, 0.72f, 0.66f), new Vector3(0.71f, 0.36f, 0f));

            GameObject drawers = Part(parent, "Caisson", Blocks("Bureau_Caisson", 0.005f,
                new Block(new Vector3(0.4f, 0.70f, 0.6f), new Vector3(-0.54f, 0.37f, 0.02f)),
                new Block(new Vector3(0.37f, 0.19f, 0.018f), new Vector3(-0.54f, 0.61f, -0.286f)),
                new Block(new Vector3(0.37f, 0.19f, 0.018f), new Vector3(-0.54f, 0.41f, -0.286f)),
                new Block(new Vector3(0.37f, 0.27f, 0.018f), new Vector3(-0.54f, 0.17f, -0.286f))), Vector3.zero, _white);
            Collider(drawers, new Vector3(0.4f, 0.72f, 0.62f), new Vector3(-0.54f, 0.36f, 0.01f));
            Part(parent, "Poignees", Blocks("Bureau_Poignees", 0.003f,
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.66f, -0.302f)),
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.46f, -0.302f)),
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.26f, -0.302f))), Vector3.zero, _metal);

            Part(parent, "Tapis_Souris", Blocks("Tapis_Souris", 0.002f, new Block(new Vector3(0.24f, 0.004f, 0.2f), Vector3.zero)), new Vector3(0.24f, 0.752f, -0.17f), _black);
            Part(parent, "Souris", Soft("Souris", new Vector3(0.06f, 0.034f, 0.1f), 0.016f, 0.004f), new Vector3(0.24f, 0.771f, -0.17f), _plastic);

            GameObject keyboard = Group(parent, "Clavier", new Vector3(-0.12f, 0.75f, -0.17f));
            Part(keyboard, "Socle", Blocks("Clavier_Socle", 0.004f, new Block(new Vector3(0.44f, 0.018f, 0.145f), new Vector3(0f, 0.009f, 0f))), Vector3.zero, _plastic);
            var keys = new List<Block>();
            for (int row = 0; row < 5; row++)
            for (int column = 0; column < 20; column++)
            {
                if (column == 15 || row == 0 && column >= 4 && column <= 9) continue;
                keys.Add(new Block(new Vector3(0.0175f, 0.01f, 0.0205f), new Vector3(-0.2f + column * 0.0211f, 0.021f, -0.049f + row * 0.0245f)));
            }
            keys.Add(new Block(new Vector3(0.123f, 0.01f, 0.0205f), new Vector3(-0.2f + 6.5f * 0.0211f, 0.021f, -0.049f)));
            Part(keyboard, "Touches", Blocks("Clavier_Touches", 0.002f, keys.ToArray()), Vector3.zero, _art.Lit("Touches", new Color32(226, 222, 212, 255), 0.3f));
        }

        private DeviceView BuildComputer(GameObject desk, DeviceView powerStrip)
        {
            GameObject tower = Group(desk, "Ordinateur", new Vector3(0.52f, 0.75f, 0.06f));
            Part(tower, "Boitier", Blocks("PC_Boitier", 0.006f, new Block(new Vector3(0.19f, 0.41f, 0.42f), new Vector3(0f, 0.213f, 0f))), Vector3.zero, _plastic);
            Part(tower, "Facade", Blocks("PC_Facade", 0.005f,
                new Block(new Vector3(0.186f, 0.40f, 0.014f), new Vector3(0f, 0.213f, -0.214f)),
                new Block(new Vector3(0.152f, 0.040f, 0.008f), new Vector3(0f, 0.376f, -0.223f)),
                new Block(new Vector3(0.152f, 0.040f, 0.008f), new Vector3(0f, 0.330f, -0.223f))), Vector3.zero, _art.Lit("Plastique_Creme", new Color32(220, 215, 201, 255), 0.35f));
            var dark = new List<Block> { new Block(new Vector3(0.104f, 0.004f, 0.004f), new Vector3(-0.012f, 0.380f, -0.227f)) };
            for (int i = 0; i < 8; i++) dark.Add(new Block(new Vector3(0.12f, 0.005f, 0.004f), new Vector3(0f, 0.055f + i * 0.013f, -0.2215f)));
            dark.Add(new Block(new Vector3(0.014f, 0.006f, 0.004f), new Vector3(0.03f, 0.2f, -0.2215f)));
            dark.Add(new Block(new Vector3(0.014f, 0.006f, 0.004f), new Vector3(0.055f, 0.2f, -0.2215f)));
            Part(tower, "Fentes", Blocks("PC_Fentes", 0.001f, dark.ToArray()), Vector3.zero, _black);
            Part(tower, "Pieds", Blocks("PC_Pieds", 0.002f,
                new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(-0.07f, 0.005f, -0.17f)), new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(0.07f, 0.005f, -0.17f)),
                new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(-0.07f, 0.005f, 0.17f)), new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(0.07f, 0.005f, 0.17f))), Vector3.zero, _black);
            Part(tower, "Bouton_Marche", Lathe("PC_Bouton", 28, new Vector2(0f, 0.006f), new Vector2(0.012f, 0.006f), new Vector2(0.0135f, 0.004f), new Vector2(0.0135f, 0f)), new Vector3(0f, 0.255f, -0.221f), _plastic)
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            GameObject led = Part(tower, "Voyant", Blocks("PC_Voyant", 0.001f, new Block(new Vector3(0.008f, 0.005f, 0.004f), Vector3.zero)), new Vector3(-0.045f, 0.2f, -0.2215f), _black);
            Collider(tower, new Vector3(0.2f, 0.42f, 0.44f), new Vector3(0f, 0.21f, 0f));
            DeviceView device = Device(tower, "ordinateur", "Vieil ordinateur", powerStrip, false, false, 130);
            Glow(led, device, "Voyant_Vert", new Color32(120, 255, 150, 255), 3f, _black);
            tower.AddComponent<LoopDeviceVisual>().Set("device", device).Set("loop", Loop(tower, "Souffle", "BoucleVentilateur", 0.22f, 2.5f, 0.5f, 0.6f, 8f));

            // L'écran suit l'ordinateur : il s'allume et s'éteint avec lui.
            GameObject monitor = Group(desk, "Ecran", new Vector3(-0.12f, 0.75f, 0.14f));
            Part(monitor, "Pied", Blocks("Ecran_Pied", 0.006f,
                new Block(new Vector3(0.24f, 0.012f, 0.17f), new Vector3(0f, 0.006f, 0.02f)),
                new Block(new Vector3(0.05f, 0.2f, 0.024f), new Vector3(0f, 0.1f, 0.05f))), Vector3.zero, _black);
            GameObject panel = Part(monitor, "Coque", Blocks("Ecran_Coque", 0.006f,
                new Block(new Vector3(0.58f, 0.352f, 0.03f), new Vector3(0f, 0.3f, 0.02f)),
                new Block(new Vector3(0.3f, 0.2f, 0.03f), new Vector3(0f, 0.27f, 0.045f))), Vector3.zero, _black);
            Collider(panel, new Vector3(0.58f, 0.352f, 0.06f), new Vector3(0f, 0.3f, 0.03f));
            Material off = _art.Lit("Ecran_Eteint", new Color32(12, 13, 16, 255), 0.82f);
            GameObject screen = Part(monitor, "Dalle", Picture("Ecran_Dalle", 0.548f, 0.308f), new Vector3(0f, 0.304f, 0.0042f), off);
            screen.AddComponent<MaterialDeviceVisual>().Set("device", device).Set("target", screen.GetComponent<Renderer>())
                .Set("runningMaterial", _art.Emissive("Ecran_Allume", Color.white, 1.15f, "Ecran")).Set("stoppedMaterial", off);
            Light glow = PointLight(monitor, "Lueur", new Vector3(0f, 0.32f, -0.22f), new Color(0.5f, 0.8f, 0.95f), 0.22f, 1.6f, false);
            monitor.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { glow });
            monitor.AddComponent<ComputerScreenView>().Set("displayName", "Écran").Set("computer", device);
            return device;
        }

        private void BuildDeskLamp(GameObject desk, DeviceView powerStrip)
        {
            GameObject lamp = Group(desk, "Lampe_Bureau", new Vector3(-0.6f, 0.75f, 0.18f), 35f);
            Material painted = _art.Lit("Lampe_Metal", new Color32(196, 92, 58, 255), 0.5f);
            Part(lamp, "Socle", Lathe("Lampe_Socle", 36, new Vector2(0f, 0.022f), new Vector2(0.06f, 0.022f), new Vector2(0.072f, 0.016f), new Vector2(0.075f, 0f)), Vector3.zero, painted);
            Part(lamp, "Bras", Cable("Lampe_Bras", 0.007f, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.2f, 0.05f), new Vector3(0f, 0.38f, 0.03f), new Vector3(0f, 0.42f, -0.06f), new Vector3(0f, 0.4f, -0.13f)), Vector3.zero, _metal);
            GameObject head = Group(lamp, "Tete", new Vector3(0f, 0.39f, -0.15f));
            head.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Material shade = _art.Lit("Lampe_Metal_Interieur", new Color32(196, 92, 58, 255), 0.5f, doubleSided: true);
            Part(head, "Reflecteur", Lathe("Lampe_Reflecteur", 40, new Vector2(0.078f, -0.07f), new Vector2(0.058f, -0.02f), new Vector2(0.028f, 0.02f), new Vector2(0.022f, 0.045f), new Vector2(0f, 0.05f)), Vector3.zero, shade);
            Material bulbOff = _art.Lit("Ampoule_Eteinte", new Color32(230, 228, 220, 255), 0.6f);
            GameObject bulb = Part(head, "Ampoule", Soft("Ampoule", new Vector3(0.05f, 0.06f, 0.05f), 0.025f), new Vector3(0f, -0.03f, 0f), bulbOff);

            var spotObject = new GameObject("Lumiere");
            spotObject.transform.SetParent(head.transform, false);
            spotObject.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.065f, 0f), Quaternion.Euler(90f, 0f, 0f));
            var spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 118f;
            spot.innerSpotAngle = 60f;
            spot.color = new Color(1f, 0.82f, 0.6f);
            spot.intensity = 1.8f;
            spot.range = 2.6f;
            spot.shadows = LightShadows.Soft;
            spot.shadowNearPlane = 0.1f;

            Collider(lamp, new Vector3(0.18f, 0.46f, 0.34f), new Vector3(0f, 0.23f, -0.06f));
            DeviceView device = Device(lamp, "lampe-bureau", "Lampe de bureau", powerStrip, false, true, 12);
            lamp.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { spot });
            Glow(bulb, device, "Ampoule_Allumee", new Color32(255, 222, 170, 255), 5f, bulbOff);
        }

        // ---------- Électricité ----------

        private void BuildElectricity(GameObject root)
        {
            GameObject group = Group(root, "Electricite");
            WallSocket(group, "Prise_Est", new Vector3(HalfX, 0.28f, -1.02f), 90f);
            WallSocket(group, "Prise_Nord", new Vector3(-0.55f, 0.28f, HalfZ), 0f);
            WallSocket(group, "Prise_Ouest", new Vector3(-HalfX, 0.28f, -0.62f), -90f);
            WallSocket(group, "Prise_Etabli", new Vector3(HalfX, 1.02f, 1.3f), 90f);

            // Multiprise au sol, entre le bureau et l'armoire
            GameObject strip = Group(group, "Multiprise", new Vector3(1.86f, 0f, -0.96f), 90f);
            Part(strip, "Corps", Blocks("Multiprise", 0.008f, new Block(new Vector3(0.36f, 0.042f, 0.066f), new Vector3(0f, 0.021f, 0f))), Vector3.zero, _white);
            Mesh hole = Lathe("Multiprise_Trou", 28, new Vector2(0f, 0f), new Vector2(0.019f, 0f), new Vector2(0.021f, 0.002f), new Vector2(0.024f, 0.002f), new Vector2(0.025f, 0f));
            for (int i = 0; i < 4; i++) Part(strip, "Prise_" + (i + 1), hole, new Vector3(0.14f - i * 0.063f, 0.042f, 0f), _art.Lit("Prise_Creux", new Color32(150, 148, 142, 255), 0.3f));
            GameObject pivot = Group(strip, "Interrupteur", new Vector3(-0.135f, 0.043f, 0f));
            Material rockerOff = _art.Lit("Interrupteur_Eteint", new Color32(110, 28, 24, 255), 0.5f);
            GameObject rocker = Part(pivot, "Bascule", Blocks("Multiprise_Bascule", 0.003f, new Block(new Vector3(0.028f, 0.014f, 0.022f), Vector3.zero)), Vector3.zero, rockerOff);
            Collider(strip, new Vector3(0.42f, 0.12f, 0.15f), new Vector3(0f, 0.06f, 0f));
            DeviceView powerStrip = Device(strip, "multiprise", "Multiprise", _breaker, true, true);
            strip.AddComponent<RockerDeviceVisual>().Set("device", powerStrip).Set("rocker", pivot.transform)
                .Set("onAngles", new Vector3(0f, 0f, 9f)).Set("offAngles", new Vector3(0f, 0f, -9f));
            Glow(rocker, powerStrip, "Interrupteur_Allume", new Color32(255, 66, 44, 255), 2.2f, rockerOff);

            GameObject desk = root.transform.Find("Bureau").gameObject;
            BuildComputer(desk, powerStrip);
            BuildDeskLamp(desk, powerStrip);

            // Câbles réels : mur -> multiprise -> appareils
            Mesh plug = Lathe("Fiche", 20, new Vector2(0f, 0.034f), new Vector2(0.009f, 0.034f), new Vector2(0.017f, 0.026f), new Vector2(0.018f, 0f));
            GameObject cables = Group(group, "Cables");
            Vector3 Socket(int i) => new Vector3(1.86f, 0.042f, -0.96f - (0.14f - i * 0.063f));
            for (int i = 1; i < 4; i++) Part(cables, "Fiche_" + i, plug, Socket(i), _black);
            Part(cables, "Fiche_Mur", plug, new Vector3(HalfX - 0.012f, 0.28f, -1.02f), _white).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CablePart(cables, "Cable_Multiprise", 0.0045f, _white, new Vector3(HalfX - 0.045f, 0.28f, -1.02f), new Vector3(2.1f, 0.24f, -1.04f), new Vector3(2.1f, 0.06f, -1.12f), new Vector3(2.0f, 0.006f, -1.2f), new Vector3(1.88f, 0.008f, -1.2f), new Vector3(1.86f, 0.02f, -1.14f));
            CablePart(cables, "Cable_Ordinateur", 0.004f, _black, Socket(1) + Vector3.up * 0.03f, new Vector3(1.92f, 0.13f, -1.0f), new Vector3(2.08f, 0.05f, -0.86f), new Vector3(2.13f, 0.2f, -0.6f), new Vector3(2.165f, 0.7f, -0.46f), new Vector3(2.13f, 0.84f, -0.42f), new Vector3(2.05f, 0.84f, -0.42f));
            CablePart(cables, "Cable_Ecran", 0.004f, _black, Socket(2) + Vector3.up * 0.03f, new Vector3(1.94f, 0.12f, -0.9f), new Vector3(2.05f, 0.02f, -0.74f), new Vector3(2.12f, 0.12f, -0.3f), new Vector3(2.165f, 0.6f, 0.05f), new Vector3(2.155f, 0.9f, 0.2f), new Vector3(1.99f, 0.98f, 0.22f));
            CablePart(cables, "Cable_Lampe", 0.0035f, _black, Socket(3) + Vector3.up * 0.03f, new Vector3(1.93f, 0.1f, -0.8f), new Vector3(2.02f, 0.012f, -0.6f), new Vector3(2.1f, 0.05f, 0.1f), new Vector3(2.165f, 0.4f, 0.55f), new Vector3(2.15f, 0.77f, 0.66f), new Vector3(2.02f, 0.757f, 0.69f));
            Part(cables, "Fiche_Etabli", plug, new Vector3(HalfX - 0.012f, 1.02f, 1.3f), _black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CablePart(cables, "Cable_Etabli", 0.004f, _black, new Vector3(HalfX - 0.045f, 1.02f, 1.3f), new Vector3(2.12f, 0.98f, 1.4f), new Vector3(2.12f, 0.83f, 1.6f), new Vector3(2.0f, 0.806f, 1.735f), new Vector3(1.05f, 0.806f, 1.735f), new Vector3(0.975f, 0.806f, 1.66f), new Vector3(0.975f, 0.83f, 1.36f), new Vector3(0.995f, 0.87f, 1.33f));
        }

        /// <summary>Tableau électrique : levier du disjoncteur général et rangée de voyants qui montre la consommation.</summary>
        private DeviceView BuildPowerPanel(GameObject parent)
        {
            _products.Place("tableau", parent);
            Collider(parent, new Vector3(0.34f, 0.46f, 0.12f), new Vector3(0f, 0f, -0.05f));
            Box(parent, "Gaine", new Vector3(0.05f, 0.8f, 0.028f), new Vector3(0f, 0.6f, -0.014f), _white, 0.003f);

            const float front = -0.0832f;
            Material segmentOff = _art.Lit("Voyant_Eteint", new Color32(40, 45, 54, 255), 0.4f);
            Mesh segment = Blocks("Tableau_Segment", 0.0012f, new Block(new Vector3(0.0125f, 0.03f, 0.003f), Vector3.zero));
            var segments = new Object[14];
            for (int i = 0; i < segments.Length; i++) // vu de face, de gauche à droite
                segments[i] = Part(parent, "Segment_" + (i + 1), segment, new Vector3(-0.104f + i * 0.016f, 0.152f, front), segmentOff).GetComponent<Renderer>();

            GameObject pivot = Group(parent, "Levier", new Vector3(0f, 0.012f, front - 0.014f));
            Part(pivot, "Manette", Blocks("Tableau_Levier", 0.003f, new Block(new Vector3(0.044f, 0.018f, 0.03f), new Vector3(0f, 0f, -0.012f))), Vector3.zero, _black);
            GameObject lamp = Part(parent, "Voyant", Lathe("Tableau_Voyant", 24, new Vector2(0f, 0.004f), new Vector2(0.005f, 0.003f), new Vector2(0.007f, 0f)), new Vector3(0.028f, 0.045f, front - 0.0135f), segmentOff);
            lamp.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            DeviceView device = Device(parent, EnergyCatalog.BreakerId, "le courant", null, true, true).Set("turnOnText", "Remettre").Set("turnOffText", "Couper")
                .Set("onSound", SoundId.Disjoncteur).Set("offSound", SoundId.Disjoncteur);
            parent.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", pivot.transform)
                .Set("onAngles", new Vector3(38f, 0f, 0f)).Set("offAngles", new Vector3(-38f, 0f, 0f)).Set("duration", 0.06f);
            Glow(lamp, device, "Voyant_Courant", new Color32(120, 255, 150, 255), 2.4f, _art.Emissive("Voyant_Coupure", new Color32(255, 60, 44, 255), 2.6f));
            parent.AddComponent<PowerPanelView>().Set("segments", segments).Set("off", segmentOff)
                .Set("normal", _art.Emissive("Segment_Normal", new Color32(110, 240, 150, 255), 1.5f)).Set("high", _art.Emissive("Segment_Haut", new Color32(255, 186, 84, 255), 1.7f))
                .Set("overload", _art.Emissive("Segment_Surcharge", new Color32(255, 60, 44, 255), 2.2f));
            return device;
        }

        /// <summary>Ventilateur et climatiseur : présents dans la chambre, mais cachés tant que le joueur ne les a pas achetés.</summary>
        private void BuildCooling(GameObject root)
        {
            GameObject fan = Cooling(root, Equipment.Fan, "Ventilateur", new Vector3(0.28f, 0f, 1.38f), -40f, new Vector3(0.44f, 1.3f, 0.36f), new Vector3(0f, 0.65f, 0f), 0.3f, new Vector3(0f, 1.08f, 0f));
            CablePart(fan, "Cable", 0.0035f, _white, new Vector3(0f, 0.02f, 0.18f), new Vector3(-0.02f, 0.006f, 0.26f), new Vector3(-0.3f, 0.006f, 0.42f), new Vector3(-0.62f, 0.006f, 0.12f));
            GameObject unit = Cooling(root, Equipment.AirConditioner, "Climatiseur", new Vector3(HalfX, 2.16f, 1.28f), 90f, new Vector3(0.86f, 0.32f, 0.24f), new Vector3(0f, 0f, -0.11f), 0.2f, Vector3.zero);
            Box(unit, "Gaine", new Vector3(0.05f, 0.42f, 0.045f), new Vector3(-0.45f, 0.13f, -0.0225f), _white, 0.004f);
        }

        private GameObject Cooling(GameObject root, Equipment equipment, string label, Vector3 position, float yaw, Vector3 size, Vector3 center, float volume, Vector3 sound)
        {
            string id = EnergyCatalog.DeviceId(equipment);
            GameObject group = Group(root, label, position, yaw);
            ProductModel model = _products.Place(id, group);
            Collider(group, size, center);
            DeviceView device = Device(group, id, label, _breaker, false, true, EnergyCatalog.Watts(equipment));
            group.AddComponent<ModelDeviceVisual>().Set("device", device).Set("model", model);
            LoopFader loop = Loop(group, "Souffle", equipment == Equipment.Fan ? "BoucleVentilateur" : "BoucleClimatiseur", volume, 1.2f, 0.5f, 0.8f, 7f);
            loop.transform.localPosition = sound;
            group.AddComponent<LoopDeviceVisual>().Set("device", device).Set("loop", loop);
            group.AddComponent<EquipmentView>().Set("equipment", equipment);
            return group;
        }

        private void BuildCeilingLight(GameObject parent)
        {
            Part(parent, "Suspension", Cable("Plafonnier_Fil", 0.004f, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.24f, 0f)), Vector3.zero, _black);
            Part(parent, "Rosace", Lathe("Plafonnier_Rosace", 32, new Vector2(0.05f, 0f), new Vector2(0.045f, -0.02f), new Vector2(0f, -0.022f)), Vector3.zero, _white);
            GameObject shade = Part(parent, "Globe", Soft("Plafonnier_Globe", new Vector3(0.3f, 0.24f, 0.3f), 0.12f), new Vector3(0f, -0.34f, 0f), _shade);
            shade.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light light = PointLight(parent, "Lumiere", new Vector3(0f, -0.34f, 0f), new Color(1f, 0.86f, 0.68f), 3.6f, 7f, true);

            GameObject wallSwitch = Group(parent, "Interrupteur_Mural", new Vector3(-0.3f, 1.12f - Height, -HalfZ), 180f);
            Part(wallSwitch, "Plaque", Blocks("Interrupteur_Plaque", 0.004f, new Block(new Vector3(0.084f, 0.084f, 0.01f), new Vector3(0f, 0f, -0.005f))), Vector3.zero, _white);
            GameObject pivot = Group(wallSwitch, "Bascule", new Vector3(0f, 0f, -0.011f));
            Part(pivot, "Touche", Blocks("Interrupteur_Touche", 0.003f, new Block(new Vector3(0.046f, 0.052f, 0.008f), Vector3.zero)), Vector3.zero, _white);
            Collider(wallSwitch, new Vector3(0.14f, 0.14f, 0.04f), new Vector3(0f, 0f, -0.01f));
            DeviceView device = Device(wallSwitch, "plafonnier", "Plafonnier", _breaker, false, true, 60);
            wallSwitch.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", pivot.transform);
            wallSwitch.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { light });
            Glow(shade, device, "Globe_Allume", new Color32(255, 230, 190, 255), 1.9f, _shade);
        }

        private void WallSocket(GameObject parent, string name, Vector3 position, float yaw)
        {
            GameObject socket = Group(parent, name, position, yaw);
            Part(socket, "Plaque", Blocks(name + "_Plaque", 0.004f, new Block(new Vector3(0.084f, 0.084f, 0.01f), new Vector3(0f, 0f, -0.005f))), Vector3.zero, _white);
            Part(socket, "Creux", Lathe(name + "_Creux", 28, new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.022f, 0.002f), new Vector2(0.026f, 0.002f), new Vector2(0.027f, 0f)), new Vector3(0f, 0f, -0.0102f), _art.Lit("Prise_Creux", new Color32(150, 148, 142, 255), 0.3f))
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        // ---------- Lumière du jour et extérieur ----------

        private void BuildAmbience(GameObject parent)
        {
            var sunObject = new GameObject("Soleil");
            sunObject.transform.SetParent(parent.transform, false);
            sunObject.transform.rotation = Quaternion.Euler(31f, 206f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 3f;
            sun.shadows = LightShadows.Soft;

            // Lumière du ciel qui entre par la fenêtre, puis rebond du soleil sur le parquet
            var skyObject = new GameObject("Ciel_Fenetre");
            skyObject.transform.SetParent(parent.transform, false);
            skyObject.transform.SetPositionAndRotation(new Vector3(0.45f, 1.7f, HalfZ - 0.02f), Quaternion.Euler(24f, 180f, 0f));
            var sky = skyObject.AddComponent<Light>();
            sky.type = LightType.Spot;
            sky.spotAngle = 160f;
            sky.innerSpotAngle = 60f;
            sky.color = new Color(0.78f, 0.88f, 1f);
            sky.intensity = 5f;
            sky.range = 6f;
            sky.shadows = LightShadows.Soft;
            PointLight(parent, "Rebond_Sol", new Vector3(-0.1f, 0.45f, 0.4f), new Color(1f, 0.82f, 0.64f), 0.8f, 4.5f, false);

            var probeObject = new GameObject("Reflets");
            probeObject.transform.SetParent(parent.transform, false);
            probeObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(HalfX * 2f, Height, HalfZ * 2f);
            probe.center = new Vector3(0f, Height / 2f - 1.3f, 0f);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.intensity = 0.7f;
        }
    }
}
