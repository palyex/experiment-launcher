using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Petit chalet : une seule pièce chaleureuse, un feu, et une grande fenêtre sur la vallée.</summary>
    internal sealed class SmallChaletBuilder : MountainInteriorBuilder
    {
        private static readonly Opening[] Front = { new Opening(-1.75f, 1.5f, 0.95f, 2.1f) }, Back = { new Opening(0.3f, 3.8f, 0.95f, 2.45f) };

        public SmallChaletBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.SmallChalet, Name = "Petit chalet", FileName = "PetitChalet", HalfX = 3.2f, HalfZ = 3f, Height = 2.9f, Style = FacadeStyle.SmallChalet, FrontWindows = Front, Back = Back
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            BuildShell(structure, Parquet, SoundId.PasBois, Honey, Honey, Planks("Plafond_Chalet", new Color32(214, 160, 108, 255)));
            BuildSkirting(structure, 0.14f, 0.018f, Timber);
            BuildGlazing(structure, "Fenetre_Vallee_Petit", Back[0], HalfZ + 0.08f, 3, Timber);
            BuildGlazing(structure, "Fenetre_Rue_Petit", Front[0], -HalfZ - 0.08f, 2, Timber);
            BuildBeams(structure, "Petit_Chalet", Height, 1.24f, 0.16f);

            GameObject sockets = Group(room, "Prises");
            PcSocket(sockets, "nord-1", new Vector3(-2.2f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-2", new Vector3(-0.6f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-3", new Vector3(1f, 0.28f, HalfZ), 0f);
            PcSocket(sockets, "nord-4", new Vector3(2.5f, 0.28f, HalfZ), 0f, 1);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 1.7f), -90f, 2);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(0.2f, 0.62f, HalfZ)), "box-nord");

            BuildPendants(room, corner, 5.4f, 8.5f, Height, new Vector3(-1.2f, 2.05f, 0.5f), new Vector3(1.5f, 2.05f, 0.9f));
            BuildFireplace(Group(room, "Cheminee", new Vector3(-HalfX, 0f, -0.35f), -90f), "Petite_Cheminee", Height);
            BuildLogs(Group(room, "Bois", new Vector3(-HalfX + 0.2f, 0f, -1.75f), -90f));
            BuildSkis(Group(room, "Skis", new Vector3(HalfX, 1.75f, 1.55f), 90f));
            BuildRug(room, "Tapis_Petit_Chalet", new Vector3(-1.35f, 0f, -0.75f), new Vector2(1.7f, 1.5f), new Color32(178, 62, 52, 255));
            Armchair(room, new Vector3(-1.45f, 0f, -2.05f), 146f);
            TrunkTable(room, new Vector3(-1.05f, 0f, -0.95f), 30f);
            CuckooClock(room, new Vector3(-HalfX, 1.95f, 0.95f), -90f);
            FloorLamp(room, new Vector3(-2.3f, 0f, -2.68f), 40f);
            Monstera(room, new Vector3(-2.88f, 0f, 2.68f));
        }
    }

    /// <summary>Grand chalet : deux fois plus de place, baie vitrée, foyer de pierre et sept prises d'origine.</summary>
    internal sealed class LargeChaletBuilder : MountainInteriorBuilder
    {
        private static readonly Opening[] Front = { new Opening(-2.4f, 3.2f, 0.5f, 2.6f) }, Back = { new Opening(-1.6f, 4.8f, 0.95f, 3f), new Opening(2.9f, 2.4f, 0.95f, 3f) };

        public LargeChaletBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.LargeChalet, Name = "Grand chalet", FileName = "GrandChalet", HalfX = 4.6f, HalfZ = 4.1f, Height = 3.6f, Style = FacadeStyle.LargeChalet, FrontWindows = Front, Back = Back
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material walls = Planks("Mur_Grand_Chalet", new Color32(224, 170, 118, 255));
            BuildShell(structure, Parquet, SoundId.PasBois, walls, walls, Planks("Plafond_Chalet", new Color32(214, 160, 108, 255)));
            BuildSkirting(structure, 0.16f, 0.02f, Timber);
            for (int i = 0; i < Back.Length; i++) BuildGlazing(structure, "Fenetre_Vallee_Grand_" + (i + 1), Back[i], HalfZ + 0.08f, i == 0 ? 4 : 2, Timber);
            BuildGlazing(structure, "Fenetre_Rue_Grand", Front[0], -HalfZ - 0.08f, 3, Timber);
            BuildBeams(structure, "Grand_Chalet", Height, 1.4f, 0.22f);

            GameObject sockets = Group(room, "Prises");
            float[] north = { -3.7f, -2.1f, -0.5f, 1.1f, 2.7f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], 0.28f, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, 0.28f, 2.4f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, 0.28f, 2.4f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, 0.28f, 1f), 90f, 1);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, 0.28f, 1f), -90f, 2);
            PcSocket(sockets, "ouest-3", new Vector3(-HalfX, 0.28f, -2.9f), -90f, 3);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(0.3f, 0.62f, HalfZ)), "box-nord");
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Ouest", new Vector3(-HalfX, 0.8f, 1.7f), -90f), "box-ouest");

            BuildPendants(room, corner, 6.2f, 9.5f, Height, new Vector3(-2.6f, 2.5f, 1.6f), new Vector3(1.6f, 2.5f, 1.6f), new Vector3(-0.8f, 2.5f, -1.6f));
            BuildFireplace(Group(room, "Cheminee", new Vector3(-HalfX, 0f, -0.9f), -90f), "Grande_Cheminee", Height);
            BuildLogs(Group(room, "Bois", new Vector3(-3.4f, 0f, -HalfZ + 0.2f), 180f));
            BuildSkis(Group(room, "Skis", new Vector3(HalfX, 2f, -0.4f), 90f));
            BuildRug(room, "Tapis_Grand_Chalet", new Vector3(-1.9f, 0f, -0.9f), new Vector2(2.8f, 2f), new Color32(58, 78, 104, 255));
            BuildRug(room, "Peau_De_Mouton", new Vector3(-3.35f, 0.016f, -0.9f), new Vector2(0.8f, 1.2f), new Color32(238, 232, 220, 255));
            Sofa(room, new Vector3(-0.55f, 0f, -0.9f), 90f);
            Armchair(room, new Vector3(-2.3f, 0f, -2.5f), 162f);
            TrunkTable(room, new Vector3(-1.95f, 0f, -0.9f), 60f);
            Dresser(room, new Vector3(0.05f, 0f, -HalfZ + 0.24f), 180f);
            CuckooClock(room, new Vector3(-HalfX, 2.1f, 0.55f), -90f);
            FloorLamp(room, new Vector3(-0.5f, 0f, 0.35f), 40f);
            Monstera(room, new Vector3(-4.25f, 0f, 3.75f));
            Pouf(room, new Vector3(-1.75f, 0f, 0.1f), 30f);
            DiningTable(room, new Vector3(1.5f, 0f, 1f), 35f);
        }
    }
}
