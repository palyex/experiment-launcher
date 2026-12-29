using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Refuge des Cimes : quai et serveurs en bas derrière un grand portail, PC à l'étage devant une baie panoramique, sous une charpente de bois.</summary>
    internal sealed class RefugeBuilder : MountainInteriorBuilder
    {
        private const float RoomX = 1.9f, Storey = 3.3f, Edge = -1.5f, StairsX = -5.2f, StairsStart = -3.8f, StairsEnd = 0.8f;
        private static readonly Opening s_balcony = new Opening(4.2f, 3.2f, Storey, Storey + 2.6f);
        private static readonly Opening[] Front = { new Opening(-2f, 4f, 4f, 5.7f), new Opening(3.3f, 2.6f, 4f, 5.7f) }, Back = { new Opening(-3.3f, 4f, 4.25f, 5.9f), s_balcony, new Opening(0.55f, 2.9f, 4.25f, 5.9f) };

        public RefugeBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Refuge, Name = "Refuge", FileName = "Refuge", HalfX = 6.2f, HalfZ = 5.2f, Height = 6.6f, Balconies = new[] { new Balcony(Storey, 12f, 2.4f) }, Storey = Storey, RoomX = RoomX, Style = FacadeStyle.Refuge, Gate = new Opening(-2f, 4f, 0f, 3.2f), FrontWindows = Front, Back = Back
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material slab = _art.Lit("Sol_Refuge", new Color32(140, 144, 150, 255), 0.4f, texture: "Beton", tiling: 0.35f), walls = Planks("Mur_Refuge", new Color32(202, 152, 108, 255));
            BuildShell(structure, slab, SoundId.PasDur, walls, walls, Planks("Plafond_Refuge", new Color32(160, 112, 76, 255)));
            foreach (int i in new[] { 0, 2 }) BuildGlazing(structure, "Fenetre_Vallee_Refuge_" + (i + 1), Back[i], HalfZ + 0.08f, 4 - i / 2, _black);
            BuildBay(structure, "Refuge_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon", _black, new Color32(96, 100, 108, 255));
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Fenetre_Rue_Refuge_" + (i + 1), Front[i], -HalfZ - 0.08f, i == 0 ? 4 : 3, _black);
            BuildBase(structure);
            BuildTrusses(structure);

            new UpperFloorBuilder(_art).Build(room, new UpperFloorBuilder.Shape
            {
                Name = "Refuge", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -5.08f, -1.4f, 2.4f, 6.08f }, Footstep = SoundId.PasBois,
                Floor = Parquet, Steel = _art.Lit("Poutre_Refuge", new Color32(44, 46, 52, 255), 0.4f, 0.4f), Tread = Timber, Rail = _products.Material("BoisMiel"), Glass = _art.Transparent("Garde_Corps_Verre", new Color(0.62f, 0.82f, 1f, 0.14f), 0.95f, true)
            });

            GameObject sockets = Group(room, "Prises");
            ServerRow(sockets, -4.4f, 0, 0, 0, 0, 1, 3, 5, 6);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_1", new Vector3(-2.45f, 1.25f, HalfZ)), "box-serveurs-1", 1.13f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Serveurs_2", new Vector3(1.45f, 1.25f, HalfZ)), "box-serveurs-2", 1.13f);
            Docks(Group(room, "Quai"), -3.5f, -2.5f);
            new ForkliftBuilder(_art, _products).Build(room, new Vector3(3.5f, 0f, 0.35f), -90f);

            const float outlet = Storey + 0.4f, box = Storey + 0.66f;
            float[] north = { -5.3f, -3.9f, -2.5f, -1.1f, 0.3f };
            for (int i = 0; i < north.Length; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(north[i], outlet, HalfZ), 0f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, outlet, 2.8f), -90f);
            PcSocket(sockets, "est-1", new Vector3(HalfX, outlet, 2.8f), 90f);
            PcSocket(sockets, "est-2", new Vector3(HalfX, outlet, 1.2f), 90f);
            PcSocket(sockets, "nord-6", new Vector3(1.7f, outlet, HalfZ), 0f, 2);
            PcSocket(sockets, "est-3", new Vector3(HalfX, outlet, -0.3f), 90f, 4);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.4f, box, HalfZ)), "box-nord", 0.65f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, box, 2f), 90f), "box-est", 0.65f);

            const float high = 5.2f, low = 2.62f;
            BuildPendants(room, corner, 6.6f, 10f, Height, new Vector3(-2.8f, high, -2.6f), new Vector3(3f, high, -2.6f), new Vector3(-3f, high, 1.6f), new Vector3(0f, high, 1.6f), new Vector3(3f, high, 1.6f));
            foreach (float x in new[] { -3f, 0.4f, 3.8f }) BuildBaseLight(structure, new Vector3(x, low, 2f));
            BuildBaseLight(structure, new Vector3(3.4f, low, -2.8f));

            BuildLogs(Group(room, "Bois", new Vector3(1f, 0f, -HalfZ + 0.2f), 180f));
            BuildSkis(Group(room, "Skis", new Vector3(HalfX, 1.9f, -0.9f), 90f));
            BuildRug(room, "Tapis_Refuge", new Vector3(1.4f, Storey, 1f), new Vector2(3f, 2f), new Color32(142, 48, 44, 255));
            Sofa(room, new Vector3(1.4f, Storey, -0.4f), 180f);
            Armchair(room, new Vector3(-0.35f, Storey, 0.35f), -140f);
            TrunkTable(room, new Vector3(1.3f, Storey, 0.85f), 20f);
            FloorLamp(room, new Vector3(2.65f, Storey, -0.5f), 40f);
            Monstera(room, new Vector3(-0.1f, Storey, -0.72f));
        }

        /// <summary>Soubassement de pierre.</summary>
        private void BuildBase(GameObject parent) => BuildSkirting(parent, 0.95f, 0.03f, Stone);

        /// <summary>Veilleuse sous l'étage, toujours allumée : les serveurs restent visibles.</summary>
        private void BuildBaseLight(GameObject parent, Vector3 place)
        {
            GameObject lamp = Group(parent, "Veilleuse", place);
            Box(lamp, "Reglette", new Vector3(1.4f, 0.03f, 0.06f), new Vector3(0f, Storey - 0.22f - place.y, 0f), _art.Emissive("Veilleuse_Refuge", new Color32(255, 214, 160, 255), 2f), 0f).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PointLight(lamp, "Lumiere", Vector3.zero, new Color(1f, 0.86f, 0.68f), 3f, 6.5f, false);
        }

        private void BuildTrusses(GameObject parent)
        {
            var wood = new List<Block>();
            foreach (float z in new[] { -2.1f, 0.4f, 2.9f })
            {
                wood.Add(new Block(new Vector3(HalfX * 2f, 0.2f, 0.16f), new Vector3(0f, Height - 0.42f, z)));
                foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) wood.Add(new Block(new Vector3(0.14f, 0.34f, 0.14f), new Vector3(x, Height - 0.16f, z)));
            }
            for (int i = -3; i <= 3; i++) wood.Add(new Block(new Vector3(0.12f, 0.16f, HalfZ * 2f), new Vector3(i * 1.7f, Height - 0.08f, 0f)));
            Part(parent, "Charpente", Blocks("Refuge_Charpente", 0.008f, wood.ToArray()), Vector3.zero, Timber);
        }
    }

    /// <summary>Observatoire : le sommet du jeu. Serveurs en bas, atelier et PC au premier, chambre sous la coupole au second. Un ascenseur relie les trois.</summary>
    internal sealed class ObservatoryBuilder : MountainInteriorBuilder
    {
        private const float Storey = 3.3f, Top = 6.6f, RoomX = 1.7f, LiftX = 5.8f, LiftZ = -0.7f, Edge = -1.7f, StairsX = -5.6f, StairsStart = -3.7f, StairsEnd = 0.8f, DomeX = -1.6f, DomeZ = 0.3f;
        private static readonly Opening s_balcony = new Opening(5.2f, 2.4f, Storey, Storey + 2.5f), s_terrace = new Opening(3.4f, 3.6f, Top, Top + 2.6f);
        private static readonly Opening[] Front = { new Opening(-2f, 7f, 0.12f, 3f), new Opening(-2f, 7f, 3.6f, 6f), new Opening(-2f, 7f, 6.9f, 9.3f), new Opening(4.1f, 3.2f, 3.6f, 6f), new Opening(4.1f, 3.2f, 6.9f, 9.3f) }, Back = { new Opening(-3f, 5.2f, 4.25f, 6f), new Opening(1.8f, 3.2f, 4.25f, 6f), new Opening(-3f, 5.2f, 7.55f, 9.3f), s_balcony, s_terrace };

        public ObservatoryBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside) : base(art, products, hardware, outside, new BuildingPlan
        {
            Premises = Premises.Observatory, Name = "Observatoire", FileName = "Observatoire", HalfX = 6.6f, HalfZ = 5.5f, Height = 9.9f, Balconies = new[] { new Balcony(Storey, 12.6f, 2.2f), new Balcony(Top, 12.6f, 2.2f) }, Storey = Storey, TopStorey = Top, RoomX = RoomX, Style = FacadeStyle.Observatory, FrontWindows = Front, Back = Back
        }) { }

        protected override void Furnish(GameObject room, GameObject corner)
        {
            GameObject structure = Group(room, "Structure");
            Material tiles = _art.Lit("Dalle_Observatoire", new Color32(70, 78, 96, 255), 0.6f), walls = _art.Lit("Mur_Observatoire", new Color32(38, 46, 66, 255), 0.3f), ceiling = _art.Lit("Plafond_Observatoire", new Color32(20, 25, 40, 255), 0.25f);
            BuildShell(structure, tiles, SoundId.PasDur, walls, walls, ceiling);
            BuildSkirting(structure, 0.12f, 0.016f, _metal);
            for (int i = 0; i < Front.Length; i++) BuildGlazing(structure, "Facade_Observatoire_" + (i + 1), Front[i], -HalfZ - 0.08f, i < 3 ? 5 : 2, _black);
            for (int i = 0; i < 3; i++) BuildGlazing(structure, "Fenetre_Vallee_Observatoire_" + (i + 1), Back[i], HalfZ + 0.08f, i == 1 ? 3 : 4, _black);
            BuildBay(structure, "Observatoire_Etage", s_balcony, EnergyCatalog.UpperBayId, "la baie du balcon", _black, new Color32(56, 70, 104, 255));
            BuildBay(structure, "Observatoire_Second", s_terrace, EnergyCatalog.TopBayId, "la baie de la chambre", _black, new Color32(56, 70, 104, 255));
            BuildLines(structure);

            var floors = new UpperFloorBuilder(_art);
            var shape = new UpperFloorBuilder.Shape
            {
                Name = "Observatoire", HalfX = HalfX, HalfZ = HalfZ, Height = Storey, RoomX = RoomX, Shaft = (LiftX - ElevatorBuilder.Half, LiftZ - ElevatorBuilder.Half, LiftZ + ElevatorBuilder.Half), Edge = Edge, StairsX = StairsX, StairsStart = StairsStart, StairsEnd = StairsEnd, Posts = new[] { -5.48f, -1.4f, 2.4f, 6.46f }, Footstep = SoundId.PasDur,
                Floor = tiles, Steel = _art.Lit("Poutre_Centre", new Color32(38, 44, 56, 255), 0.45f, 0.5f), Tread = _art.Lit("Marche_Centre", new Color32(176, 182, 192, 255), 0.5f, 0.6f), Rail = _art.Lit("Outil_Chrome", new Color32(190, 194, 198, 255), 0.7f, 0.9f),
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
            for (int i = 0; i < 6; i++) PcSocket(sockets, "nord-" + (i + 1), new Vector3(-5.1f + i * 1.6f, outlet, HalfZ), 0f);
            for (int i = 0; i < 3; i++) PcSocket(sockets, "est-" + (i + 1), new Vector3(HalfX, outlet, 3.5f - i * 1.2f), 90f);
            PcSocket(sockets, "ouest-1", new Vector3(-HalfX, outlet, 3.6f), -90f);
            PcSocket(sockets, "ouest-2", new Vector3(-HalfX, outlet, 2.3f), -90f);
            BuildIsland(Group(room, "Borne_Centre", new Vector3(2.6f, Storey, 1.4f)), "borne-centre", 1, 3, 4, 6);
            BuildIsland(Group(room, "Borne_Sud", new Vector3(1.6f, Storey, -0.7f)), "borne-sud", 7, 8, 9, 10);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Nord", new Vector3(-0.9f, box, HalfZ)), "box-nord", 0.65f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Est", new Vector3(HalfX, box, 1.8f), 90f), "box-est", 0.65f);
            // Deux prises dans la chambre, pour garder un PC près de soi
            PcSocket(sockets, "chambre-1", new Vector3(-HalfX, Top + 0.3f, 2.6f), -90f);
            PcSocket(sockets, "chambre-2", new Vector3(-HalfX, Top + 0.3f, 1.2f), -90f);
            _hardware.BuildInternetBox(Group(sockets, "Repeteur_Chambre", new Vector3(-HalfX, Top + 0.62f, 1.9f), -90f), "box-chambre", 0.65f);

            const float high = 9.35f, middle = 6.0f, low = 2.76f;
            CeilingTubes(room, corner, 2.2f, 5f, 9f, new Color(0.84f, 0.9f, 1f), new Vector3(3.6f, high, -2.4f), new Vector3(3.6f, middle, -2.6f), new Vector3(3.8f, high, 2.8f), new Vector3(3.8f, middle, 2.6f), new Vector3(-0.6f, middle, 2.6f), new Vector3(-4.2f, middle, 1.6f),
                new Vector3(-3.4f, low, 1.9f), new Vector3(0f, low, 1.9f), new Vector3(3.6f, low, 1.9f), new Vector3(3.6f, low, -3.1f));
            BuildLounge(room, new Vector3(HalfX - 0.24f, Top, 3.1f), 90f, new Color32(60, 74, 112, 255));
            Bookcase(room, new Vector3(-HalfX + 0.17f, Top, -2.2f), -90f);
            Bookcase(room, new Vector3(-HalfX + 0.17f, Top, -3.35f), -90f);
            Armchair(room, new Vector3(-4.3f, Top, -3.5f), 120f);
            FloorLamp(room, new Vector3(-5.1f, Top, -4.6f), 40f);
            Monstera(room, new Vector3(-6.15f, Top, 5.05f));
            Monstera(room, new Vector3(6.15f, Top, 5.05f), 70f);
            new WorkshopBuilder(_art, _products, _hardware.Models, _outside.Avatar).Build(room, PremisesCatalog.Get(Premises), Storey, RoomX, HalfX, HalfZ, Edge, new Vector3(LiftX, Storey, LiftZ));
            BuildDome(Group(room, "Coupole", new Vector3(DomeX, 0f, DomeZ)));
        }

        /// <summary>Filets de lumière cyan au sommet des murs et au bord de l'étage.</summary>
        private void BuildLines(GameObject parent)
        {
            const float depth = 0.03f;
            var lines = new List<Block>();
            foreach (float y in new[] { Storey - 0.27f, Top - 0.27f, Height - 0.16f })
            {
                lines.Add(new Block(new Vector3(HalfX * 2f, 0.022f, depth), new Vector3(0f, y, HalfZ - depth / 2f)));
                foreach (float side in new[] { 1f, -1f }) lines.Add(new Block(new Vector3(depth, 0.022f, HalfZ * 2f), new Vector3(side * (HalfX - depth / 2f), y, 0f)));
            }
            lines.Add(new Block(new Vector3(RoomX - StairsX, 0.03f, 0.012f), new Vector3((RoomX + StairsX) / 2f, Storey - 0.1f, Edge - 0.02f)));
            Part(parent, "Lignes", Blocks("Observatoire_Lignes", 0f, lines.ToArray()), Vector3.zero, _art.Emissive("Ligne_Cyan", new Color32(70, 226, 236, 255), 2.2f)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Le ciel étoilé vu par la coupole, et le télescope posé au milieu du second étage.</summary>
        private void BuildDome(GameObject dome)
        {
            const float radius = 2.5f;
            float y = Height - 0.012f;
            Part(dome, "Ciel", Lathe("Coupole_Ciel", 72, new Vector2(radius, 0f), new Vector2(0f, 0f)), new Vector3(0f, y, 0f), _art.Emissive("Coupole_Nuit", new Color32(16, 30, 74, 255), 0.9f));
            var random = new System.Random(21);
            var stars = new List<Block>();
            for (int i = 0; i < 260; i++)
            {
                float turn = (float)random.NextDouble() * Mathf.PI * 2f, away = Mathf.Sqrt((float)random.NextDouble()) * (radius - 0.1f), size = 0.008f + 0.022f * Mathf.Pow((float)random.NextDouble(), 5f);
                stars.Add(new Block(new Vector3(size, 0.004f, size), new Vector3(Mathf.Cos(turn) * away, y - 0.004f, Mathf.Sin(turn) * away)));
            }
            Part(dome, "Etoiles", Blocks("Coupole_Etoiles", 0f, stars.ToArray()), Vector3.zero, _art.Emissive("Coupole_Etoile", new Color32(226, 238, 255, 255), 4f)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(dome, "Couronne", Lathe("Coupole_Couronne", 72, new Vector2(radius - 0.02f, 0f), new Vector2(radius - 0.02f, -0.14f), new Vector2(radius + 0.14f, -0.14f), new Vector2(radius + 0.16f, 0f)), new Vector3(0f, Height, 0f), _metal);
            PointLight(dome, "Lueur", new Vector3(0f, Height - 0.9f, 0f), new Color(0.45f, 0.62f, 1f), 2.6f, 6f, false);

            GameObject scope = Group(dome, "Telescope", new Vector3(0f, Top, 0f), 24f);
            Part(scope, "Pied", Lathe("Telescope_Pied", 48, new Vector2(0f, 0.95f), new Vector2(0.2f, 0.95f), new Vector2(0.22f, 0.9f), new Vector2(0.2f, 0.12f), new Vector2(0.42f, 0.08f), new Vector2(0.44f, 0f)), Vector3.zero, _black);
            Part(scope, "Fourche", Blocks("Telescope_Fourche", 0.012f, new Block(new Vector3(0.66f, 0.1f, 0.3f), new Vector3(0f, 1f, 0f)), new Block(new Vector3(0.09f, 0.6f, 0.26f), new Vector3(-0.31f, 1.3f, 0f)), new Block(new Vector3(0.09f, 0.6f, 0.26f), new Vector3(0.31f, 1.3f, 0f))), Vector3.zero, _metal);
            GameObject tube = Group(scope, "Tube", new Vector3(0f, 1.48f, 0f));
            tube.transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            void Along(string name, float from, float to, float r, Material material) => Part(tube, name, Lathe("Telescope_" + name, 48, new Vector2(0f, to), new Vector2(r, to), new Vector2(r, from), new Vector2(0f, from)), Vector3.zero, material).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Along("Corps", -0.55f, 0.95f, 0.235f, _white);
            Along("Bague", 0.95f, 1.02f, 0.255f, _black);
            Along("Collier", -0.08f, 0.08f, 0.25f, _metal);
            Along("Lentille", 1.02f, 1.024f, 0.2f, _products.Material("VitreDome"));
            Along("Oculaire", -0.82f, -0.55f, 0.055f, _black);
            Collider(scope, new Vector3(0.8f, 2.1f, 0.8f), new Vector3(0f, 1.05f, 0f));
        }
    }
}
