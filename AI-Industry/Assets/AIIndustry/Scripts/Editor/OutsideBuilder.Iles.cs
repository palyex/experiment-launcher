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
            Palm(garden, new Vector3(5.7f, Ground, back + (plan.Style == FacadeStyle.LargeVilla ? 13.4f : 9.6f)), 3, seed + 130f, 1.1f);
            float pool = back + TerraceDepth(plan) + 0.4f; // les marches donnent sur la terrasse
            if (plan.Style == FacadeStyle.SmallVilla) BuildPool(garden, "piscine-1", new Vector3(3.5f, Ground, pool + 2f), new Vector2(3.2f, 4f));
            if (plan.Style == FacadeStyle.LargeVilla) BuildPool(garden, "piscine-2", new Vector3(3.6f, Ground, pool + 3.4f), new Vector2(3.6f, 6.8f));
            if (plan.Style == FacadeStyle.LagoonPalace) BuildPool(garden, "piscine-3", new Vector3(3.7f, Ground, pool + 3f), new Vector2(3.8f, 6f));
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 3; i++) HideFarAway(Model(i == 1 ? "bananier-2" : "hibiscus", garden, new Vector3(side * 5.9f, Ground, back + 1.6f + i * 2.1f), i * 60f + seed, 0.9f), 0.01f);
        }

        /// <summary>Rend praticable un balcon dessiné avec le toit : sol, garde-corps, lumière du soir et abri de la pluie dessous.</summary>
        private void BuildBalcony(GameObject house, BuildingPlan plan, Balcony balcony, float back)
        {
            GameObject target = Group(house, "Balcon_" + Mathf.RoundToInt(balcony.Floor), new Vector3(0f, balcony.Floor, back));
            Collider(target, new Vector3(balcony.Width, 0.24f, balcony.Depth), new Vector3(0f, -0.12f, balcony.Depth / 2f));
            Surface(target, SoundId.PasBois);
            Collider(target, new Vector3(balcony.Width, 1.05f, 0.08f), new Vector3(0f, 0.525f, balcony.Depth - 0.08f));
            foreach (float side in new[] { 1f, -1f }) Collider(target, new Vector3(0.08f, 1.05f, balcony.Depth), new Vector3(side * (balcony.Width / 2f - 0.06f), 0.525f, balcony.Depth / 2f));
            if (plan.IsSnowy) // les chaises longues, ou le bain nordique du grand chalet
            {
                bool isTub = plan.Style == FacadeStyle.LargeChalet;
                Collider(target, isTub ? new Vector3(1.8f, 0.86f, 1.8f) : new Vector3(1.8f, 0.6f, 1.2f), new Vector3(isTub ? -2.9f : -2.65f, isTub ? 0.43f : 0.3f, isTub ? 1.25f : 1.05f));
            }
            _nightLights.Add(PointLight(target, "Lumiere", new Vector3(0f, 2.3f, balcony.Depth * 0.5f), new Color(1f, 0.74f, 0.44f), 4f, 7f, false));
            Shelter(plan, new Vector3(-balcony.Width / 2f, balcony.Floor < plan.Storey + 0.1f ? -1f : plan.Storey, back), new Vector3(balcony.Width / 2f, balcony.Floor - 0.3f, back + balcony.Depth));
        }

        /// <summary>Piscine hors sol, bordée de pierre : on y entre par ses marches et l'on patauge.</summary>
        private void BuildPool(GameObject garden, string model, Vector3 middle, Vector2 size)
        {
            GameObject pool = Group(garden, "Piscine", middle);
            Model(model, pool, Vector3.zero);
            const float rim = 0.3f, top = 0.38f;
            Collider(pool, new Vector3(size.x, 0.1f, size.y), new Vector3(0f, -0.03f, 0f));
            foreach (float side in new[] { 1f, -1f })
            {
                Collider(pool, new Vector3(rim, top, size.y), new Vector3(side * (size.x - rim) / 2f, top / 2f, 0f));
                Collider(pool, new Vector3(size.x, top, rim), new Vector3(0f, top / 2f, side * (size.y - rim) / 2f));
                Collider(pool, new Vector3(1.4f, 0.19f, 0.34f), new Vector3(0f, 0.095f, -size.y / 2f - (side > 0f ? 0.17f : -rim - 0.17f))); // une marche dehors, une dans l'eau
            }
            Surface(pool, SoundId.PasDur);
            _nightLights.Add(PointLight(pool, "Lumiere", new Vector3(0f, 0.7f, 0f), new Color(0.36f, 0.86f, 0.92f), 5f, size.y, false));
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
            if (plan.Style != FacadeStyle.SmallVilla && plan.Style != FacadeStyle.LargeVilla) return;
            // Les poteaux du balcon et du grand toit
            float half = plan.Balconies[0].Width / 2f - 0.2f, edge = plan.Balconies[0].Depth - 0.2f;
            foreach (float side in new[] { 1f, -1f }) Collider(terrace, new Vector3(0.24f, 6f, 0.24f), new Vector3(side * half, 3f, edge));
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
