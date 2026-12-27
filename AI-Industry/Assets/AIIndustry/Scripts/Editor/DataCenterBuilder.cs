using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Centre de données : façade vitrée, dalles techniques, chemins de câbles et deux bornes centrales.</summary>
    internal sealed class DataCenterBuilder : InteriorBuilder
    {
        private static readonly Opening Front = new Opening(-2f, 7f, 0.12f, 2.9f);

        public DataCenterBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.DataCenter, Name = "Centre de données", FileName = "CentreDeDonnees", HalfX = 6.3f, HalfZ = 5f, Height = 3.6f, Plot = new Vector3(0f, 0f, -26.8f), Yaw = 180f, Style = FacadeStyle.Glass,
            FrontWindows = new[] { Front }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material tiles = _art.Lit("Dalle_Technique", new Color32(206, 211, 218, 255), 0.55f), walls = _art.Lit("Mur_Centre", new Color32(74, 84, 102, 255), 0.3f), ceiling = _art.Lit("Plafond_Centre", new Color32(46, 52, 64, 255), 0.2f);
            BuildShell(structure, tiles, SoundId.PasDur, walls, walls, ceiling);
            BuildSkirting(structure, 0.12f, 0.016f, _metal);
            BuildGlazing(structure, "Facade_Vitree", Front, -HalfZ - 0.08f, 5, _metal);
            BuildFloorJoints(structure);
            BuildLightLines(structure);
            BuildCableTrays(Group(room, "Chemins_De_Cables"));

            GameObject sockets = Group(room, "Prises");
            for (int i = 0; i < 6; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(-4.9f + i * 1.6f, 0.3f, HalfZ), 0f);
            for (int i = 0; i < 3; i++)
            {
                PcSocket(sockets, "ouest-" + (i + 1), new Vector3(-HalfX, 0.3f, 2.8f - i * 1.7f), -90f);
                PcSocket(sockets, "est-" + (i + 1), new Vector3(HalfX, 0.3f, 2.8f - i * 1.7f), 90f);
            }
            int rank = 1;
            foreach (float x in new[] { -2.6f, 0.9f }) BuildIsland(Group(room, x < 0f ? "Borne_Ouest" : "Borne_Est", new Vector3(x, 0f, 0.2f)), x < 0f ? "borne-ouest" : "borne-est", ref rank);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(0.7f, 0.66f, HalfZ)), "box-nord");
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Ouest", new Vector3(-HalfX, 0.66f, 1.95f), -90f), "box-ouest");
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, 0.66f, 1.95f), 90f), "box-est");

            CeilingTubes(room, corner, 2.2f, 0.1f, 5.2f, 9f, new Color(0.86f, 0.93f, 1f), new Vector2(-3.4f, 2f), new Vector2(3.4f, 2f), new Vector2(0f, 2f), new Vector2(-3.4f, -2f), new Vector2(3.4f, -2f), new Vector2(0f, -2f));
            BuildFan(room, new Vector3(3f, 0f, 0.6f), -150f, 1.4f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(-3.3f, 2.95f, HalfZ), 0f, 1.7f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(3.1f, 2.95f, HalfZ), 0f, 1.7f);
            BuildAirConditioner(room, Equipment.ThirdAirConditioner, new Vector3(-HalfX, 2.95f, 0f), -90f, 1.7f);
        }

        private void BuildFloorJoints(GameObject parent)
        {
            const float pitch = 0.6f;
            var joints = new List<Block>();
            for (float x = -HalfX + pitch; x < HalfX - 0.05f; x += pitch) joints.Add(new Block(new Vector3(0.006f, 0.0012f, HalfZ * 2f), new Vector3(x, 0.0004f, 0f)));
            for (float z = -HalfZ + pitch; z < HalfZ - 0.05f; z += pitch) joints.Add(new Block(new Vector3(HalfX * 2f, 0.0012f, 0.006f), new Vector3(0f, 0.0004f, z)));
            Part(parent, "Joints", Blocks("Centre_Joints", 0f, joints.ToArray()), Vector3.zero, _art.Lit("Joint_Dalle", new Color32(104, 112, 126, 255), 0.3f));
            // Dalles perforées : l'air froid monte devant chaque rangée
            var grilles = new List<Block>();
            for (int tile = 0; tile < 6; tile++)
                for (int i = 0; i < 9; i++) grilles.Add(new Block(new Vector3(0.44f, 0.0016f, 0.022f), new Vector3(-HalfX + 0.3f + (3 + tile * 2.6f > 19f ? 19 : Mathf.Floor(3 + tile * 2.6f)) * pitch, 0.0006f, HalfZ - 1.9f + (i - 4) * 0.05f)));
            Part(parent, "Grilles", Blocks("Centre_Grilles", 0f, grilles.ToArray()), Vector3.zero, _black);
        }

        /// <summary>Lignes bleues au sommet des murs, et panneaux acoustiques entre elles et le sol.</summary>
        private void BuildLightLines(GameObject parent)
        {
            Material blue = _art.Emissive("Ligne_Bleue", new Color32(64, 150, 255, 255), 2.4f);
            const float y = 3.42f, depth = 0.03f;
            Part(parent, "Lignes", Blocks("Centre_Lignes", 0f,
                new Block(new Vector3(HalfX * 2f, 0.025f, depth), new Vector3(0f, y, HalfZ - depth / 2f)), new Block(new Vector3(depth, 0.025f, HalfZ * 2f), new Vector3(HalfX - depth / 2f, y, 0f)), new Block(new Vector3(depth, 0.025f, HalfZ * 2f), new Vector3(-HalfX + depth / 2f, y, 0f))), Vector3.zero, blue)
                .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var seams = new List<Block>();
            for (float x = -HalfX + 1.2f; x < HalfX; x += 1.2f) seams.Add(new Block(new Vector3(0.008f, 3.2f, 0.004f), new Vector3(x, 1.7f, HalfZ - 0.002f)));
            for (float z = -HalfZ + 1.25f; z < HalfZ; z += 1.25f)
                foreach (float side in new[] { 1f, -1f }) seams.Add(new Block(new Vector3(0.004f, 3.2f, 0.008f), new Vector3(side * (HalfX - 0.002f), 1.7f, z)));
            Part(parent, "Panneaux", Blocks("Centre_Panneaux", 0f, seams.ToArray()), Vector3.zero, _black);
        }

        private void BuildCableTrays(GameObject parent)
        {
            var rails = new List<Block>();
            const float y = 2.5f, z = 3.9f, width = 0.34f;
            float length = HalfX * 2f - 0.6f;
            foreach (float side in new[] { -1f, 1f }) rails.Add(new Block(new Vector3(length, 0.07f, 0.012f), new Vector3(0f, y, z + side * width / 2f)));
            for (float x = -length / 2f; x <= length / 2f; x += 0.3f) rails.Add(new Block(new Vector3(0.02f, 0.012f, width), new Vector3(x, y - 0.028f, z)));
            for (float x = -length / 2f + 0.4f; x <= length / 2f; x += 2.3f)
                foreach (float side in new[] { -1f, 1f }) rails.Add(new Block(new Vector3(0.01f, Height - y, 0.01f), new Vector3(x, (Height + y) / 2f, z + side * width / 2f)));
            Part(parent, "Echelle", Blocks("Centre_Echelle", 0f, rails.ToArray()), Vector3.zero, _art.Lit("Outil_Chrome", new Color32(190, 194, 198, 255), 0.7f, 0.9f));
            var random = new System.Random(3);
            Material[] colors = { _art.Lit("Cable_Baie_Bleu", new Color32(44, 104, 214, 255), 0.4f), _art.Lit("Cable_Baie_Jaune", new Color32(240, 184, 40, 255), 0.4f), _black };
            for (int i = 0; i < 9; i++)
            {
                float side = (i - 4) * 0.032f, wave = 0.012f;
                var points = new Vector3[8];
                for (int p = 0; p < points.Length; p++) points[p] = new Vector3(-length / 2f + p * length / 7f, y - 0.012f + i % 2 * 0.012f, z + side + ((float)random.NextDouble() - 0.5f) * wave);
                CablePart(parent, "Faisceau_" + (i + 1), 0.0085f, colors[i % 3], points);
            }
        }

        /// <summary>Borne technique au milieu de la salle : quatre prises que l'électricien peut poser.</summary>
        private void BuildIsland(GameObject island, string id, ref int rank)
        {
            const float half = 0.16f;
            Box(island, "Borne", new Vector3(half * 2f, 1.15f, half * 2f), new Vector3(0f, 0.575f, 0f), _art.Lit("Borne_Technique", new Color32(58, 66, 80, 255), 0.45f, 0.3f), 0.01f, true);
            Box(island, "Anneau", new Vector3(half * 2f + 0.012f, 0.018f, half * 2f + 0.012f), new Vector3(0f, 1.02f, 0f), _art.Emissive("Ligne_Bleue", new Color32(64, 150, 255, 255), 2.4f), 0f);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                PcSocket(island, $"{id}-{i + 1}", Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -half) + Vector3.up * 0.4f, yaw, rank++);
            }
        }
    }
}
