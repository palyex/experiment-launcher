using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Ce que partagent les logements de montagne : bois clair, poutres, cheminée, tapis et souvenirs de glisse. Pas de climatiseur : le froid suffit.</summary>
    internal abstract class MountainInteriorBuilder : InteriorBuilder
    {
        protected MountainInteriorBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside, BuildingPlan plan) : base(art, products, hardware, outside, plan) { }

        protected Material Planks(string name, Color32 tint) => _art.Lit(name, tint, 0.16f, 0f, "Ext_Planches", "Ext_Planches_Normales", 0.7f, 0.55f);
        protected Material Honey => Planks("Mur_Chalet", new Color32(236, 186, 132, 255));
        protected Material Parquet => _art.Lit("Sol_Chalet", new Color32(196, 146, 100, 255), 0.42f, texture: "Bois", tiling: 0.6f);
        protected Material Timber => _products.Material("BoisVieux");
        protected Material Stone => _products.Material("PierreGrise");

        /// <summary>Solives apparentes sous le plafond et panne faîtière.</summary>
        protected void BuildBeams(GameObject parent, string name, float y, float pitch, float depth)
        {
            var beams = new List<Block>();
            int count = Mathf.FloorToInt((HalfX * 2f - 0.4f) / pitch);
            for (int i = 0; i <= count; i++) beams.Add(new Block(new Vector3(0.12f, depth, HalfZ * 2f), new Vector3((i - count / 2f) * pitch, y - depth / 2f, 0f)));
            beams.Add(new Block(new Vector3(HalfX * 2f, depth * 0.8f, 0.16f), new Vector3(0f, y - depth * 1.35f, 0.2f)));
            Part(parent, "Poutres", Blocks(name + "_Poutres", 0.008f, beams.ToArray()), Vector3.zero, Timber);
        }

        /// <summary>Cheminée de pierre adossée à un mur (+Z local), feu allumé.</summary>
        protected void BuildFireplace(GameObject hearth, string name, float height)
        {
            const float width = 1.5f, depth = 0.5f, mouth = 0.86f, opening = 0.72f;
            float front = -depth / 2f, side = (width - mouth) / 2f, upper = height - 1.12f;
            Part(hearth, "Pierre", Blocks(name + "_Pierre", 0.018f,
                new Block(new Vector3(side, opening + 0.22f, depth), new Vector3(-(mouth + side) / 2f, (opening + 0.22f) / 2f, front)), new Block(new Vector3(side, opening + 0.22f, depth), new Vector3((mouth + side) / 2f, (opening + 0.22f) / 2f, front)),
                new Block(new Vector3(width, 0.2f, depth), new Vector3(0f, opening + 0.32f, front)), new Block(new Vector3(width * 0.72f, upper, depth * 0.72f), new Vector3(0f, 1.12f + upper / 2f, -depth * 0.36f)),
                new Block(new Vector3(width + 0.3f, 0.1f, depth + 0.42f), new Vector3(0f, 0.05f, front - 0.2f))), Vector3.zero, Stone);
            Box(hearth, "Linteau", new Vector3(width + 0.24f, 0.12f, depth + 0.12f), new Vector3(0f, 1.08f, front - 0.02f), Timber, 0.012f);
            Box(hearth, "Foyer", new Vector3(mouth, opening + 0.12f, 0.03f), new Vector3(0f, opening / 2f + 0.1f, -0.03f), _art.Lit("Suie", new Color32(26, 22, 20, 255), 0.05f), 0f);
            Material bark = _products.Material("Ecorce");
            CablePart(hearth, name + "_Buche_1", 0.055f, bark, new Vector3(-0.3f, 0.17f, -0.2f), new Vector3(0f, 0.175f, -0.23f), new Vector3(0.3f, 0.17f, -0.24f));
            CablePart(hearth, name + "_Buche_2", 0.05f, bark, new Vector3(-0.27f, 0.17f, -0.36f), new Vector3(0f, 0.17f, -0.33f), new Vector3(0.28f, 0.175f, -0.34f));
            CablePart(hearth, name + "_Buche_3", 0.045f, bark, new Vector3(-0.2f, 0.26f, -0.32f), new Vector3(0.02f, 0.27f, -0.28f), new Vector3(0.22f, 0.26f, -0.22f));
            Box(hearth, "Braises", new Vector3(0.56f, 0.03f, 0.26f), new Vector3(0f, 0.115f, -0.28f), _art.Emissive("Braises", new Color32(255, 84, 20, 255), 2.6f), 0.01f);
            Material fire = _art.Fire("Flammes", 2.4f);
            Mesh flame = Picture("Flamme", 0.66f, 0.62f);
            for (int i = 0; i < 3; i++)
            {
                GameObject part = Part(hearth, "Flamme_" + (i + 1), flame, new Vector3((i - 1) * 0.05f, 0.45f, -0.28f), fire);
                part.transform.localRotation = Quaternion.Euler(0f, (i - 1) * 42f, 0f);
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            PointLight(hearth, "Lueur", new Vector3(0f, 0.55f, -0.75f), new Color(1f, 0.52f, 0.2f), 3.6f, 5.5f, false).gameObject.AddComponent<FireLight>();
            Collider(hearth, new Vector3(width, 1.2f, depth), new Vector3(0f, 0.6f, front));
            // Sur le linteau
            Mesh candle = Lathe("Bougie", 20, new Vector2(0f, 0.12f), new Vector2(0.026f, 0.12f), new Vector2(0.028f, 0f));
            Part(hearth, "Bougie_1", candle, new Vector3(-0.62f, 1.14f, front - 0.08f), _white);
            Part(hearth, "Bougie_2", candle, new Vector3(-0.52f, 1.14f, front - 0.02f), _white).transform.localScale = new Vector3(1f, 0.65f, 1f);
        }

        /// <summary>Peau de mouton ou tapis de laine, sans collision.</summary>
        protected void BuildRug(GameObject parent, string name, Vector3 center, Vector2 size, Color32 color)
        {
            Box(parent, name, new Vector3(size.x, 0.014f, size.y), center + Vector3.up * 0.007f, _art.Lit(name, color, 0.03f, normalMap: "Tissu_Normales", normalScale: 1f, tiling: 5f), 0.006f);
            Box(parent, name + "_Bande", new Vector3(size.x - 0.24f, 0.003f, size.y - 0.24f), center + Vector3.up * 0.0155f, _art.Lit(name + "_Bande", new Color32((byte)(color.r * 0.72f), (byte)(color.g * 0.66f), (byte)(color.b * 0.66f), 255), 0.03f), 0f);
        }

        /// <summary>Paire de skis et bâtons croisés au mur (+Z local).</summary>
        protected void BuildSkis(GameObject wall)
        {
            Material red = _products.Material("Corail"), steel = _metal;
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject ski = Group(wall, side < 0f ? "Ski_Gauche" : "Ski_Droit", new Vector3(0f, 0f, -0.03f - (side > 0f ? 0.022f : 0f)));
                ski.transform.localRotation = Quaternion.Euler(0f, 0f, side * 16f);
                Part(ski, "Planche", Blocks("Ski_Planche", 0.006f, new Block(new Vector3(0.085f, 1.5f, 0.016f), Vector3.zero), new Block(new Vector3(0.078f, 0.12f, 0.016f), new Vector3(0f, 0.79f, -0.014f)), new Block(new Vector3(0.068f, 0.09f, 0.016f), new Vector3(0f, 0.87f, -0.04f))), Vector3.zero, red);
                Part(ski, "Fixation", Blocks("Ski_Fixation", 0.004f, new Block(new Vector3(0.07f, 0.09f, 0.04f), new Vector3(0f, -0.16f, -0.025f)), new Block(new Vector3(0.07f, 0.11f, 0.05f), new Vector3(0f, 0.1f, -0.028f))), Vector3.zero, _black);
                GameObject pole = Group(wall, side < 0f ? "Baton_Gauche" : "Baton_Droit", new Vector3(side * 0.5f, -0.1f, -0.03f));
                CablePart(pole, "Baton_Ski", 0.008f, steel, new Vector3(0f, -0.6f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0.5f, 0f));
                CablePart(pole, "Baton_Poignee", 0.015f, _black, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.56f, 0f), new Vector3(0f, 0.63f, 0f));
            }
        }

        /// <summary>Bûches empilées dans un casier.</summary>
        protected void BuildLogs(GameObject rack)
        {
            Part(rack, "Casier", Blocks("Casier_Bois", 0.004f, new Block(new Vector3(0.8f, 0.03f, 0.34f), new Vector3(0f, 0.05f, 0f)), new Block(new Vector3(0.03f, 0.72f, 0.34f), new Vector3(-0.385f, 0.4f, 0f)), new Block(new Vector3(0.03f, 0.72f, 0.34f), new Vector3(0.385f, 0.4f, 0f)), new Block(new Vector3(0.8f, 0.03f, 0.34f), new Vector3(0f, 0.75f, 0f))), Vector3.zero, _black);
            Mesh log = Lathe("Buche_Ecorce", 14, new Vector2(0.056f, 0.16f), new Vector2(0.058f, 0f), new Vector2(0.056f, -0.16f)), cut = Lathe("Buche_Coupe", 14, new Vector2(0f, 0.158f), new Vector2(0.055f, 0.158f), new Vector2(0.055f, -0.158f), new Vector2(0f, -0.158f));
            Material bark = _products.Material("Ecorce"), wood = _products.Material("BoisMiel");
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 6 - row % 2; i++)
                {
                    var place = new Vector3(-0.3f + i * 0.12f + row % 2 * 0.06f, 0.125f + row * 0.105f, 0f);
                    foreach ((string name, Mesh mesh, Material material) in new[] { ("Buche", log, bark), ("Coupe", cut, wood) }) Part(rack, name, mesh, place, material).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            Collider(rack, new Vector3(0.82f, 0.78f, 0.36f), new Vector3(0f, 0.39f, 0f));
        }

        /// <summary>Suspensions de bois et de métal, toutes sur le même interrupteur.</summary>
        protected void BuildPendants(GameObject room, GameObject corner, float intensity, float range, float ceiling, params Vector3[] places)
        {
            Mesh shade = Lathe("Suspension_Chalet", 40, new Vector2(0.03f, 0.2f), new Vector2(0.05f, 0.19f), new Vector2(0.17f, 0.03f), new Vector2(0.18f, 0f), new Vector2(0.165f, 0.005f), new Vector2(0.045f, 0.175f), new Vector2(0.03f, 0.18f));
            Mesh bulb = Lathe("Ampoule_Chalet", 24, new Vector2(0f, 0.12f), new Vector2(0.024f, 0.11f), new Vector2(0.045f, 0.06f), new Vector2(0.038f, 0.02f), new Vector2(0f, 0.005f));
            Material off = _art.Lit("Ampoule_Eteinte", new Color32(236, 226, 206, 255), 0.5f);
            var lights = new List<Light>();
            var bulbs = new List<GameObject>();
            for (int i = 0; i < places.Length; i++)
            {
                GameObject lamp = Group(room, "Suspension_" + (i + 1), places[i]);
                Part(lamp, "Abat_Jour", shade, Vector3.zero, _art.Lit("Suspension_Noire", new Color32(38, 40, 44, 255), 0.4f, 0.3f));
                Box(lamp, "Cable", new Vector3(0.008f, ceiling - places[i].y - 0.18f, 0.008f), new Vector3(0f, (ceiling - places[i].y + 0.18f) / 2f, 0f), _black, 0f);
                GameObject glass = Part(lamp, "Ampoule", bulb, Vector3.zero, off);
                glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                bulbs.Add(glass);
                lights.Add(PointLight(lamp, "Lumiere", new Vector3(0f, -0.1f, 0f), new Color(1f, 0.82f, 0.6f), intensity, range, i < 2));
            }
            DeviceView device = LightSwitch(corner, lights.ToArray());
            foreach (GameObject glass in bulbs) Glow(glass, device, "Ampoule_Allumee", new Color32(255, 214, 150, 255), 3.4f, off);
        }

        /// <summary>Un meuble que l'on contourne ; dos vers +Z avant rotation.</summary>
        private void Furniture(string id, GameObject parent, Vector3 position, float yaw, Vector3 size)
        {
            GameObject item = _products.Place(id, parent).gameObject;
            item.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Collider(item, size, new Vector3(0f, size.y / 2f, 0f));
        }

        protected void Sofa(GameObject room, Vector3 position, float yaw) => Furniture("deco-banquette", room, position, yaw, new Vector3(1.76f, 0.85f, 0.86f));
        protected void Armchair(GameObject room, Vector3 position, float yaw) => Furniture("deco-fauteuil", room, position, yaw, new Vector3(0.9f, 0.9f, 0.8f));
        protected void TrunkTable(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-table-tronc", room, position, yaw, new Vector3(0.68f, 0.42f, 0.68f));
        protected void Dresser(GameObject room, Vector3 position, float yaw) => Furniture("deco-vaisselier", room, position, yaw, new Vector3(1.3f, 2f, 0.46f));

        /// <summary>Pendule à coucou, contre un mur (+Z local).</summary>
        protected void CuckooClock(GameObject room, Vector3 position, float yaw) =>
            _products.Place("deco-coucou", room).transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
    }
}
