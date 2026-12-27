using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Chambre de départ. La fenêtre est au nord, le bureau à l'est, le lit à l'ouest, la porte au sud.
    /// </summary>
    internal sealed class BedroomBuilder : InteriorBuilder
    {
        public BedroomBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Bedroom, Name = "Chambre", FileName = "Chambre", HalfX = CornerX, HalfZ = CornerZ, Height = 2.5f, Style = FacadeStyle.Plaster,
            Back = new[] { new Opening(0.45f, 1.4f, 0.9f, 2.15f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material floor = _art.Lit("Plancher", new Color32(226, 214, 200, 255), 0.42f, texture: "Plancher", normalMap: "Plancher_Normales", normalScale: 0.6f, tiling: 0.62f);
            BuildShell(structure, floor, SoundId.PasBois, _wall, _accentWall, _white);
            BuildSkirting(structure, 0.08f, 0.014f, _white);
            BuildWindow(Group(room, "Fenetre", new Vector3(0.45f, 0f, HalfZ)));
            BuildBed(Group(room, "Lit", new Vector3(-1.66f, 0f, 0.86f)));
            BuildNightstand(Group(room, "Chevet", new Vector3(-0.88f, 0f, 1.66f)));
            BuildDecoration(Group(room, "Decoration"));
            BuildCeilingLight(Group(room, "Plafonnier", new Vector3(0f, Height, 0f)), corner);

            GameObject sockets = Group(room, "Prises");
            PcSocket(sockets, "nord", new Vector3(-0.3f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest", new Vector3(-HalfX, 0.28f, -0.62f), -90f);
            PcSocket(sockets, "nord-est", new Vector3(HalfX, 0.28f, 1.5f), 90f, 1);
            PcSocket(sockets, "sud-ouest", new Vector3(-HalfX, 0.28f, -1.5f), -90f, 2);
            BuildFan(room, new Vector3(0.28f, 0f, 1.38f), -40f, 1f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(HalfX, 2.16f, 1.28f), 90f, 1f);
            BuildDaylight(Group(room, "Jour"));
        }

        // ---------- Structure ----------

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

        private void BuildDecoration(GameObject parent)
        {
            GameObject rug = Part(parent, "Tapis", Picture("Tapis", 1.75f, 1.2f), new Vector3(-0.15f, 0.0032f, 0.1f), // un tapis ras : les câbles passent dessus
                _art.Lit("Tapis", new Color32(236, 236, 236, 255), 0.03f, texture: "Tapis"));
            rug.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Box(parent, "Tapis_Epaisseur", new Vector3(1.75f, 0.0028f, 1.2f), new Vector3(-0.15f, 0.0014f, 0.1f), _sheet, 0f);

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

        // ---------- Électricité ----------

        private void BuildCeilingLight(GameObject parent, GameObject corner)
        {
            Part(parent, "Suspension", Cable("Plafonnier_Fil", 0.004f, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.24f, 0f)), Vector3.zero, _black);
            Part(parent, "Rosace", Lathe("Plafonnier_Rosace", 32, new Vector2(0.05f, 0f), new Vector2(0.045f, -0.02f), new Vector2(0f, -0.022f)), Vector3.zero, _white);
            GameObject shade = Part(parent, "Globe", Soft("Plafonnier_Globe", new Vector3(0.3f, 0.24f, 0.3f), 0.12f), new Vector3(0f, -0.34f, 0f), _shade);
            shade.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light light = PointLight(parent, "Lumiere", new Vector3(0f, -0.34f, 0f), new Color(1f, 0.86f, 0.68f), 3.6f, 7f, true);

            DeviceView device = LightSwitch(corner, light);
            Glow(shade, device, "Globe_Allume", new Color32(255, 230, 190, 255), 1.9f, _shade);
        }

        private void BuildDaylight(GameObject parent)
        {
            // Lumière du ciel qui entre par la fenêtre, puis rebond du soleil sur le parquet
            var skyObject = new GameObject("Ciel_Fenetre");
            skyObject.transform.SetParent(parent.transform, false);
            skyObject.transform.SetLocalPositionAndRotation(new Vector3(0.45f, 1.7f, HalfZ - 0.02f), Quaternion.Euler(24f, 180f, 0f));
            var sky = skyObject.AddComponent<Light>();
            sky.type = LightType.Spot;
            sky.spotAngle = 160f;
            sky.innerSpotAngle = 60f;
            sky.color = new Color(0.78f, 0.88f, 1f);
            sky.intensity = 5f;
            sky.range = 6f;
            sky.shadows = LightShadows.Soft;
            PointLight(parent, "Rebond_Sol", new Vector3(-0.1f, 0.45f, 0.4f), new Color(1f, 0.82f, 0.64f), 0.8f, 4.5f, false);
        }
    }
}
