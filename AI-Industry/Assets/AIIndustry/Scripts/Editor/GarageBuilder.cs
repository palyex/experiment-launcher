using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Garage : portail au sud-ouest, établi à l'est, places pour PC au nord et à l'ouest.</summary>
    internal sealed class GarageBuilder : InteriorBuilder
    {
        private static readonly Opening[] Windows = { new Opening(-1.5f, 1.4f, 1.6f, 2.35f), new Opening(0.95f, 1.4f, 1.6f, 2.35f) };

        public GarageBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Garage, Name = "Garage", FileName = "Garage", HalfX = 3.5f, HalfZ = 3f, Height = 2.8f, Plot = new Vector3(14f, 0f, 0f), Style = FacadeStyle.Brick,
            Gate = new Opening(-1.9f, 2.6f, 0f, 2.3f), Back = Windows
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material floor = _art.Lit("Sol_Garage", new Color32(150, 154, 156, 255), 0.45f, texture: "Beton", tiling: 0.45f);
            Material walls = _art.Lit("Mur_Garage", new Color32(226, 226, 220, 255), 0.12f, normalMap: "Enduit_Normales", normalScale: 0.25f, tiling: 1.4f);
            BuildShell(structure, floor, SoundId.PasDur, walls, walls, _white);
            BuildSkirting(structure, 1.05f, 0.006f, _art.Lit("Soubassement_Garage", new Color32(74, 98, 106, 255), 0.35f));
            for (int i = 0; i < Windows.Length; i++) BuildGlazing(structure, "Fenetre_" + (i + 1), Windows[i], HalfZ + 0.08f, 2, _white);
            var beams = new List<Block>();
            for (int i = -2; i <= 2; i++) beams.Add(new Block(new Vector3(0.09f, 0.16f, HalfZ * 2f), new Vector3(i * 1.4f, Height - 0.08f, 0f)));
            Part(structure, "Solives", Blocks("Garage_Solives", 0.005f, beams.ToArray()), Vector3.zero, _wood);

            GameObject sockets = Group(room, "Prises");
            PcSocket(sockets, "nord-1", new Vector3(-2.4f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-2", new Vector3(-0.6f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-3", new Vector3(1.2f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 0.8f), -90f);
            PcSocket(sockets, "nord-4", new Vector3(2.5f, 0.28f, HalfZ), 0f, 1);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, 0.28f, -0.6f), -90f, 2);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(0.3f, 0.62f, HalfZ)), "box-nord");

            CeilingTubes(room, corner, 1.5f, 4.2f, 8f, new Color(0.96f, 0.97f, 1f), new Vector3(-1.6f, Height - 0.2f, 0.7f), new Vector3(1.6f, Height - 0.2f, 0.7f), new Vector3(0.4f, Height - 0.2f, -1.7f));
            BuildFan(room, new Vector3(0.2f, 0f, 0.6f), -160f, 1.1f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(2.6f, 2.36f, HalfZ), 0f, 1f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(-HalfX, 2.36f, 1.9f), -90f, 1f);

            BuildWorkbench(Group(room, "Etabli", new Vector3(HalfX - 0.31f, 0f, 1.5f), 90f));
            BuildTrolley(Group(room, "Servante", new Vector3(HalfX - 0.27f, 0f, 0.4f), 90f));
            BuildWallShelf(Group(room, "Etagere", new Vector3(-HalfX + 0.17f, 1.72f, 0.1f), -90f));
            BuildTyres(Group(room, "Pneus", new Vector3(-3.13f, 0f, -1.85f)));
        }

        private void BuildWorkbench(GameObject bench)
        {
            Box(bench, "Plateau", new Vector3(1.5f, 0.05f, 0.6f), new Vector3(0f, 0.87f, 0f), _wood, 0.006f);
            Part(bench, "Pieds", Blocks("Etabli_Pieds", 0.004f,
                new Block(new Vector3(0.07f, 0.85f, 0.07f), new Vector3(-0.68f, 0.425f, -0.23f)), new Block(new Vector3(0.07f, 0.85f, 0.07f), new Vector3(0.68f, 0.425f, -0.23f)),
                new Block(new Vector3(0.07f, 0.85f, 0.07f), new Vector3(-0.68f, 0.425f, 0.23f)), new Block(new Vector3(0.07f, 0.85f, 0.07f), new Vector3(0.68f, 0.425f, 0.23f)),
                new Block(new Vector3(1.4f, 0.03f, 0.5f), new Vector3(0f, 0.2f, 0f)), new Block(new Vector3(1.4f, 0.09f, 0.03f), new Vector3(0f, 0.79f, -0.25f))), Vector3.zero, _darkWood);
            Collider(bench, new Vector3(1.5f, 0.9f, 0.6f), new Vector3(0f, 0.45f, 0f));
            Material blue = _art.Lit("Outil_Bleu", new Color32(42, 92, 170, 255), 0.45f), red = _art.Lit("Outil_Rouge", new Color32(196, 48, 40, 255), 0.45f), chrome = _art.Lit("Outil_Chrome", new Color32(190, 194, 198, 255), 0.7f, 0.9f);
            // Étau
            Part(bench, "Etau", Blocks("Etau", 0.006f,
                new Block(new Vector3(0.14f, 0.05f, 0.16f), new Vector3(0f, 0.025f, 0f)), new Block(new Vector3(0.12f, 0.09f, 0.06f), new Vector3(0f, 0.09f, 0.03f)), new Block(new Vector3(0.12f, 0.09f, 0.045f), new Vector3(0f, 0.09f, -0.07f)), new Block(new Vector3(0.05f, 0.04f, 0.2f), new Vector3(0f, 0.07f, -0.04f))), new Vector3(-0.52f, 0.895f, -0.18f), blue);
            Part(bench, "Etau_Manivelle", Cable("Etau_Manivelle", 0.006f, new Vector3(-0.08f, 0f, 0f), new Vector3(0.08f, 0f, 0f)), new Vector3(-0.52f, 0.96f, -0.33f), chrome);
            // Panneau perforé et ses outils
            Box(bench, "Panneau", new Vector3(1.4f, 0.75f, 0.015f), new Vector3(0f, 1.52f, 0.295f), _art.Lit("Panneau_Outils", new Color32(214, 208, 194, 255), 0.2f), 0.002f);
            var holes = new List<Block>();
            for (int x = 0; x < 27; x++)
            for (int y = 0; y < 14; y++) holes.Add(new Block(new Vector3(0.008f, 0.008f, 0.001f), new Vector3(-0.65f + x * 0.05f, 1.195f + y * 0.05f, 0.287f)));
            Part(bench, "Trous", Blocks("Panneau_Trous", 0f, holes.ToArray()), Vector3.zero, _black);
            var steel = new List<Block>();
            var handles = new List<Block>();
            for (int i = 0; i < 6; i++) // clés plates, de la plus grande à la plus petite
            {
                float length = 0.26f - i * 0.028f, x = -0.6f + i * 0.075f;
                steel.Add(new Block(new Vector3(0.016f, length, 0.006f), new Vector3(x, 1.7f - length / 2f, 0.275f)));
                steel.Add(new Block(new Vector3(0.036f, 0.03f, 0.008f), new Vector3(x, 1.7f, 0.275f)));
                steel.Add(new Block(new Vector3(0.03f, 0.026f, 0.008f), new Vector3(x, 1.7f - length, 0.275f)));
            }
            for (int i = 0; i < 5; i++) // tournevis
            {
                float x = -0.02f + i * 0.06f;
                handles.Add(new Block(new Vector3(0.026f, 0.1f, 0.026f), new Vector3(x, 1.69f, 0.268f)));
                steel.Add(new Block(new Vector3(0.007f, 0.12f - i * 0.012f, 0.007f), new Vector3(x, 1.58f + i * 0.006f, 0.268f)));
            }
            steel.Add(new Block(new Vector3(0.13f, 0.036f, 0.034f), new Vector3(0.45f, 1.75f, 0.268f))); // marteau
            steel.Add(new Block(new Vector3(0.34f, 0.07f, 0.003f), new Vector3(0.36f, 1.27f, 0.275f))); // scie
            handles.Add(new Block(new Vector3(0.09f, 0.09f, 0.022f), new Vector3(0.56f, 1.28f, 0.272f)));
            Part(bench, "Outils_Acier", Blocks("Outils_Acier", 0.0015f, steel.ToArray()), Vector3.zero, chrome);
            Part(bench, "Outils_Manches", Blocks("Outils_Manches", 0.004f, handles.ToArray()), Vector3.zero, red);
            Box(bench, "Marteau_Manche", new Vector3(0.022f, 0.24f, 0.022f), new Vector3(0.45f, 1.62f, 0.268f), _wood, 0.005f);
            Material orange = _art.Lit("Pot_Orange", new Color32(228, 122, 44, 255), 0.4f);
            Mesh pot = Lathe("Pot_Peinture", 32, new Vector2(0f, 0.17f), new Vector2(0.07f, 0.17f), new Vector2(0.075f, 0.175f), new Vector2(0.082f, 0.17f), new Vector2(0.08f, 0.16f), new Vector2(0.08f, 0f), new Vector2(0f, 0f));
            Part(bench, "Pot_1", pot, new Vector3(0.6f, 0.895f, 0.14f), orange);
            Part(bench, "Pot_2", pot, new Vector3(0.42f, 0.895f, 0.17f), blue);
            Part(bench, "Pot_3", pot, new Vector3(-0.42f, 0.215f, 0.05f), _white);
            Box(bench, "Caisse", new Vector3(0.44f, 0.2f, 0.24f), new Vector3(0.3f, 0.315f, 0f), red, 0.012f);
        }

        /// <summary>Servante d'atelier à tiroirs, sur roulettes.</summary>
        private void BuildTrolley(GameObject trolley)
        {
            Material red = _art.Lit("Outil_Rouge", new Color32(196, 48, 40, 255), 0.45f);
            Box(trolley, "Corps", new Vector3(0.62f, 0.76f, 0.42f), new Vector3(0f, 0.49f, 0f), red, 0.012f);
            Box(trolley, "Dessus", new Vector3(0.64f, 0.02f, 0.44f), new Vector3(0f, 0.88f, 0f), _black, 0.006f);
            var fronts = new List<Block>();
            var grips = new List<Block>();
            for (int i = 0; i < 5; i++)
            {
                float height = i == 0 ? 0.2f : 0.11f, y = i == 0 ? 0.24f : 0.28f + i * 0.125f;
                fronts.Add(new Block(new Vector3(0.57f, height, 0.014f), new Vector3(0f, y, -0.215f)));
                grips.Add(new Block(new Vector3(0.5f, 0.014f, 0.018f), new Vector3(0f, y + height / 2f - 0.018f, -0.228f)));
            }
            Part(trolley, "Tiroirs", Blocks("Servante_Tiroirs", 0.004f, fronts.ToArray()), Vector3.zero, red);
            Part(trolley, "Poignees", Blocks("Servante_Poignees", 0.003f, grips.ToArray()), Vector3.zero, _art.Lit("Outil_Chrome", new Color32(190, 194, 198, 255), 0.7f, 0.9f));
            Mesh wheel = Lathe("Servante_Roue", 20, new Vector2(0f, 0.015f), new Vector2(0.045f, 0.015f), new Vector2(0.05f, 0f), new Vector2(0.045f, -0.015f), new Vector2(0f, -0.015f));
            for (int i = 0; i < 4; i++) Part(trolley, "Roue_" + (i + 1), wheel, new Vector3(i % 2 == 0 ? -0.25f : 0.25f, 0.05f, i < 2 ? -0.15f : 0.15f), _black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Collider(trolley, new Vector3(0.64f, 0.9f, 0.46f), new Vector3(0f, 0.45f, 0f));
        }

        private void BuildWallShelf(GameObject shelf)
        {
            Box(shelf, "Planche", new Vector3(2.4f, 0.03f, 0.32f), Vector3.zero, _wood, 0.004f, true);
            Part(shelf, "Equerres", Blocks("Garage_Equerres", 0.002f,
                new Block(new Vector3(0.03f, 0.02f, 0.28f), new Vector3(-0.9f, -0.025f, 0.02f)), new Block(new Vector3(0.03f, 0.22f, 0.02f), new Vector3(-0.9f, -0.12f, 0.15f)),
                new Block(new Vector3(0.03f, 0.02f, 0.28f), new Vector3(0.9f, -0.025f, 0.02f)), new Block(new Vector3(0.03f, 0.22f, 0.02f), new Vector3(0.9f, -0.12f, 0.15f))), Vector3.zero, _metal);
            Material card = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f), tape = _art.Lit("Ruban_Adhesif", new Color32(208, 180, 134, 255), 0.55f), bin = _art.Lit("Bac_Gris", new Color32(96, 104, 114, 255), 0.35f);
            float[] places = { -0.95f, -0.42f, 0.62f, 1f };
            float[] widths = { 0.42f, 0.5f, 0.32f, 0.3f };
            for (int i = 0; i < places.Length; i++)
            {
                float height = 0.2f + i % 3 * 0.06f;
                Box(shelf, "Boite_" + (i + 1), new Vector3(widths[i], height, 0.27f), new Vector3(places[i], 0.015f + height / 2f, 0f), i == 3 ? bin : card, 0.006f);
                if (i < 3) Box(shelf, "Ruban_" + (i + 1), new Vector3(0.05f, 0.002f, 0.272f), new Vector3(places[i], 0.016f + height, 0f), tape, 0f);
            }
            Part(shelf, "Casque", Soft("Garage_Casque", new Vector3(0.24f, 0.2f, 0.28f), 0.09f), new Vector3(0.12f, 0.115f, 0f), _art.Lit("Outil_Bleu", new Color32(42, 92, 170, 255), 0.45f));
        }

        private void BuildTyres(GameObject stack)
        {
            Mesh tyre = Lathe("Pneu", 48, new Vector2(0.17f, 0.18f), new Vector2(0.2f, 0.195f), new Vector2(0.28f, 0.195f), new Vector2(0.315f, 0.165f), new Vector2(0.32f, 0.1f), new Vector2(0.315f, 0.035f), new Vector2(0.28f, 0.005f), new Vector2(0.2f, 0.005f), new Vector2(0.17f, 0.02f), new Vector2(0.17f, 0.18f));
            Material rubber = _art.Lit("Pneu", new Color32(28, 29, 31, 255), 0.18f);
            for (int i = 0; i < 4; i++) Part(stack, "Pneu_" + (i + 1), tyre, new Vector3(i % 2 * 0.02f - 0.01f, i * 0.197f, i % 3 * 0.015f), rubber);
            Collider(stack, new Vector3(0.62f, 0.79f, 0.62f), new Vector3(0f, 0.395f, 0f));
        }
    }
}
