using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Ce que partagent les logements des îles : murs clairs, bois blond, plafond de bambou et une baie toujours ouverte sur la terrasse. Il y fait chaud : ventilateur et climatiseurs.</summary>
    internal abstract class IslandsInteriorBuilder : InteriorBuilder
    {
        private readonly BuildingPlan _villa;

        protected IslandsInteriorBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside, BuildingPlan plan) : base(art, products, hardware, outside, plan) => _villa = plan;

        protected Material GuardGlass => _art.Transparent("Garde_Corps_Verre", new Color(0.62f, 0.82f, 1f, 0.14f), 0.95f, true);
        protected Material Teak => _products.Material("BoisIroko");
        protected Material Sand => _art.Lit("Sol_Villa", new Color32(232, 204, 166, 255), 0.4f, texture: "Bois", tiling: 0.6f);
        protected Material Plaster(string name, Color32 tint) => _art.Lit(name, tint, 0.1f, normalMap: "Enduit_Normales", normalScale: 0.3f, tiling: 1.2f);
        protected Material Bamboo => _art.Lit("Plafond_Bambou", new Color32(236, 214, 172, 255), 0.2f, 0f, "Ext_Bambou", "Ext_Bambou_Normales", 0.8f, 0.8f);

        /// <summary>La baie du rez-de-chaussée, sur la terrasse.</summary>
        protected void BuildBay(GameObject parent, string name) => BuildBay(parent, name, _villa.Bay.Value, EnergyCatalog.BayId, "la baie vitrée");

        /// <summary>Baie vitrée que l'on ouvre et que l'on ferme : ses deux vantaux coulissent dehors, le long de la façade. Ouverte au départ.</summary>
        protected void BuildBay(GameObject parent, string name, Opening bay, string id, string label)
        {
            float height = bay.Top - bay.Bottom, away = bay.Center > 0f ? -1f : 1f, leaf = bay.Width / 2f + 0.04f;
            GameObject frame = Group(parent, "Baie" + (bay.Bottom > 0.5f ? "_" + id : ""), new Vector3(bay.Center, bay.Bottom, HalfZ + Wall / 2f));
            Part(frame, "Cadre", Blocks(name + "_Baie_Cadre", 0.006f,
                new Block(new Vector3(0.09f, height, Wall + 0.12f), new Vector3(bay.Width / 2f - 0.045f, height / 2f, 0f)), new Block(new Vector3(0.09f, height, Wall + 0.12f), new Vector3(0.045f - bay.Width / 2f, height / 2f, 0f)),
                new Block(new Vector3(bay.Width, 0.1f, Wall + 0.12f), new Vector3(0f, height - 0.05f, 0f)), new Block(new Vector3(bay.Width, 0.02f, Wall + 0.1f), new Vector3(0f, 0.005f, 0f)),
                new Block(new Vector3(bay.Width * 1.5f + 0.1f, 0.07f, 0.15f), new Vector3(away * bay.Width / 4f, height + 0.01f, Wall / 2f + 0.128f))), Vector3.zero, Teak); // le rail, qui déborde du côté où l'on range
            DeviceView device = Device(frame, id, label, null, true, true).Set("turnOnText", "Ouvrir").Set("turnOffText", "Fermer").Set("onSound", SoundId.BaieOuvre).Set("offSound", SoundId.BaieFerme);
            Material glass = _art.Transparent("Vitre", new Color(0.8f, 0.9f, 0.95f, 0.06f), 0.95f, true);
            var leaves = new Transform[2];
            Vector3[] closed = new Vector3[2], open = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                // Le premier vantail couvre la moitié la plus proche du rangement.
                float z = Wall / 2f + 0.1f + i * 0.055f, side = i == 0 ? 1f : -1f;
                closed[i] = new Vector3(away * side * (bay.Width / 2f - leaf / 2f + 0.02f), 0f, z);
                open[i] = new Vector3(away * (bay.Width / 2f + leaf / 2f - 0.02f), 0f, z);
                GameObject panel = Group(frame, "Vantail_" + (i + 1), open[i]);
                Part(panel, "Cadre", Blocks(name + "_Vantail", 0.004f,
                    new Block(new Vector3(0.06f, height - 0.04f, 0.04f), new Vector3(leaf / 2f - 0.03f, height / 2f, 0f)), new Block(new Vector3(0.06f, height - 0.04f, 0.04f), new Vector3(0.03f - leaf / 2f, height / 2f, 0f)),
                    new Block(new Vector3(leaf, 0.07f, 0.04f), new Vector3(0f, height - 0.055f, 0f)), new Block(new Vector3(leaf, 0.12f, 0.04f), new Vector3(0f, 0.08f, 0f))), Vector3.zero, Teak);
                Box(panel, "Vitre", new Vector3(leaf - 0.1f, height - 0.2f, 0.01f), new Vector3(0f, height / 2f + 0.02f, 0f), glass, 0f).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Box(panel, "Poignee", new Vector3(0.022f, 0.34f, 0.075f), new Vector3(-side * away * (leaf / 2f - 0.03f), 1.05f, 0f), _black, 0.006f);
                Collider(panel, new Vector3(leaf, height - 0.04f, 0.05f), new Vector3(0f, height / 2f, 0f));
                leaves[i] = panel.transform;
            }
            frame.AddComponent<SlidingDeviceVisual>().Set("device", device).Set("leaves", leaves.Cast<Object>().ToArray()).Set("closedAt", closed).Set("openAt", open);
            // Rideaux de lin
            Material linen = _art.Lit("Rideau_Lin", new Color32(248, 242, 228, 255), 0.04f, normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f, doubleSided: true);
            foreach (float side in new[] { 1f, -1f })
            {
                var folds = new List<Block>();
                for (int i = 0; i < 6; i++) folds.Add(new Block(new Vector3(0.05f, height + 0.04f, 0.035f), new Vector3(side * (bay.Width / 2f - 0.02f + i * 0.047f), (height + 0.04f) / 2f + 0.03f, -Wall / 2f - 0.075f - (i % 2) * 0.026f)));
                Part(frame, "Rideau", Blocks(name + (side > 0f ? "_Rideau_Est" : "_Rideau_Ouest"), 0.016f, folds.ToArray()), Vector3.zero, linen);
            }
            CablePart(frame, name + "_Tringle", 0.014f, Teak, new Vector3(-bay.Width / 2f - 0.36f, height + 0.1f, -Wall / 2f - 0.09f), new Vector3(0f, height + 0.1f, -Wall / 2f - 0.09f), new Vector3(bay.Width / 2f + 0.36f, height + 0.1f, -Wall / 2f - 0.09f));
        }

        /// <summary>Solives de bois rond sous le plafond de bambou.</summary>
        protected void BuildJoists(GameObject parent, string name, float y, float pitch)
        {
            var joists = new List<Block>();
            int count = Mathf.FloorToInt((HalfZ * 2f - 0.5f) / pitch);
            for (int i = 0; i <= count; i++) joists.Add(new Block(new Vector3(HalfX * 2f, 0.12f, 0.12f), new Vector3(0f, y - 0.06f, (i - count / 2f) * pitch)));
            joists.Add(new Block(new Vector3(0.16f, 0.16f, HalfZ * 2f), new Vector3(0f, y - 0.18f, 0f)));
            Part(parent, "Solives", Blocks(name + "_Solives", 0.045f, joists.ToArray()), Vector3.zero, Teak);
        }

        /// <summary>Grand aquarium contre un mur, où nagent huit poissons. Deux mètres quarante de large.</summary>
        protected void Aquarium(GameObject room, Vector3 position, float yaw)
        {
            Transform tank = Place("deco-aquarium", room, position, yaw);
            Collider(tank.gameObject, new Vector3(2.46f, 1.76f, 0.56f), new Vector3(0f, 0.88f, 0f));
            PointLight(tank.gameObject, "Reflets", new Vector3(0f, 1.25f, -0.55f), new Color(0.42f, 0.86f, 1f), 2.6f, 4.5f, false);
            Transform[] fish = tank.GetComponentsInChildren<Transform>().Where(part => part.name.StartsWith("Piece_Poisson")).ToArray();
            tank.gameObject.AddComponent<Shoal>().Set("fish", fish.Cast<Object>().ToArray());
        }

        /// <summary>Réglette sous un étage, toujours allumée : les serveurs et l'atelier restent visibles.</summary>
        protected void BaseLight(GameObject parent, Vector3 place, float ceiling)
        {
            GameObject lamp = Group(parent, "Veilleuse", place);
            Box(lamp, "Reglette", new Vector3(1.4f, 0.03f, 0.06f), new Vector3(0f, ceiling - 0.22f - place.y, 0f), _art.Emissive("Veilleuse_Iles", new Color32(255, 226, 184, 255), 2f), 0f).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(lamp, "Lumiere", Vector3.zero, new Color(1f, 0.9f, 0.76f), 3f, 6.5f, false);
        }

        /// <summary>Planche de surf décorative, debout contre un mur (+Z local).</summary>
        protected void SurfBoard(GameObject room, Vector3 foot, float yaw, Color32 color)
        {
            GameObject board = Group(room, "Planche_De_Surf", foot, yaw);
            GameObject shape = Part(board, "Planche", Lathe("Surf_Planche", 48, new Vector2(0f, 2.06f), new Vector2(0.07f, 2.0f), new Vector2(0.16f, 1.8f), new Vector2(0.235f, 1.4f), new Vector2(0.25f, 1f), new Vector2(0.225f, 0.5f), new Vector2(0.17f, 0.2f), new Vector2(0.11f, 0.06f), new Vector2(0f, 0.02f)), new Vector3(0f, 0f, -0.16f), _white);
            shape.transform.localScale = new Vector3(1f, 1f, 0.14f);
            shape.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Box(board, "Bande", new Vector3(0.05f, 1.5f, 0.004f), new Vector3(0f, 1f, -0.127f), _art.Lit("Surf_Bande_" + color.r, color, 0.5f), 0.001f).transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Collider(board, new Vector3(0.5f, 2f, 0.2f), new Vector3(0f, 1f, -0.12f));
        }
    }

    /// <summary>Petite villa : le séjour ouvert sur le bassin en bas ; en haut, la chambre et le PC principal devant le balcon.</summary>
    internal sealed class SmallVillaBuilder : IslandsInteriorBuilder
    {
        private const float Storey = 3.2f, RoomX = -0.65f, Edge = -0.5f, StairsX = -2.75f, StairsStart = -2.5f, StairsEnd = 1.9f;
        private static readonly Opening s_bay = new Opening(1.85f, 2.8f, 0f, 2.55f), s_balcony = new Opening(1.85f, 2.6f, Storey, Storey + 2.4f);
        private static readonly Opening[] Front = { new Opening(-2f, 1.8f, 0.9f, 2.3f), new Opening(-1.9f, 1.9f, 3.6f, 5.4f), new Opening(1.2f, 1.6f, 4.1f, 5.3f) };

        public SmallVillaBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.SmallVilla, Name = "Petite villa", FileName = "PetiteVilla", HalfX = 3.8f, HalfZ = 3.6f, Height = 6.1f, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.SmallVilla, FrontWindows = Front, Bay = s_bay,
            Back = new[] { s_bay, s_balcony }, Balconies = new[] { new Balcony(Storey, 7.9f, 2f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material walls = Plaster("Mur_Petite_Villa", new Color32(246, 240, 226, 255));
            BuildShell(structure, Sand, SoundId.PasBois, walls, Plaster("Mur_Lagon", new Color32(116, 186, 184, 255)), Bamboo);
            BuildSkirting(structure, 0.1f, 0.016f, Teak);
            BuildBay(structure, "Petite_Villa");
            BuildBay(structure, "Petite_Villa_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon");
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Petite_Villa_" + (i + 1), Front[i], -HalfZ - 0.08f, 2, Teak);
            BuildJoists(structure, "Petite_Villa", Height, 1.1f);
            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Petite_Villa", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -2.63f, 3.7f }, Footstep = SoundId.PasBois,
                Floor = Sand, Steel = Teak, Tread = Teak, Rail = Teak, Glass = GuardGlass
            });

            GameObject sockets = Group(room, "Prises");
            PcSocket(sockets, "nord-1", new Vector3(-2.35f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-2", new Vector3(-1.05f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 2.85f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, 0.28f, 2.2f), 90f);
            PcSocket(sockets, "ouest-2", new Vector3(0.1f, 0.28f, HalfZ), 0f, 1);
            PcSocket(sockets, "est-2", new Vector3(HalfX, 0.28f, 1.1f), 90f, 2);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-1.7f, 0.62f, HalfZ)), "box-nord");

            BuildPendants(room, corner, 5.4f, 8.5f, Height, new Vector3(-1.7f, 4.6f, -2.1f), new Vector3(1.3f, 5.3f, 1.7f), new Vector3(-1.5f, 5.3f, 1.7f));
            BaseLight(structure, new Vector3(-0.6f, 2.7f, 1.7f), Storey);
            BaseLight(structure, new Vector3(1.9f, 2.7f, 1.7f), Storey);
            BaseLight(structure, new Vector3(1.4f, 2.7f, -1.7f), Storey);
            BuildFan(room, new Vector3(-0.3f, 0f, 2.2f), -170f, 1.05f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(-HalfX, 5.45f, 2.7f), -90f, 1f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(HalfX, 2.5f, 1.65f), 90f, 1f);
            BuildRug(room, "Tapis_Petite_Villa", new Vector3(-1.1f, 0f, 0.35f), new Vector2(2.2f, 1.6f), new Color32(58, 138, 146, 255));
            Sofa(room, new Vector3(-1.1f, 0f, -0.65f), 180f);
            TrunkTable(room, new Vector3(-1.1f, 0f, 0.45f), 20f);
            SurfBoard(room, new Vector3(-1.02f, 0f, -HalfZ + 0.02f), 180f, new Color32(236, 96, 76, 255));
            Monstera(room, new Vector3(3.45f, 0f, 3.25f));
            // À l'étage, devant la mer
            BuildRug(room, "Tapis_Petite_Villa_Etage", new Vector3(-0.7f, Storey, 1.5f), new Vector2(1.8f, 1.6f), new Color32(236, 150, 116, 255));
            Armchair(room, new Vector3(-1.1f, Storey, 1.35f), -145f);
            Pouf(room, new Vector3(-0.3f, Storey, 1.95f), 30f);
            Monstera(room, new Vector3(0.1f, Storey, 3.25f));
        }
    }

    /// <summary>Grande villa : un séjour haut de deux étages et la piscine à débordement ; en haut, la chambre, l'aquarium et le grand balcon.</summary>
    internal sealed class LargeVillaBuilder : IslandsInteriorBuilder
    {
        private const float Storey = 3.4f, RoomX = 0.35f, Edge = -0.9f, StairsX = -3.75f, StairsStart = -3.4f, StairsEnd = 1.1f;
        private static readonly Opening s_bay = new Opening(0f, 3.4f, 0f, 2.8f), s_balcony = new Opening(1.9f, 3.6f, Storey, Storey + 2.6f);
        private static readonly Opening[] Front = { new Opening(-2.4f, 3.2f, 0.5f, 2.9f), new Opening(-2.4f, 3.2f, 3.6f, 6f), new Opening(2.4f, 2.4f, 4.3f, 5.9f) };
        private static readonly Opening s_window = new Opening(-2.6f, 2.6f, 4.2f, 5.9f);

        public LargeVillaBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.LargeVilla, Name = "Grande villa", FileName = "GrandeVilla", HalfX = 4.8f, HalfZ = 4.1f, Height = 6.7f, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.LargeVilla, FrontWindows = Front, Bay = s_bay,
            Back = new[] { s_bay, s_balcony, s_window }, Balconies = new[] { new Balcony(Storey, 10.2f, 2.6f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material walls = Plaster("Mur_Grande_Villa", new Color32(250, 246, 236, 255)), stone = _art.Lit("Dalle_Grande_Villa", new Color32(226, 216, 198, 255), 0.6f);
            BuildShell(structure, stone, SoundId.PasDur, walls, Plaster("Mur_Corail", new Color32(232, 150, 122, 255)), Bamboo);
            BuildSkirting(structure, 0.12f, 0.018f, Teak);
            BuildBay(structure, "Grande_Villa");
            BuildBay(structure, "Grande_Villa_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon");
            BuildGlazing(structure, "Fenetre_Mer_Grande_Villa", s_window, HalfZ + 0.08f, 2, Teak);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Grande_Villa_" + (i + 1), Front[i], -HalfZ - 0.08f, i < 2 ? 3 : 2, Teak);
            BuildJoists(structure, "Grande_Villa", Height, 1.2f);
            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Grande_Villa", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -3.63f, 0.42f, 4.68f }, Footstep = SoundId.PasBois,
                Floor = Sand, Steel = Teak, Tread = Teak, Rail = Teak, Glass = GuardGlass
            });

            GameObject sockets = Group(room, "Prises");
            float[] north = { -4f, -2.5f, 2.5f, 4f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 2.9f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, 0.28f, 2.9f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, 0.28f, 1.8f), 90f);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, 0.28f, 1.7f), -90f, 1);
            PcSocket(sockets, "ouest-3", new Vector3(HalfX, 0.28f, 0.7f), 90f, 2);
            PcSocket(sockets, "ouest-4", new Vector3(HalfX, 0.28f, -0.3f), 90f, 3);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(3.25f, 0.62f, HalfZ)), "box-nord");
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Ouest", new Vector3(-HalfX, 0.8f, 2.3f), -90f), "box-ouest");

            BuildPendants(room, corner, 6.2f, 9.5f, Height, new Vector3(-1.7f, 4.7f, -2.4f), new Vector3(-2.4f, 5.8f, 1.8f), new Vector3(2.4f, 5.8f, 1.6f));
            foreach ((float x, float z) in new[] { (-2.4f, 1.9f), (0.6f, 1.9f), (3.4f, 1.9f), (2.4f, -2.4f) }) BaseLight(structure, new Vector3(x, 2.88f, z), Storey);
            BuildFan(room, new Vector3(1.4f, 0f, 2.6f), -160f, 1.2f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(HalfX, 2.8f, 2.35f), 90f, 1.2f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(-HalfX, 6f, 2.6f), -90f, 1.2f);
            BuildRug(room, "Tapis_Grande_Villa", new Vector3(-1.7f, 0f, -1.75f), new Vector2(3f, 2.4f), new Color32(40, 122, 132, 255));
            Sofa(room, new Vector3(-0.35f, 0f, -1.75f), 90f);
            Armchair(room, new Vector3(-1.9f, 0f, -3.25f), 172f);
            TrunkTable(room, new Vector3(-1.75f, 0f, -1.75f), 60f);
            Pouf(room, new Vector3(-2.1f, 0f, -0.65f), 30f);
            SurfBoard(room, new Vector3(-1.85f, 0f, HalfZ - 0.02f), 0f, new Color32(248, 196, 64, 255));
            Monstera(room, new Vector3(-3.3f, 0f, 3.75f));
            // À l'étage : l'aquarium, le coin lecture et la vue
            Aquarium(room, new Vector3(-1.55f, Storey, HalfZ - 0.32f), 0f);
            BuildRug(room, "Tapis_Grande_Villa_Etage", new Vector3(-1.4f, Storey, 1.4f), new Vector2(2.6f, 1.9f), new Color32(236, 150, 116, 255));
            Sofa(room, new Vector3(-1.4f, Storey, 0.35f), 180f);
            TrunkTable(room, new Vector3(-1.4f, Storey, 1.45f), 10f);
            Armchair(room, new Vector3(0.4f, Storey, 1.15f), 110f);
            Monstera(room, new Vector3(4.45f, Storey, 3.75f));
        }
    }
}
