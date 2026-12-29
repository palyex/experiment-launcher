using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Marina : quai et serveurs en bas derrière un grand portail, PC et chambre à l'étage devant le lagon.</summary>
    internal sealed class MarinaBuilder : IslandsInteriorBuilder
    {
        private const float RoomX = 1.5f, Storey = 3.3f, Edge = -1.1f, StairsX = -4.7f, StairsStart = -3.4f, StairsEnd = 1.1f;
        private static readonly Opening s_bay = new Opening(4.75f, 1.6f, 0f, 2.5f), s_balcony = new Opening(2.9f, 3f, Storey, Storey + 2.5f);
        private static readonly Opening[] Front = { new Opening(-2f, 4f, 4f, 5.7f), new Opening(3.3f, 2.6f, 4f, 5.7f) }, Back = { s_bay, new Opening(-2.4f, 4.2f, 4.25f, 5.9f), s_balcony };

        public MarinaBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Marina, Name = "Marina", FileName = "Marina", HalfX = 5.7f, HalfZ = 4.7f, Height = 6.6f, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.Marina, Gate = new Opening(-2f, 4f, 0f, 3.2f), FrontWindows = Front, Bay = s_bay, Back = Back, Balconies = new[] { new Balcony(Storey, 11.7f, 2.2f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material slab = _art.Lit("Sol_Marina", new Color32(188, 186, 178, 255), 0.4f, texture: "Beton", tiling: 0.35f), walls = _art.Lit("Mur_Marina", new Color32(232, 240, 240, 255), 0.16f, 0f, "Ext_Planches", "Ext_Planches_Normales", 0.7f, 0.55f);
            BuildShell(structure, slab, SoundId.PasDur, walls, walls, Bamboo);
            BuildSkirting(structure, 0.9f, 0.02f, _art.Lit("Soubassement_Marina", new Color32(34, 104, 128, 255), 0.4f));
            BuildBay(structure, "Marina");
            BuildBay(structure, "Marina_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon");
            BuildGlazing(structure, "Fenetre_Lagon_Marina_1", Back[1], HalfZ + 0.08f, 4, Teak);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Marina_" + (i + 1), Front[i], -HalfZ - 0.08f, i == 0 ? 4 : 3, Teak);
            BuildJoists(structure, "Marina", Height, 1.5f);
            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Marina", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -4.58f, -1.15f, 2.28f, 5.58f }, Footstep = SoundId.PasBois,
                Floor = Sand, Steel = _art.Lit("Poutre_Marina", new Color32(34, 104, 128, 255), 0.45f, 0.2f), Tread = Teak, Rail = Teak, Glass = _art.Transparent("Garde_Corps_Verre", new Color(0.62f, 0.82f, 1f, 0.14f), 0.95f, true)
            });

            GameObject sockets = Group(room, "Prises");
            ServerRow(sockets, -4.7f, 0, 0, 0, 0, 1, 3, 5);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_1", new Vector3(-2.75f, 1.25f, HalfZ)), "box-serveurs-1", 1.13f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_2", new Vector3(1.15f, 1.25f, HalfZ)), "box-serveurs-2", 1.13f);
            Docks(Group(room, "Quai"), -3.5f, -2.5f);
            new ForkliftBuilder(_art, _products).Build(room, new Vector3(2.6f, 0f, 0.35f), -90f);

            const float outlet = Storey + 0.4f, box = Storey + 0.66f;
            float[] north = { -4.4f, -3f, -1.6f, 0.4f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], outlet, HalfZ), 0f);
            PcSocket(sockets, "nord-5", new Vector3(-HalfX, outlet, 2.1f), -90f); // déplacées pour laisser passer vers le balcon
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, outlet, 3.4f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, outlet, 2.8f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, outlet, 1.2f), 90f);
            PcSocket(sockets, "nord-6", new Vector3(HalfX, outlet, 3.9f), 90f, 2);
            PcSocket(sockets, "est-3", new Vector3(HalfX, outlet, -0.3f), 90f, 4);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.6f, box, HalfZ)), "box-nord", 0.65f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, box, 2f), 90f), "box-est", 0.65f);

            const float high = 5.2f, low = 2.76f;
            BuildPendants(room, corner, 6.6f, 10f, Height, new Vector3(-2.8f, high, -2.6f), new Vector3(3f, high, -2.6f), new Vector3(-3f, high, 1.6f), new Vector3(0f, high, 1.6f), new Vector3(3f, high, 1.6f));
            foreach (float x in new[] { -3f, 0.4f, 3.8f }) BaseLight(structure, new Vector3(x, low, 2f), Storey);
            BaseLight(structure, new Vector3(3.4f, low, -2.8f), Storey);
            BuildFan(room, new Vector3(2.2f, Storey, 1.4f), -150f, 1.35f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(HalfX, 5.7f, 2f), 90f, 1.5f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(-HalfX, 5.7f, 2.4f), -90f, 1.5f);
            BuildAirConditioner(room, Equipment.ThirdAirConditioner, new Vector3(HalfX, 5.7f, 0.2f), 90f, 1.5f);

            BuildRug(room, "Tapis_Marina", new Vector3(-0.6f, Storey, 0.9f), new Vector2(3f, 2f), new Color32(34, 104, 128, 255));
            Sofa(room, new Vector3(-0.6f, Storey, -0.5f), 180f);
            Armchair(room, new Vector3(-2.35f, Storey, 0.3f), -140f);
            TrunkTable(room, new Vector3(-0.7f, Storey, 0.75f), 20f);
            Monstera(room, new Vector3(0.8f, Storey, -0.75f));
            SurfBoard(room, new Vector3(HalfX - 0.02f, 0f, 1.6f), 90f, new Color32(40, 168, 176, 255));
            SurfBoard(room, new Vector3(HalfX - 0.02f, 0f, 0.95f), 90f, new Color32(236, 96, 76, 255));
        }

    }

    /// <summary>Palais du Lagon : le sommet du jeu. Serveurs et aquarium en bas, atelier et PC au premier, chambre au second. Un ascenseur relie les trois.</summary>
    internal sealed class LagoonPalaceBuilder : IslandsInteriorBuilder
    {
        private const float Storey = 3.3f, Top = 6.6f, RoomX = 1.7f, LiftX = 5.5f, LiftZ = -0.5f, Edge = -1.5f, StairsX = -5.3f, StairsStart = -3.7f, StairsEnd = 0.8f;
        private static readonly Opening s_bay = new Opening(5.4f, 1.3f, 0f, 2.5f), s_balcony = new Opening(3.6f, 3.6f, Storey, Storey + 2.6f), s_terrace = new Opening(3f, 4.2f, Top, Top + 2.7f);
        private static readonly Opening[] Front = { new Opening(-2f, 7f, 0.12f, 3f), new Opening(-2f, 7f, 3.6f, 6f), new Opening(-2f, 7f, 6.9f, 9.3f), new Opening(4.1f, 3.2f, 3.6f, 6f), new Opening(4.1f, 3.2f, 6.9f, 9.3f) },
            Back = { s_bay, new Opening(-3f, 5.2f, 4.25f, 6f), new Opening(-3f, 5.2f, 7.1f, 9.3f), s_balcony, s_terrace };

        public LagoonPalaceBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.LagoonPalace, Name = "Palais du Lagon", FileName = "PalaisDuLagon", HalfX = 6.3f, HalfZ = 5.1f, Height = 9.9f, Storey = Storey, TopStorey = Top, RoomX = RoomX, Style = FacadeStyle.LagoonPalace, FrontWindows = Front, Bay = s_bay, Back = Back, Balconies = new[] { new Balcony(Storey, 12.7f, 2.2f), new Balcony(Top, 12.7f, 2.2f) }
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material tiles = _art.Lit("Dalle_Palais", new Color32(238, 234, 224, 255), 0.72f), walls = Plaster("Mur_Palais", new Color32(250, 248, 242, 255));
            BuildShell(structure, tiles, SoundId.PasDur, walls, Plaster("Mur_Palais_Lagon", new Color32(70, 150, 158, 255)), Bamboo);
            BuildSkirting(structure, 0.12f, 0.016f, Teak);
            BuildBay(structure, "Palais");
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Facade_Palais_" + (i + 1), Front[i], -HalfZ - 0.08f, i < 3 ? 5 : 2, _white);
            for (int i = 1; i <= 2; i++) BuildGlazing(structure, "Fenetre_Lagon_Palais_" + i, Back[i], HalfZ + 0.08f, 4, _white);
            BuildBay(structure, "Palais_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon");
            BuildBay(structure, "Palais_Second", s_terrace, EnergyCatalog.TopBayId, "la baie de la suite");
            BuildJoists(structure, "Palais", Height, 1.5f);

            var floors = new UpperFloorBuilder(_art);
            var shape = new UpperFloorBuilder.Shape
            {
                Name = "Palais", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Shaft = (LiftX - ElevatorBuilder.Half, LiftZ - ElevatorBuilder.Half, LiftZ + ElevatorBuilder.Half), Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd,
                Posts = new[] { -5.18f, -1.4f, 2.4f, 6.16f }, Footstep = SoundId.PasBois, Floor = Sand, Steel = _art.Lit("Poutre_Palais", new Color32(244, 242, 236, 255), 0.4f), Tread = Teak, Rail = Teak,
                Glass = _art.Transparent("Garde_Corps_Verre", new Color(0.62f, 0.82f, 1f, 0.14f), 0.95f, true)
            };
            floors.Build(room, shape);
            floors.BuildTop(room, shape, Top);
            new ElevatorBuilder(_art).Build(room, new Vector3(LiftX, 0f, LiftZ), 90f, Height, 0f, Storey, Top);

            GameObject sockets = Group(room, "Prises");
            ServerRow(sockets, -5.3f, 0, 0, 0, 0, 0, 0, 2, 5);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_1", new Vector3(-3.35f, 1.25f, HalfZ)), "box-serveurs-1", 1.13f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_2", new Vector3(1.85f, 1.25f, HalfZ)), "box-serveurs-2", 1.13f);
            Docks(Group(room, "Quai"), -3.9f, -3.1f);
            new ForkliftBuilder(_art, _products).Build(room, new Vector3(1.6f, 0f, 0.3f), -90f);

            const float outlet = Storey + 0.3f, box = Storey + 0.62f;
            for (int i = 0; i < 6; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(-5.3f + i * 1.24f, outlet, HalfZ), 0f);
            for (int i = 0; i < 3; i++) PcSocket(sockets, "est-" + (i + 1), new Vector3(HalfX, outlet, 3.6f - i * 1.2f), 90f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, outlet, 3.6f), -90f);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, outlet, 2.3f), -90f);
            BuildIsland(Group(room, "Borne_Centre", new Vector3(2.6f, Storey, 1.4f)), "borne-centre", 1, 3, 4, 6);
            BuildIsland(Group(room, "Borne_Sud", new Vector3(1.6f, Storey, -0.7f)), "borne-sud", 7, 8, 9, 10);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.96f, box, HalfZ)), "box-nord", 0.65f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, box, 1.8f), 90f), "box-est", 0.65f);
            PcSocket(sockets, "chambre-1", new Vector3(-HalfX, Top + 0.3f, 2.6f), -90f);
            PcSocket(sockets, "chambre-2", new Vector3(-HalfX, Top + 0.3f, 1.2f), -90f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Chambre", new Vector3(-HalfX, Top + 0.62f, 1.9f), -90f), "box-chambre", 0.65f);

            const float high = 8.9f, middle = 5.9f, low = 2.76f;
            BuildPendants(room, corner, 5.4f, 9f, Height, new Vector3(3.6f, high, -2.4f), new Vector3(3.8f, high, 2.8f), new Vector3(-3.2f, high, 1.8f));
            foreach ((float x, float z) in new[] { (3.6f, -2.6f), (3.8f, 2.6f), (-0.6f, 2.6f), (-4.2f, 1.6f) }) BaseLight(structure, new Vector3(x, middle, z), Top);
            foreach ((float x, float z) in new[] { (-3.4f, 1.9f), (0f, 1.9f), (3.6f, 1.9f), (3.6f, -3.1f) }) BaseLight(structure, new Vector3(x, low, z), Storey);
            BuildFan(room, new Vector3(-1.9f, Storey, 1.2f), -150f, 1.4f);
            BuildAirConditioner(room, Equipment.AirConditioner, new Vector3(-HalfX, 5.85f, 2.9f), -90f, 1.5f);
            BuildAirConditioner(room, Equipment.SecondAirConditioner, new Vector3(HalfX, 5.85f, 2.6f), 90f, 1.5f);
            BuildAirConditioner(room, Equipment.ThirdAirConditioner, new Vector3(HalfX, 9f, 2.6f), 90f, 1.5f);
            BuildLounge(room, new Vector3(HalfX - 0.24f, Top, 3.1f), 90f, new Color32(40, 122, 132, 255));
            Aquarium(room, new Vector3(-1.2f, Top, HalfZ - 0.42f), 0f);
            Bookcase(room, new Vector3(-HalfX + 0.17f, Top, -2.2f), -90f);
            Bookcase(room, new Vector3(-HalfX + 0.17f, Top, -3.35f), -90f);
            Armchair(room, new Vector3(-4.3f, Top, -3.5f), 120f);
            FloorLamp(room, new Vector3(-5.1f, Top, -4.6f), 40f);
            Monstera(room, new Vector3(-5.85f, Top, 4.65f));
            Monstera(room, new Vector3(5.85f, Top, 4.65f), 70f);
            SurfBoard(room, new Vector3(-HalfX + 0.02f, Top, 3.6f), -90f, new Color32(248, 196, 64, 255));
            new WorkshopBuilder(_art, _products, _hardware.Models, _outside.Avatar).Build(room, PremisesCatalog.Get(Premises), Storey, RoomX, HalfX, HalfZ, Edge, new Vector3(LiftX, Storey, LiftZ));
        }
    }
}
