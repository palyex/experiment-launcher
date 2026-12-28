using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Entrepôt : quai et serveurs au rez-de-chaussée derrière un grand portail, PC sur une mezzanine, sous une charpente en acier.</summary>
    internal sealed class WarehouseBuilder : InteriorBuilder
    {
        private static readonly Opening[] Windows = { new Opening(-3.6f, 2.6f, 5f, 6f), new Opening(0f, 2.6f, 5f, 6f), new Opening(3.6f, 2.6f, 5f, 6f) };
        private static readonly Opening[] Front = { new Opening(-2f, 4f, 4.3f, 5.7f), new Opening(3.2f, 2.6f, 4.3f, 5.7f) };
        private const float Storey = 3.3f, RoomX = 1.3f;

        public WarehouseBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Warehouse, Name = "Entrepôt", FileName = "Entrepot", HalfX = 5.5f, HalfZ = 4.5f, Height = 6.6f, Storey = Storey, RoomX = RoomX, Plot = new Vector3(-14f, 0f, 0f), Style = FacadeStyle.Steel,
            Gate = new Opening(-2f, 4f, 0f, 3.2f), FrontWindows = Front, Back = Windows
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material floor = _art.Lit("Sol_Entrepot", new Color32(172, 172, 168, 255), 0.4f, texture: "Beton", tiling: 0.35f);
            Material walls = _art.Lit("Mur_Entrepot", new Color32(196, 202, 206, 255), 0.3f, 0.15f), beam = _art.Lit("Charpente", new Color32(176, 62, 46, 255), 0.35f, 0.2f);
            BuildShell(structure, floor, SoundId.PasDur, walls, walls, _art.Lit("Plafond_Entrepot", new Color32(150, 156, 160, 255), 0.25f, 0.2f));
            BuildSkirting(structure, 0.22f, 0.02f, _metal);
            for (int i = 0; i < Windows.Length; i++) BuildGlazing(structure, "Fenetre_Haute_" + (i + 1), Windows[i], HalfZ + 0.08f, 4, _metal);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Portail_" + (i + 1), Front[i], -HalfZ - 0.08f, i == 0 ? 6 : 4, _metal);
            BuildCladding(structure, walls);
            BuildFrame(structure, beam);

            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Entrepot", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = -1f, StairsX = -4.5f, StairsStart = -3.2f, StairsEnd = 1.2f, Posts = new[] { -4.38f, -1.05f, 2.28f, 5.38f }, Footstep = SoundId.PasBois,
                Floor = _art.Lit("Plancher_Mezzanine", new Color32(214, 178, 136, 255), 0.25f, texture: "Bois", tiling: 0.55f), Steel = beam, Tread = _metal, Rail = _art.Lit("Rambarde_Jaune", new Color32(240, 186, 44, 255), 0.45f, 0.1f)
            });

            // Rez-de-chaussée : les serveurs
            GameObject sockets = Group(room, "Prises");
            ServerRow(sockets, -4.1f, 0, 0, 0, 1, 3, 5, 6);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_1", new Vector3(-2.15f, 1.25f, HalfZ)), "box-serveurs-1", 1.13f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_2", new Vector3(1.75f, 1.25f, HalfZ)), "box-serveurs-2", 1.13f);
            Docks(Group(room, "Quai"), -3.5f, -2.35f);
            new ForkliftBuilder(_art, _products).Build(room, new Vector3(3.3f, 0f, 0.35f), -90f);

            // Étage : les PC
            float outlet = Storey + 0.4f, box = Storey + 0.66f;
            float[] north = { -4.2f, -2.4f, -0.6f, 1.2f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], outlet, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, outlet, 2.6f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, outlet, 2.6f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, outlet, 1f), 90f);
            PcSocket(sockets, "nord-5", new Vector3(3f, outlet, HalfZ), 0f, 2);
            PcSocket(sockets, "nord-6", new Vector3(4.6f, outlet, HalfZ), 0f, 4);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(0.3f, box, HalfZ)), "box-nord", 0.65f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, box, 1.8f), 90f), "box-est", 0.65f);

            const float high = 5.7f, low = 2.72f;
            CeilingTubes(room, corner, 1.8f, 6.5f, 9.5f, new Color(0.95f, 0.97f, 1f), new Vector3(-2.6f, high, -2.4f), new Vector3(2.8f, high, -2.4f), new Vector3(-2.8f, high, 1.8f), new Vector3(2.8f, high, 1.8f),
                new Vector3(-2.8f, low, 2.2f), new Vector3(0.6f, low, 2.2f), new Vector3(3.8f, low, 2.2f), new Vector3(3.2f, low, -2.7f));
            BuildFan(room, new Vector3(1.6f, Storey, 0.6f), -150f, 1.35f);
            BuildLounge(room, new Vector3(-1.4f, Storey, -0.65f), 180f, new Color32(62, 86, 104, 255));
            Monstera(room, new Vector3(-0.05f, Storey, -0.62f));
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(HalfX, 5.6f, 1.8f), 90f, 1.5f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(-HalfX, 5.6f, 2.2f), -90f, 1.5f);
            BuildAirConditioner(room, Equipment.ThirdAirConditioner, new Vector3(HalfX, 5.6f, 0f), 90f, 1.5f);

            BuildRack(Group(room, "Rayonnage", new Vector3(HalfX - 0.48f, 0f, 1.15f), 90f));
            BuildPallet(Group(room, "Palette", new Vector3(1.05f, 0f, -3.85f), 4f), 3);
            BuildMarkings(Group(room, "Marquage"));
        }

        /// <summary>Tôle ondulée : nervures verticales au-dessus d'une bande lisse où passent les prises.</summary>
        private void BuildCladding(GameObject parent, Material material)
        {
            const float from = 1.1f, relief = 0.018f;
            var ribs = new List<Block>();
            for (float z = -HalfZ + 0.12f; z < HalfZ; z += 0.24f)
                foreach (float side in new[] { 1f, -1f }) ribs.Add(new Block(new Vector3(relief, Height - from, 0.07f), new Vector3(side * (HalfX - relief / 2f), (Height + from) / 2f, z)));
            for (float x = -HalfX + 0.12f; x < HalfX; x += 0.24f) ribs.Add(new Block(new Vector3(0.07f, Windows[0].Bottom - from, relief), new Vector3(x, (Windows[0].Bottom + from) / 2f, HalfZ - relief / 2f)));
            Part(parent, "Nervures", Blocks("Entrepot_Nervures", 0f, ribs.ToArray()), Vector3.zero, material);
            Part(parent, "Lisse", Blocks("Entrepot_Lisse", 0.003f,
                new Block(new Vector3(0.03f, 0.05f, HalfZ * 2f), new Vector3(HalfX - 0.015f, from, 0f)), new Block(new Vector3(0.03f, 0.05f, HalfZ * 2f), new Vector3(-HalfX + 0.015f, from, 0f)), new Block(new Vector3(HalfX * 2f, 0.05f, 0.03f), new Vector3(0f, from, HalfZ - 0.015f))), Vector3.zero, _metal);
        }

        /// <summary>Poteaux et fermes en treillis.</summary>
        private void BuildFrame(GameObject parent, Material material)
        {
            var steel = new List<Block>();
            foreach (float z in new[] { -1.95f, 0f, 3.45f }) // celle du milieu n'a pas de poteau : il gênerait un PC
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    if (z == 0f) continue;
                    float x = side * (HalfX - 0.09f);
                    steel.Add(new Block(new Vector3(0.012f, Height, 0.14f), new Vector3(x, Height / 2f, z)));
                    steel.Add(new Block(new Vector3(0.18f, Height, 0.014f), new Vector3(x, Height / 2f, z + 0.07f)));
                    steel.Add(new Block(new Vector3(0.18f, Height, 0.014f), new Vector3(x, Height / 2f, z - 0.07f)));
                }
                steel.Add(new Block(new Vector3(HalfX * 2f, 0.07f, 0.1f), new Vector3(0f, Height - 0.05f, z)));
                steel.Add(new Block(new Vector3(HalfX * 2f, 0.06f, 0.08f), new Vector3(0f, Height - 0.5f, z)));
                for (int i = 0; i <= 10; i++) steel.Add(new Block(new Vector3(0.04f, 0.42f, 0.04f), new Vector3((i - 5) * 1.08f, Height - 0.28f, z)));
            }
            GameObject frame = Part(parent, "Charpente", Blocks("Entrepot_Charpente", 0f, steel.ToArray()), Vector3.zero, material);
            foreach (float z in new[] { -1.95f, 3.45f })
                foreach (float side in new[] { 1f, -1f }) Collider(frame, new Vector3(0.18f, Height, 0.16f), new Vector3(side * (HalfX - 0.09f), Height / 2f, z));
        }

        /// <summary>Rayonnage à palettes, contre le mur (fond en +Z local).</summary>
        private void BuildRack(GameObject rack)
        {
            const float width = 2.3f, depth = 0.86f;
            Material blue = _art.Lit("Rayonnage_Bleu", new Color32(40, 84, 160, 255), 0.4f), orange = _art.Lit("Rayonnage_Orange", new Color32(236, 118, 36, 255), 0.4f);
            var posts = new List<Block>();
            var rails = new List<Block>();
            var decks = new List<Block>();
            foreach (float x in new[] { -width / 2f, width / 2f })
            {
                foreach (float z in new[] { -depth / 2f, depth / 2f }) posts.Add(new Block(new Vector3(0.07f, 2.7f, 0.07f), new Vector3(x, 1.35f, z)));
                for (int i = 0; i < 6; i++) posts.Add(new Block(new Vector3(0.03f, 0.03f, depth), new Vector3(x, 0.25f + i * 0.45f, 0f)));
            }
            foreach (float y in new[] { 0.95f, 1.95f })
            {
                foreach (float z in new[] { -depth / 2f, depth / 2f }) rails.Add(new Block(new Vector3(width - 0.07f, 0.1f, 0.045f), new Vector3(0f, y, z)));
                decks.Add(new Block(new Vector3(width - 0.08f, 0.02f, depth - 0.06f), new Vector3(0f, y + 0.05f, 0f)));
            }
            Part(rack, "Montants", Blocks("Rayonnage_Montants", 0.003f, posts.ToArray()), Vector3.zero, blue);
            Part(rack, "Lisses", Blocks("Rayonnage_Lisses", 0.004f, rails.ToArray()), Vector3.zero, orange);
            Part(rack, "Plateaux", Blocks("Rayonnage_Plateaux", 0f, decks.ToArray()), Vector3.zero, _metal);
            var random = new System.Random(7);
            foreach (float y in new[] { 0f, 1.01f, 2.01f })
                for (int i = 0; i < 3; i++)
                {
                    float size = 0.46f + (float)random.NextDouble() * 0.16f, height = 0.34f + (float)random.NextDouble() * 0.3f;
                    Carton(rack, $"Carton_{y:0}_{i + 1}", new Vector3(size, height, 0.56f), new Vector3((i - 1) * 0.72f, y, 0f), (float)random.NextDouble() * 8f - 4f);
                }
            Collider(rack, new Vector3(width + 0.08f, 2.7f, depth + 0.08f), new Vector3(0f, 1.35f, 0f));
        }

        private void BuildPallet(GameObject pallet, int layers)
        {
            var planks = new List<Block>();
            for (int i = 0; i < 6; i++) planks.Add(new Block(new Vector3(0.98f, 0.02f, 0.1f), new Vector3(0f, 0.13f, -0.35f + i * 0.14f)));
            for (int i = 0; i < 3; i++) planks.Add(new Block(new Vector3(0.1f, 0.12f, 0.8f), new Vector3((i - 1) * 0.42f, 0.06f, 0f)));
            Part(pallet, "Bois", Blocks("Palette_Bois", 0.003f, planks.ToArray()), Vector3.zero, _wood);
            for (int layer = 0; layer < layers; layer++)
                for (int i = 0; i < (layer == layers - 1 ? 1 : 2); i++) Carton(pallet, $"Carton_{layer + 1}_{i + 1}", new Vector3(0.46f, 0.36f, 0.72f), new Vector3((i - 0.5f) * 0.48f, 0.14f + layer * 0.362f, 0f), layer * 1.5f);
            Collider(pallet, new Vector3(1f, 0.14f + layers * 0.36f, 0.82f), new Vector3(0f, (0.14f + layers * 0.36f) / 2f, 0f));
        }

        private void Carton(GameObject parent, string name, Vector3 size, Vector3 foot, float yaw)
        {
            GameObject box = Group(parent, name, foot, yaw);
            Box(box, "Boite", size, new Vector3(0f, size.y / 2f, 0f), _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f), 0.005f);
            Material tape = _art.Lit("Ruban_Adhesif", new Color32(208, 180, 134, 255), 0.55f);
            Part(box, "Ruban", Blocks(parent.name + name + "_Ruban", 0f,
                new Block(new Vector3(0.05f, 0.002f, size.z + 0.002f), new Vector3(0f, size.y, 0f)), new Block(new Vector3(0.05f, 0.1f, 0.002f), new Vector3(0f, size.y - 0.05f, -size.z / 2f - 0.0005f))), Vector3.zero, tape);
        }

        private void BuildMarkings(GameObject parent)
        {
            Material yellow = _art.Lit("Marquage_Jaune", new Color32(244, 194, 48, 255), 0.35f);
            const float line = 0.09f, y = 0.002f;
            Part(parent, "Allees", Blocks("Entrepot_Marquage", 0f,
                new Block(new Vector3(8.6f, 0.003f, line), new Vector3(-0.2f, y, HalfZ - 1.6f)),
                new Block(new Vector3(line, 0.003f, 1.55f), new Vector3(4.1f, y, HalfZ - 0.8f))), Vector3.zero, yellow);
        }
    }
}
