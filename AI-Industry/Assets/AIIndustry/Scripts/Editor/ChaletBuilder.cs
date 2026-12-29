using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Petit chalet : un mazot de bois blond. Le séjour et son feu en bas ; en haut, la chambre et le PC principal devant le balcon.</summary>
    internal sealed class SmallChaletBuilder : MountainInteriorBuilder
    {
        private const float Storey = 3f, RoomX = -0.65f, Edge = -0.5f, StairsX = -2.95f, StairsStart = -2.6f, StairsEnd = 1.7f;
        private static readonly Opening s_balcony = new Opening(1.7f, 2.6f, Storey, Storey + 2.3f);
        private static readonly Opening[] Front = { new Opening(-1.75f, 1.6f, 0.95f, 2.2f), new Opening(-1.9f, 1.7f, 3.6f, 5.1f), new Opening(1.4f, 1.5f, 3.95f, 5.1f) };
        private static readonly Opening[] Back = { new Opening(0.3f, 4.4f, 0.95f, 2.5f), s_balcony, new Opening(-1.9f, 2f, 3.95f, 5.2f) };

        public SmallChaletBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.SmallChalet, Name = "Petit chalet", FileName = "PetitChalet", HalfX = 4f, HalfZ = 3.8f, Height = 5.8f, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.SmallChalet, FrontWindows = Front, Back = Back,
            Balconies = new[] { new Balcony(Storey, 8f, 2.1f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            BuildShell(structure, Parquet, SoundId.PasBois, Honey, Honey, Planks("Plafond_Chalet", new Color32(214, 160, 108, 255)));
            BuildSkirting(structure, 0.14f, 0.018f, Timber);
            BuildGlazing(structure, "Fenetre_Vallee_Petit", Back[0], HalfZ + 0.08f, 4, Timber);
            BuildGlazing(structure, "Fenetre_Vallee_Petit_Etage", Back[2], HalfZ + 0.08f, 2, Timber);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Petit_" + (i + 1), Front[i], -HalfZ - 0.08f, 2, Timber);
            BuildBay(structure, "Petit_Chalet_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon", Timber, new Color32(170, 52, 46, 255));
            BuildBeams(structure, "Petit_Chalet", Height, 1.24f, 0.16f);
            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Petit_Chalet", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -2.83f, 3.9f }, Footstep = SoundId.PasBois,
                Floor = Parquet, Steel = Timber, Tread = Parquet, Rail = _products.Material("BoisMiel"), Glass = null
            });

            GameObject sockets = Group(room, "Prises");
            PcSocket(sockets, "nord-1", new Vector3(-2.5f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-2", new Vector3(-0.9f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-3", new Vector3(0.7f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-4", new Vector3(2.3f, 0.28f, HalfZ), 0f, 1);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 2.9f), -90f, 2);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.1f, 0.62f, HalfZ)), "box-nord");

            BuildPendants(room, corner, 5.4f, 8.5f, Height, new Vector3(-1.7f, 4.5f, -2.2f), new Vector3(1.6f, 5f, 1.8f), new Vector3(-1.4f, 5f, 1.8f));
            foreach ((float x, float z) in new[] { (-1.3f, 1.8f), (1.5f, 2.2f), (1.4f, -1.9f) }) BaseLight(structure, new Vector3(x, 2.5f, z), Storey);
            BuildFireplace(Group(room, "Cheminee", new Vector3(HalfX, 0f, 1.5f), 90f), "Petite_Cheminee", Height);
            BuildLogs(Group(room, "Bois", new Vector3(HalfX - 0.2f, 0f, 3.1f), 90f));
            BuildRug(room, "Tapis_Petit_Chalet", new Vector3(1.6f, 0f, 1.45f), new Vector2(1.9f, 1.6f), new Color32(178, 62, 52, 255));
            Sofa(room, new Vector3(0.1f, 0f, 1.45f), -90f);
            TrunkTable(room, new Vector3(1.45f, 0f, 1.45f), 30f);
            BuildSkis(Group(room, "Skis", new Vector3(-0.75f, 1.75f, -HalfZ), 180f));
            FloorLamp(room, new Vector3(-0.2f, 0f, 2.75f), 40f);
            // À l'étage : un coin lecture au bout du lit, devant les sommets
            BuildRug(room, "Tapis_Petit_Chalet_Etage", new Vector3(-0.8f, Storey, 1.7f), new Vector2(1.8f, 1.6f), new Color32(236, 226, 206, 255));
            Armchair(room, new Vector3(-1.2f, Storey, 1.5f), -150f);
            Pouf(room, new Vector3(-0.35f, Storey, 2.2f), 30f);
            CuckooClock(room, new Vector3(HalfX, Storey + 1.7f, 0.45f), 90f);
        }
    }

    /// <summary>Grand chalet : pierre, crépi et colombages. Un séjour haut de deux étages derrière sa verrière ; en haut, la chambre et un grand balcon.</summary>
    internal sealed class LargeChaletBuilder : MountainInteriorBuilder
    {
        private const float Storey = 3.4f, RoomX = 0.45f, Edge = -1f, StairsX = -4.15f, StairsStart = -3.8f, StairsEnd = 0.8f;
        private static readonly Opening s_balcony = new Opening(2.4f, 3.6f, Storey, Storey + 2.6f);
        private static readonly Opening[] Front = { new Opening(-2.3f, 3.4f, 0.5f, 2.9f), new Opening(-2.3f, 3.4f, 3.7f, 6.3f), new Opening(2.7f, 2f, 4.4f, 6f) };
        private static readonly Opening[] Back = { new Opening(-1.9f, 5f, 0.95f, 2.9f), new Opening(3f, 3f, 0.95f, 2.9f), s_balcony, new Opening(-2.5f, 3.6f, 4.15f, 6.2f) };

        public LargeChaletBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.LargeChalet, Name = "Grand chalet", FileName = "GrandChalet", HalfX = 5.2f, HalfZ = 4.6f, Height = 7f, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.LargeChalet, FrontWindows = Front, Back = Back,
            Balconies = new[] { new Balcony(Storey, 10.4f, 2.6f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material walls = _art.Lit("Crepi_Grand_Chalet", new Color32(240, 230, 212, 255), 0.1f, normalMap: "Enduit_Normales", normalScale: 0.4f, tiling: 1.2f);
            BuildShell(structure, _art.Lit("Sol_Grand_Chalet", new Color32(150, 106, 72, 255), 0.45f, texture: "Bois", tiling: 0.5f), SoundId.PasBois, walls, Planks("Mur_Grand_Chalet", new Color32(150, 100, 66, 255)), Planks("Plafond_Grand_Chalet", new Color32(172, 122, 80, 255)));
            BuildSkirting(structure, 0.6f, 0.03f, Stone);
            for (int i = 0; i < 2; i++) BuildGlazing(structure, "Fenetre_Vallee_Grand_" + (i + 1), Back[i], HalfZ + 0.08f, i == 0 ? 4 : 2, Timber);
            BuildGlazing(structure, "Fenetre_Vallee_Grand_Etage", Back[3], HalfZ + 0.08f, 3, Timber);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Grand_" + (i + 1), Front[i], -HalfZ - 0.08f, i < 2 ? 3 : 2, Timber);
            BuildBay(structure, "Grand_Chalet_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon", Timber, new Color32(52, 82, 66, 255));
            BuildBeams(structure, "Grand_Chalet", Height, 1.4f, 0.26f);
            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Grand_Chalet", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -4.03f, 0.52f, 5.08f }, Footstep = SoundId.PasBois,
                Floor = Parquet, Steel = Timber, Tread = Timber, Rail = Timber, Glass = GuardGlass
            });

            GameObject sockets = Group(room, "Prises");
            float[] north = { -4.3f, -2.8f, -1.3f, 0.8f, 2.3f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 3.4f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, 0.28f, 3.5f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, 0.28f, 2.3f), 90f, 1);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, 0.28f, 2f), -90f, 2);
            PcSocket(sockets, "ouest-3", new Vector3(3.8f, 0.28f, HalfZ), 0f, 3);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.3f, 0.62f, HalfZ)), "box-nord");
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Ouest", new Vector3(-HalfX, 0.8f, 2.7f), -90f), "box-ouest");

            BuildPendants(room, corner, 6.2f, 9.5f, Height, new Vector3(-1.8f, 4.9f, -2.7f), new Vector3(-2.5f, 5.9f, 1.8f), new Vector3(2.5f, 5.9f, 1.8f));
            foreach ((float x, float z) in new[] { (-2.5f, 2f), (0.6f, 2f), (3.5f, 2.6f), (2.6f, -2.7f) }) BaseLight(structure, new Vector3(x, 2.88f, z), Storey);
            BuildFireplace(Group(room, "Cheminee", new Vector3(HalfX, 0f, 0.75f), 90f), "Grande_Cheminee", Height);
            BuildLogs(Group(room, "Bois", new Vector3(-0.15f, 0f, -HalfZ + 0.2f), 180f));
            BuildRug(room, "Tapis_Grand_Chalet", new Vector3(-1.9f, 0f, -2.1f), new Vector2(3.2f, 2.4f), new Color32(58, 78, 104, 255));
            Sofa(room, new Vector3(-0.5f, 0f, -2.1f), 90f);
            Armchair(room, new Vector3(-2.1f, 0f, -3.5f), 172f);
            Armchair(room, new Vector3(-2.5f, 0f, -0.75f), 20f);
            TrunkTable(room, new Vector3(-1.95f, 0f, -2.1f), 60f);
            BuildRug(room, "Peau_De_Mouton", new Vector3(3.3f, 0f, 0.75f), new Vector2(1.2f, 0.9f), new Color32(238, 232, 220, 255));
            DiningTable(room, new Vector3(1.5f, 0f, 1.1f), 35f);
            // À l'étage : la bibliothèque et le salon des sommets
            BuildSkis(Group(room, "Skis", new Vector3(-HalfX, Storey + 1.9f, 3f), -90f));
            BuildRug(room, "Tapis_Grand_Chalet_Etage", new Vector3(-1.7f, Storey, 1.8f), new Vector2(2.8f, 2f), new Color32(142, 48, 44, 255));
            Sofa(room, new Vector3(-1.7f, Storey, 0.6f), 180f);
            TrunkTable(room, new Vector3(-1.7f, Storey, 1.8f), 10f);
            Armchair(room, new Vector3(0.1f, Storey, 1.4f), 110f);
            CuckooClock(room, new Vector3(HalfX, Storey + 1.7f, 2.2f), 90f);
            Monstera(room, new Vector3(-0.3f, Storey, HalfZ - 0.4f));
        }
    }
}
