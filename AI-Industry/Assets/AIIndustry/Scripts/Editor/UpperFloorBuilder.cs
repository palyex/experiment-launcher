using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Mezzanine des grands locaux : plancher sur poutres, escalier droit le long du mur ouest et garde-corps.
    /// Repère du local. L'escalier monte du sud vers le nord.
    /// </summary>
    internal sealed class UpperFloorBuilder : SceneBuilder
    {
        /// <summary>Dimensions de la mezzanine et de son escalier.</summary>
        internal sealed class Shape
        {
            public string Name;
            public float HalfX, HalfZ, Height, Edge, StairsX, StairsStart, StairsEnd;

            /// <summary>À l'est de ce X, le plancher continue jusqu'à la façade.</summary>
            public float RoomX;

            /// <summary>Trou de l'ascenseur contre le mur est : X de son côté ouest, puis ses deux Z. Null s'il n'y en a pas.</summary>
            public (float West, float South, float North)? Shaft;
            public Material Floor, Steel, Tread, Rail;
            public SoundId Footstep;

            /// <summary>Panneaux du garde-corps en verre, ou barres d'acier si null.</summary>
            public Material Glass;

            /// <summary>X des poteaux qui portent le bord.</summary>
            public float[] Posts;
        }

        private const float Slab = 0.2f, GuardHeight = 1.05f, Bar = 0.045f, WallGap = 0.2f;

        public UpperFloorBuilder(ArtLibrary art) : base(art) { }

        public void Build(GameObject parent, Shape shape)
        {
            GameObject group = Group(parent, "Etage");
            group.AddComponent<UpperFloorView>().Set("height", shape.Height).Set("edge", shape.Edge).Set("stairsX", shape.StairsX).Set("stairsStart", shape.StairsStart).Set("stairsEnd", shape.StairsEnd).Set("roomX", shape.RoomX);
            BuildFloor(group, shape);
            BuildStairs(Group(group, "Escalier"), shape);
            BuildGuards(Group(group, "Garde_Corps"), shape);
        }

        private void BuildFloor(GameObject parent, Shape s)
        {
            float middle = s.Height - Slab / 2f;
            Plate(Group(parent, "Mezzanine"), s, s.StairsX, s.HalfX, s.Edge, s.HalfZ, s.Height);
            Plate(Group(parent, "Chambre"), s, s.RoomX, s.HalfX, -s.HalfZ, s.Edge, s.Height);
            var landing = new Vector3(s.StairsX + s.HalfX, Slab, s.HalfZ - s.StairsEnd);
            GameObject west = Group(parent, "Palier");
            Surface(Box(west, "Sol_Etage", landing, new Vector3((s.StairsX - s.HalfX) / 2f, middle, (s.HalfZ + s.StairsEnd) / 2f), s.Floor, 0f, true), s.Footstep);

            // Poutres en I : ailes et âme, puis la rive qui ferme le bord
            var steel = new List<Block>();
            float top = s.Height - Slab;
            foreach (float x in s.Posts)
            {
                float from = x < s.StairsX ? s.StairsEnd : s.Edge;
                Beam(steel, new Vector3(x, top - 0.09f, (from + s.HalfZ) / 2f), s.HalfZ - from, false);
                steel.Add(new Block(new Vector3(0.14f, top, 0.012f), new Vector3(x, top / 2f, s.Edge + 0.02f)));
                steel.Add(new Block(new Vector3(0.14f, top, 0.012f), new Vector3(x, top / 2f, s.Edge + 0.16f)));
                steel.Add(new Block(new Vector3(0.012f, top, 0.14f), new Vector3(x, top / 2f, s.Edge + 0.09f)));
                steel.Add(new Block(new Vector3(0.26f, 0.016f, 0.26f), new Vector3(x, 0.008f, s.Edge + 0.09f)));
            }
            Beam(steel, new Vector3((s.HalfX + s.StairsX) / 2f, top - 0.09f, s.Edge + 0.09f), s.HalfX - s.StairsX, true);
            steel.Add(new Block(new Vector3(s.RoomX - s.StairsX, Slab + 0.02f, 0.014f), new Vector3((s.RoomX + s.StairsX) / 2f, middle, s.Edge - 0.007f)));
            steel.Add(new Block(new Vector3(0.014f, Slab + 0.02f, s.Edge + s.HalfZ), new Vector3(s.RoomX - 0.007f, middle, (s.Edge - s.HalfZ) / 2f)));
            Beam(steel, new Vector3(s.RoomX + 0.07f, top - 0.09f, (s.Edge - s.HalfZ) / 2f), s.Edge + s.HalfZ, false);
            steel.Add(new Block(new Vector3(0.014f, Slab + 0.02f, s.StairsEnd - s.Edge), new Vector3(s.StairsX - 0.007f, middle, (s.StairsEnd + s.Edge) / 2f)));
            GameObject frame = Part(parent, "Poutres", Blocks(s.Name + "_Etage_Poutres", 0f, steel.ToArray()), Vector3.zero, s.Steel);
            foreach (float x in s.Posts) Collider(frame, new Vector3(0.16f, top, 0.16f), new Vector3(x, top / 2f, s.Edge + 0.09f));
        }

        /// <summary>Second étage, plein, percé seulement par l'ascenseur.</summary>
        public void BuildTop(GameObject parent, Shape shape, float height) => Plate(Group(parent, "Second_Etage"), shape, -shape.HalfX, shape.HalfX, -shape.HalfZ, shape.HalfZ, height);

        /// <summary>Plancher rectangulaire, découpé autour de l'ascenseur s'il le touche.</summary>
        private void Plate(GameObject parent, Shape s, float west, float east, float south, float north, float height)
        {
            void Tile(string name, float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 < 0.001f || z1 - z0 < 0.001f) return;
                Surface(Box(Group(parent, name), "Sol_Etage", new Vector3(x1 - x0, Slab, z1 - z0), new Vector3((x0 + x1) / 2f, height - Slab / 2f, (z0 + z1) / 2f), s.Floor, 0f, true), s.Footstep);
            }
            if (!(s.Shaft is (float hole, float from, float to)) || to <= south || from >= north)
            {
                Tile("Plein", west, east, south, north);
                return;
            }
            Tile("Ouest", west, hole, south, north);
            Tile("Sud", hole, east, south, from);
            Tile("Nord", hole, east, to, north);
        }

        private static void Beam(List<Block> steel, Vector3 center, float length, bool alongX)
        {
            Vector3 Size(float across, float tall) => alongX ? new Vector3(length, tall, across) : new Vector3(across, tall, length);
            steel.Add(new Block(Size(0.012f, 0.16f), center));
            foreach (float side in new[] { -1f, 1f }) steel.Add(new Block(Size(0.12f, 0.012f), center + new Vector3(0f, side * 0.084f, 0f)));
        }

        private void BuildStairs(GameObject parent, Shape s)
        {
            float run = s.StairsEnd - s.StairsStart, slope = Mathf.Atan2(s.Height, run) * Mathf.Rad2Deg, length = Mathf.Sqrt(run * run + s.Height * s.Height);
            float left = -s.HalfX + WallGap, right = s.StairsX, width = right - left, x = (left + right) / 2f;
            int count = Mathf.RoundToInt(s.Height / 0.178f);
            float rise = s.Height / count, going = run / count;
            var treads = new List<Block>();
            var noses = new List<Block>();
            for (int i = 0; i < count; i++)
            {
                float y = rise * (i + 1), z = s.StairsStart + going * (i + 0.5f);
                treads.Add(new Block(new Vector3(width - 0.06f, 0.035f, going + 0.03f), new Vector3(x, y - 0.0175f, z)));
                noses.Add(new Block(new Vector3(width - 0.06f, 0.012f, 0.035f), new Vector3(x, y + 0.001f, z - going / 2f + 0.004f)));
            }
            Part(parent, "Marches", Blocks(s.Name + "_Marches", 0.004f, treads.ToArray()), Vector3.zero, s.Tread);
            Part(parent, "Nez", Blocks(s.Name + "_Nez", 0.002f, noses.ToArray()), Vector3.zero, _art.Lit("Marquage_Jaune", new Color32(244, 194, 48, 255), 0.35f));

            // Limons, mains courantes et montants suivent la pente
            GameObject ramp = Group(parent, "Pente", new Vector3(x, 0f, s.StairsStart));
            ramp.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
            var strings = new List<Block>();
            foreach (float side in new[] { -1f, 1f }) strings.Add(new Block(new Vector3(0.03f, 0.26f, length), new Vector3(side * (width / 2f - 0.015f), 0f, length / 2f)));
            Part(ramp, "Limons", Blocks(s.Name + "_Limons", 0.003f, strings.ToArray()), Vector3.zero, s.Steel);
            GameObject walk = Group(ramp, "Rampe");
            Collider(walk, new Vector3(width, 0.1f, length), new Vector3(0f, -0.05f + rise * 0.42f * Mathf.Cos(slope * Mathf.Deg2Rad), length / 2f));
            Surface(walk, SoundId.PasDur);

            float railHeight = GuardHeight * Mathf.Cos(slope * Mathf.Deg2Rad);
            var rails = new List<Block>();
            foreach (float side in new[] { -1f, 1f })
                foreach (float share in side > 0f && s.Glass == null ? new[] { 1f, 0.68f, 0.38f } : new[] { 1f })
                    rails.Add(new Block(new Vector3(Bar, Bar, length + 0.1f), new Vector3(side * (width / 2f - 0.02f), railHeight * share, length / 2f)));
            Part(ramp, "Mains_Courantes", Blocks(s.Name + "_Mains_Courantes", 0.012f, rails.ToArray()), Vector3.zero, s.Rail);
            if (s.Glass != null) Shadowless(Part(ramp, "Verre", Blocks(s.Name + "_Escalier_Verre", 0f, new Block(new Vector3(0.012f, railHeight - 0.2f, length - 0.1f), new Vector3(width / 2f - 0.02f, railHeight / 2f + 0.05f, length / 2f))), Vector3.zero, s.Glass));
            Collider(Group(ramp, "Cote"), new Vector3(0.05f, railHeight, length), new Vector3(width / 2f, railHeight / 2f, length / 2f));
            var posts = new List<Block>();
            for (int i = 0; i <= 4; i++)
            {
                float t = i / 4f, z = Mathf.Lerp(s.StairsStart + 0.12f, s.StairsEnd - 0.08f, t), y = (z - s.StairsStart) / run * s.Height;
                foreach (float at in new[] { left + 0.02f, right - 0.02f }) posts.Add(new Block(new Vector3(0.036f, GuardHeight, 0.036f), new Vector3(at, y + GuardHeight / 2f, z)));
            }
            Part(parent, "Montants", Blocks(s.Name + "_Escalier_Montants", 0.004f, posts.ToArray()), Vector3.zero, s.Rail);
            // Sous la volée, on se cognerait : une grille ferme le passage
            float shut = Mathf.Min(s.StairsEnd, s.StairsStart + run * 0.62f);
            var mesh = new List<Block>();
            for (float z = s.StairsStart + 0.5f; z < shut; z += 0.12f)
            {
                float tall = (z - s.StairsStart) / run * s.Height - 0.16f;
                mesh.Add(new Block(new Vector3(0.012f, tall, 0.012f), new Vector3(right - 0.02f, tall / 2f, z)));
            }
            Part(parent, "Grille", Blocks(s.Name + "_Escalier_Grille", 0f, mesh.ToArray()), Vector3.zero, s.Steel);
            // Il commence là où les marches passent au-dessus de lui, sinon il fait un ressaut sur la montée.
            float from = s.StairsStart + 1.05f * run / s.Height, to = shut + 0.25f;
            Collider(Group(parent, "Dessous"), new Vector3(width, 1f, to - from), new Vector3(x, 0.5f, (from + to) / 2f));
        }

        private void BuildGuards(GameObject parent, Shape s)
        {
            float z = s.Edge + 0.04f, x = s.StairsX + 0.04f;
            Guard(parent, s, "Bord", new Vector3(s.StairsX, s.Height, z), new Vector3(s.RoomX, s.Height, z));
            Guard(parent, s, "Chambre", new Vector3(s.RoomX + 0.04f, s.Height, -s.HalfZ), new Vector3(s.RoomX + 0.04f, s.Height, s.Edge));
            Guard(parent, s, "Tremie", new Vector3(x, s.Height, s.Edge), new Vector3(x, s.Height, s.StairsEnd));
        }

        private void Guard(GameObject parent, Shape s, string name, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            GameObject guard = Group(parent, name, from);
            guard.transform.localRotation = Quaternion.LookRotation(along);
            int spans = Mathf.Max(1, Mathf.RoundToInt(length / 1.25f));
            var bars = new List<Block> { new Block(new Vector3(Bar, Bar, length), new Vector3(0f, GuardHeight, length / 2f)) };
            for (int i = 0; i <= spans; i++) bars.Add(new Block(new Vector3(0.04f, GuardHeight, 0.04f), new Vector3(0f, GuardHeight / 2f, Mathf.Clamp(length * i / spans, 0.02f, length - 0.02f))));
            if (s.Glass == null) foreach (float y in new[] { 0.37f, 0.7f }) bars.Add(new Block(new Vector3(0.026f, 0.026f, length), new Vector3(0f, y, length / 2f)));
            bars.Add(new Block(new Vector3(0.008f, 0.12f, length), new Vector3(0f, 0.06f, length / 2f)));
            Part(guard, "Barres", Blocks($"{s.Name}_Garde_{name}", 0.006f, bars.ToArray()), Vector3.zero, s.Rail);
            if (s.Glass != null)
                Shadowless(Part(guard, "Verre", Blocks($"{s.Name}_Garde_{name}_Verre", 0f, Enumerable.Range(0, spans).Select(i => new Block(new Vector3(0.012f, GuardHeight - 0.24f, length / spans - 0.08f), new Vector3(0f, GuardHeight / 2f + 0.03f, length * (i + 0.5f) / spans))).ToArray()), Vector3.zero, s.Glass));
            Collider(guard, new Vector3(0.06f, GuardHeight, length), new Vector3(0f, GuardHeight / 2f, length / 2f));
        }

        private static void Shadowless(GameObject part) => part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
