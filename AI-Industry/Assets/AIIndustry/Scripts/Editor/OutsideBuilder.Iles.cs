using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Autour des villas : jardin tropical devant, terrasse et sentier vers le ponton derrière.</summary>
    internal sealed partial class OutsideBuilder
    {
        /// <summary>Où attend le bateau, au bout du ponton, dans le repère du local. Null loin de la mer.</summary>
        public static Transform BuildMooring(GameObject space, BuildingPlan plan) =>
            plan.IsTropical ? Group(space, "Place_Bateau", IslandsPlan.Mooring + new Vector3(0f, 0f, -BuildingPlan.FrontWall - plan.HalfZ)).transform : null;

        private void BuildTropicalGarden(GameObject garden, BuildingPlan plan)
        {
            float left = YardLeft(plan), right = YardRight(plan), seed = plan.HalfX * 37f, back = BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall;
            MailBox(garden, new Vector3(left - 0.32f, Ground, PlotFront + 0.35f));
            GardenTorch(garden, new Vector3(Mathf.Min(right + 0.35f, 6.5f), Ground, PlotFront + 0.5f));
            float room = left - 0.7f + 6.6f;
            if (room > 1f)
            {
                for (float x = -6.3f; x < left - 0.9f; x += 1.15f) HideFarAway(Model("hibiscus", garden, new Vector3(x, Ground, PlotFront + 0.6f), x * 77f + seed, 0.72f), 0.01f);
                Palm(garden, new Vector3(-5.6f, Ground, -5.6f), 1, seed, 0.9f);
            }
            if (left > -3.6f) HideFarAway(Model("bananier-1", garden, new Vector3(-3.9f, Ground, -4.2f), seed * 2f, 0.9f), 0.01f);

            BuildTerrace(Group(garden, "Terrasse", new Vector3(0f, 0f, back)), plan);
            // Pas de pierre jusqu'au ponton
            float from = back + TerraceDepth(plan) + 0.6f;
            for (float z = from; z < IslandsPlan.PierFrom - 0.6f; z += 0.92f)
            {
                float x = Mathf.Sin(z * 0.62f + seed) * 0.35f * Mathf.InverseLerp(IslandsPlan.PierFrom, from, z), y = Mathf.Lerp(Ground, IslandsPlan.Deck, Mathf.Pow(Mathf.InverseLerp(IslandsPlan.PierFrom - 9f, IslandsPlan.PierFrom, z), 1.6f));
                GameObject stone = Part(garden, "Pas", Lathe("Pas_Corail", 18, new Vector2(0f, 0.03f), new Vector2(0.42f, 0.025f), new Vector2(0.46f, 0f), new Vector2(0.44f, -0.12f)), new Vector3(x, y, z), Textured("Corail", new Color32(244, 236, 222, 255), 0.15f, 0.35f, "Trottoir_Corail"));
                stone.transform.localRotation = Quaternion.Euler(0f, z * 57f, 0f);
                stone.transform.localScale = new Vector3(1f, 1f, 0.78f);
            }
            for (int i = 0; i < 4; i++) GardenTorch(garden, new Vector3(i % 2 == 0 ? 1.3f : -1.3f, Ground, from + 1.4f + i * (IslandsPlan.PierFrom - 8f - from) / 4f));
            Palm(garden, new Vector3(-5.6f, Ground, back + 7.4f), 2, seed + 40f, 1f);
            Palm(garden, new Vector3(5.7f, Ground, back + 9.6f), 3, seed + 130f, 1.1f);
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 3; i++) HideFarAway(Model(i == 1 ? "bananier-2" : "hibiscus", garden, new Vector3(side * 5.9f, Ground, back + 1.6f + i * 2.1f), i * 60f + seed, 0.9f), 0.01f);
        }

        private static float TerraceDepth(BuildingPlan plan) => plan.Style == FacadeStyle.LargeVilla ? 5.2f : plan.Style == FacadeStyle.SmallVilla ? 3.2f : 2.6f;

        /// <summary>Terrasse de bois de plain-pied, entre la maison et la plage. L'axe Z s'éloigne de la maison.</summary>
        private void BuildTerrace(GameObject terrace, BuildingPlan plan)
        {
            float depth = TerraceDepth(plan), width = plan.HalfX * 2f + 0.4f;
            Material wood = _products.Material("BoisPonton");
            var boards = new System.Collections.Generic.List<Block>();
            for (float z = 0.08f; z < depth; z += 0.16f) boards.Add(new Block(new Vector3(width, 0.04f, 0.148f), new Vector3(0f, -0.022f, z)));
            GameObject deck = Part(terrace, "Lames", Blocks(plan.FileName + "_Terrasse", 0.003f, boards.ToArray()), Vector3.zero, wood);
            Collider(deck, new Vector3(width, 0.3f, depth), new Vector3(0f, -0.152f, depth / 2f));
            Surface(deck, SoundId.PasBois);

            float sea = plan.Bay is Opening bay ? bay.Center : 0f, away = sea > 0f ? -1f : 1f; // le mobilier laisse le passage libre
            Transform beds = Model("parasol-1", terrace, new Vector3(away * (plan.HalfX - 1.5f), 0f, depth + 1.7f), 180f);
            foreach (float side in new[] { 1f, -1f }) Collider(beds.gameObject, new Vector3(0.66f, 0.4f, 1.9f), new Vector3(side * 0.95f, 0.2f, 0.15f));
            Transform table = _products.Place("deco-table-repas", terrace).transform;
            table.SetLocalPositionAndRotation(new Vector3(away * (plan.HalfX - 1.4f), 0f, Mathf.Min(1.6f, depth / 2f)), Quaternion.Euler(0f, 35f, 0f));
            Collider(table.gameObject, new Vector3(0.84f, 0.76f, 0.84f), new Vector3(0f, 0.38f, 0f));
            _nightLights.Add(PointLight(terrace, "Lumiere", new Vector3(0f, 2.4f, depth * 0.55f), new Color(1f, 0.74f, 0.44f), 5f, 9f, false));
            if (plan.Style == FacadeStyle.SmallVilla || plan.Style == FacadeStyle.LargeVilla)
            {
                float middle = BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall;
                Shelter(plan, new Vector3(-plan.HalfX, -1f, middle), new Vector3(plan.HalfX, 2.8f, middle + depth));
                foreach (float x in plan.Style == FacadeStyle.SmallVilla ? new[] { -3.4f, 3.4f } : new[] { -3.4f, 0f, 3.4f })
                    Collider(terrace, new Vector3(0.22f, 3f, 0.22f), new Vector3(x, 1.5f, depth - 0.35f));
            }
        }

        private void GardenTorch(GameObject parent, Vector3 foot)
        {
            Transform torch = Model("torche", parent, foot);
            Collider(torch.gameObject, new Vector3(0.16f, 2.2f, 0.16f), new Vector3(0f, 1.1f, 0f));
            Fragile(torch.gameObject, 3f, 0.08f, 18f);
            _nightLights.Add(PointLight(torch.gameObject, "Lumiere", new Vector3(0f, 2.3f, 0f), new Color(1f, 0.66f, 0.32f), 4f, 8f, false));
        }

        private void Palm(GameObject parent, Vector3 foot, int kind, float yaw, float scale)
        {
            Transform palm = Model("palmier-" + kind, parent, foot, yaw, scale);
            Collider(palm.gameObject, new Vector3(0.44f, 3f, 0.44f), new Vector3(0.15f, 1.4f, 0f));
        }
    }
}
