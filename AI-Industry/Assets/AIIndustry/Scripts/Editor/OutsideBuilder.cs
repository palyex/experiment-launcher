using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit l'extérieur. Chaque local a son terrain (murs, parking, livraisons), qui fait partie de son espace ;
    /// la route et les autres terrains forment le quartier, commun à tous. Une route est-ouest passe devant
    /// les terrains : trois au nord, trois au sud, qui se font face. Maisons, arbres, voitures et mobilier
    /// viennent de Blender (Outils/blender/exterieur.py).
    /// </summary>
    internal sealed partial class OutsideBuilder : SceneBuilder
    {
        private const float Ground = -0.06f, PlotWidth = 14f, PlotFront = -8.6f, RoadNear = -10.4f, RoadFar = -16.4f, RoadCenter = -13.4f;

        /// <summary>Boucle du quartier : deux rues de traverse mènent à l'avenue des magasins. « Bend » est leur milieu, en x.</summary>
        private const float Bend = 53f, HalfRoad = 3f, Walk = 1.8f, Avenue = 41f, LotFront = Avenue + HalfRoad + Walk;
        private const float LimitX = Bend + HalfRoad + Walk + 0.5f, LimitNorth = 60f, LimitSouth = -88f;

        /// <summary>Partie plate du quartier. Autour commencent les collines (LandscapeBuilder).</summary>
        private const float TownX = 84f, TownNorth = 142f, TownSouth = -120f;

        /// <summary>Milieu de la piste de l'aérodrome, au sud du quartier, et passage qui y mène entre deux maisons.</summary>
        public const float AirfieldZ = -107f;
        private const float AirfieldGate = 6.4f;

        /// <summary>La chaussée est plus basse que les trottoirs.</summary>
        private const float RoadTop = Ground - 0.11f;

        private readonly Material _asphalt, _grass, _concrete, _pavers, _facade, _trim, _roof, _paint, _orange, _glass;
        private readonly HardwareBuilder _hardware;
        private readonly ProductBuilder _products;
        private readonly List<Object> _nightLights = new List<Object>();
        private readonly List<Bounds> _roofs = new List<Bounds>();

        private readonly AvatarView _avatar;

        /// <summary>Prefab d'un personnage habillable.</summary>
        public AvatarView Avatar => _avatar;
        public HardwareBuilder Hardware => _hardware;

        public OutsideBuilder(ArtLibrary art, HardwareBuilder hardware, ProductBuilder products, AvatarView avatar) : base(art)
        {
            _avatar = avatar;
            _hardware = hardware;
            _products = products;
            _asphalt = Textured("Bitume", new Color32(196, 198, 204, 255), 0.12f, 0.3f);
            _grass = Textured("Gazon", new Color32(212, 226, 190, 255), 0.03f, 0.25f, "Herbe");
            _concrete = Textured("Beton", new Color32(226, 224, 218, 255), 0.1f, 0.4f);
            _pavers = Textured("Trottoir", new Color32(224, 222, 216, 255), 0.1f, 0.4f);
            _facade = Textured("Enduit", new Color32(232, 220, 196, 255), 0.08f, 0.4f, "Facade");
            _trim = art.Lit("Facade_Bandeau", new Color32(62, 72, 80, 255), 0.35f);
            _roof = art.Lit("Toiture", new Color32(92, 92, 96, 255), 0.1f);
            _paint = art.Lit("Peinture_Sol", new Color32(214, 212, 204, 255), 0.15f);
            _orange = art.Lit("Peinture_Sol_Orange", new Color32(232, 148, 56, 255), 0.15f);
            _glass = art.Lit("Vitrage_Exterieur", new Color32(58, 72, 84, 255), 0.85f);
        }

        public Material Textured(string image, Color32 tint, float smoothness, float tiling, string name = null) =>
            _art.Lit(name ?? image, tint, smoothness, 0f, "Ext_" + image, "Ext_" + image + "_Normales", 1f, tiling);

        /// <summary>Pose un modèle fait dans Blender. « width » l'étire dans sa longueur.</summary>
        public Transform Model(string id, GameObject parent, Vector3 position, float yaw = 0f, float scale = 1f, float width = 1f)
        {
            ProductModel model = _products.Place("rue-" + id, parent);
            Transform item = model.transform;
            Object.DestroyImmediate(model); // simple décor : rien à animer
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            item.localScale = new Vector3(scale * width, scale, scale);
            return item;
        }

        public static void HideFarAway(Transform item, float screenShare)
        {
            var group = item.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(screenShare, item.GetComponentsInChildren<Renderer>()) });
            group.RecalculateBounds();
        }

        // ---------- Terrain d'un local ----------

        /// <summary>
        /// Coque du bâtiment et parking, toujours visibles. Selon que le joueur y habite ou non s'ajoutent
        /// les livraisons et les camionnettes, ou des ouvertures fermées et une pancarte.
        /// </summary>
        public void BuildPlot(GameObject space, GameObject occupied, GameObject vacant, BuildingPlan plan)
        {
            var toFront = new Vector3(0f, 0f, -BuildingPlan.FrontWall - plan.HalfZ);
            BuildShell(Group(space, "Batiment", toFront), plan);
            BuildYard(Group(space, "Parking", toFront), plan);
            if (plan.IsSnowy) BuildSnowGarden(Group(space, "Jardin", toFront), plan);
            else if (plan.IsTropical) BuildTropicalGarden(Group(space, "Jardin", toFront), plan);
            else BuildGarden(Group(space, "Jardin", toFront), plan);
            BuildClosedOpenings(Group(vacant, "Ouvertures", toFront), plan);

            BuildStatue(Group(occupied, "Statue", toFront + new Vector3(YardLeft(plan) - 1.5f, Ground, PlotFront + 1.6f)));

            GameObject services = Group(occupied, "Services", toFront);
            BuildDeliveryZone(Group(services, "Livraisons", new Vector3(1.05f + plan.Shift, Ground + 0.005f, -3.9f)));
            BuildTrash(Group(services, "Bac_A_Cartons", new Vector3(0.62f + plan.Shift, Ground + 0.005f, -2.52f)));
            BuildVan<DeliveryVan>(Group(services, "Camionnette"), "Camion de livraison", 1.2f + plan.Shift, ("Flash Colis", "livreur-1", 2.65f, 0.38f), ("Cargo 24", "livreur-2", 2.65f, 0.38f), ("Colis Verts", "livreur-3", 2.35f, 0.4f), ("Pixel Express", "livreur-4", 2.65f, 0.38f), ("Vroum", "livreur-5", 1.05f, 0.29f));
            BuildVan<ElectricianVan>(Group(services, "Camionnette_Electricien"), "Camion de l'électricien", 6.6f + plan.Shift, ("Volt & Fils", "fourgon-electricien", 2.65f, 0.38f));
            services.transform.Find("Camionnette_Electricien").GetComponent<ElectricianVan>().Set("waitSeconds", 11f); // le temps qu'il revienne à pied
            BuildVan<CarpenterVan>(Group(services, "Camionnette_Menuisier"), "Camion du menuisier", 12f + plan.Shift, ("Émile Bois", "fourgon-menuisier", 2.65f, 0.38f));
        }

        /// <summary>Socle et statue du joueur, cachés tant qu'il ne l'a pas gagnée.</summary>
        private void BuildStatue(GameObject parent)
        {
            GameObject content = Group(parent, "Contenu");
            Box(content, "Marche", new Vector3(1.15f, 0.12f, 1.15f), new Vector3(0f, 0.06f, 0f), _concrete, 0.015f, true);
            Box(content, "Socle", new Vector3(0.86f, 0.5f, 0.86f), new Vector3(0f, 0.37f, 0f), _art.Lit("Marbre", new Color32(58, 62, 72, 255), 0.75f), 0.02f, true);
            Box(content, "Corniche", new Vector3(0.96f, 0.07f, 0.96f), new Vector3(0f, 0.655f, 0f), _concrete, 0.015f, true);
            var figure = (AvatarView)PrefabUtility.InstantiatePrefab(_avatar, content.transform);
            figure.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.69f, 0f), Quaternion.Euler(0f, 180f, 0f));
            parent.AddComponent<StatueView>().Set("avatar", figure).Set("gold", _art.Lit("Statue_Or", new Color32(232, 176, 72, 255), 0.72f, 0.9f)).Set("content", content);
            content.SetActive(false);
        }

        /// <summary>Confie au local ses lampes de dehors et ses toits : ils le suivent quand il change de terrain.</summary>
        public void Entrust(PlayerSpaceView space)
        {
            foreach (Object item in _nightLights) ((Light)item).enabled = false;
            space.Set("nightLights", _nightLights.ToArray()).DefineRoofs(_roofs.ToArray());
            _nightLights.Clear();
            _roofs.Clear();
        }

        private Material FacadeOf(BuildingPlan plan)
        {
            switch (plan.Style)
            {
                case FacadeStyle.Brick: return Textured("Brique", Color.white, 0.08f, 1.05f, "Facade_Brique");
                case FacadeStyle.Steel: return Textured("Bardage", new Color32(150, 164, 176, 255), 0.45f, 0.5f, "Facade_Bardage");
                case FacadeStyle.Glass: return Textured("Bardage", new Color32(58, 66, 78, 255), 0.45f, 0.5f, "Facade_Sombre");
                case FacadeStyle.SmallChalet: return Textured("Planches", new Color32(196, 128, 78, 255), 0.12f, 0.5f, "Facade_Chalet");
                case FacadeStyle.LargeChalet: return _art.Lit("Facade_Grand_Chalet", new Color32(242, 234, 218, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.5f, tiling: 1.2f);
                case FacadeStyle.Refuge: return Textured("Bardage", new Color32(92, 70, 56, 255), 0.3f, 0.5f, "Facade_Refuge");
                case FacadeStyle.Observatory: return Textured("Bardage", new Color32(74, 84, 100, 255), 0.45f, 0.5f, "Facade_Observatoire");
                case FacadeStyle.SmallVilla: return Textured("Enduit", new Color32(250, 244, 230, 255), 0.08f, 0.4f, "Facade_Villa");
                case FacadeStyle.LargeVilla: return Textured("Enduit", new Color32(246, 214, 186, 255), 0.08f, 0.4f, "Facade_Grande_Villa");
                case FacadeStyle.Marina: return Textured("PlanchesBlanches", new Color32(206, 232, 234, 255), 0.12f, 0.5f, "Facade_Marina");
                case FacadeStyle.LagoonPalace: return Textured("Enduit", new Color32(252, 250, 244, 255), 0.14f, 0.4f, "Facade_Palais");
                default: return _facade;
            }
        }

        private static string RoofOf(FacadeStyle style)
        {
            switch (style)
            {
                case FacadeStyle.Plaster: return "chez-soi";
                case FacadeStyle.Brick: return "toit-garage";
                case FacadeStyle.Steel: return "toit-entrepot";
                case FacadeStyle.Glass: return "toit-centre";
                case FacadeStyle.SmallChalet: return "toit-petit-chalet";
                case FacadeStyle.LargeChalet: return "toit-grand-chalet";
                case FacadeStyle.Refuge: return "toit-refuge";
                case FacadeStyle.SmallVilla: return "toit-petite-villa";
                case FacadeStyle.LargeVilla: return "toit-grande-villa";
                case FacadeStyle.Marina: return "toit-marina";
                case FacadeStyle.LagoonPalace: return "toit-palais";
                default: return "toit-observatoire";
            }
        }

        private void BuildShell(GameObject house, BuildingPlan plan)
        {
            const float skin = 0.05f, bottom = Ground - 0.04f, front = BuildingPlan.FrontWall - BuildingPlan.Wall;
            float halfX = plan.HalfX + BuildingPlan.Wall, back = BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall, top = plan.Height + 0.28f;
            float depth = back - front, middle = (back + front) / 2f, height = top - bottom, midY = (top + bottom) / 2f;
            Material facade = FacadeOf(plan);
            foreach (float side in new[] { 1f, -1f })
                Box(house, side > 0f ? "Facade_Est" : "Facade_Ouest", new Vector3(skin, height, depth + skin * 2f), new Vector3(side * (halfX + skin / 2f), midY, middle), facade, 0f, true, true);
            PiercedWall(house, "Facade_Nord", back + skin / 2f, skin, halfX, bottom, top, plan.Storeys, facade, plan.Back);
            PiercedWall(house, "Facade_Sud", front - skin / 2f, skin, halfX, bottom, top, plan.Storeys, facade, plan.Front);
            // Une dalle ferme le bâtiment à la lumière ; la vraie toiture se pose dessus.
            Box(house, "Dalle", new Vector3(halfX * 2f, 0.12f, depth), new Vector3(0f, top - 0.06f, middle), _roof, 0f, true);
            string roof = RoofOf(plan.Style);
            bool isShifted = plan.Storey > 0f && !plan.IsSnowy && !plan.IsTropical; // les toits de la ville sont dessinés pour des bâtiments sans étage
            Model(roof, house, new Vector3(0f, isShifted ? plan.Height - (plan.Style == FacadeStyle.Steel ? 4.2f : 3.6f) : plan.TopStorey > 0f && plan.IsSnowy ? plan.TopStorey - plan.Storey : 0f, 0f)); // ceux de la montagne, pour un seul étage
            Shelter(plan, new Vector3(-halfX - 0.3f, -1f, front - 0.3f), new Vector3(halfX + 0.3f, top + 0.1f, back + 0.3f));
            foreach (Balcony balcony in plan.Balconies) BuildBalcony(house, plan, balcony, back);
            if (plan.Style == FacadeStyle.Plaster)
            {
                // L'aile de la maison, où l'on n'entre pas
                Collider(house, new Vector3(4f, 3f, 3.7f), new Vector3(-4.42f, 1.4f, 0.28f));
                Shelter(plan, new Vector3(-6.6f, -1f, -2.3f), new Vector3(-2.3f, top + 0.1f, 2.3f));
            }

            float door = plan.Door.Center, outside = front - skin;
            Part(house, "Tour_Porte", Blocks("Maison_Tour_Porte", 0.004f,
                new Block(new Vector3(0.09f, 2.16f, 0.03f), new Vector3(-0.475f, 1.05f, 0f)), new Block(new Vector3(0.09f, 2.16f, 0.03f), new Vector3(0.475f, 1.05f, 0f)),
                new Block(new Vector3(1.04f, 0.09f, 0.03f), new Vector3(0f, 2.105f, 0f))), new Vector3(door, 0f, outside - 0.01f), _trim);
            if (plan.Style != FacadeStyle.Plaster) Box(house, "Auvent", new Vector3(1.5f, 0.06f, 0.7f), new Vector3(door, 2.3f, outside - 0.33f), _trim, 0.006f);
            Surface(Box(house, "Seuil", new Vector3(1.2f, 0.06f, 0.5f), new Vector3(door, -0.03f, front - 0.06f), _concrete, 0.004f, true), SoundId.PasDur);
            GameObject lamp = Group(house, "Applique", new Vector3(door + 0.72f, 1.92f, outside));
            Part(lamp, "Monture", Blocks("Applique_Monture", 0.004f, new Block(new Vector3(0.09f, 0.18f, 0.025f), new Vector3(0f, 0f, -0.0125f)), new Block(new Vector3(0.13f, 0.02f, 0.13f), new Vector3(0f, 0.1f, -0.085f)),
                new Block(new Vector3(0.1f, 0.016f, 0.1f), new Vector3(0f, -0.095f, -0.085f))), Vector3.zero, _black);
            Part(lamp, "Verre", Lathe("Applique_Verre", 20, new Vector2(0f, 0.09f), new Vector2(0.042f, 0.085f), new Vector2(0.042f, -0.085f), new Vector2(0f, -0.09f)), new Vector3(0f, 0f, -0.085f), _products.Material("Lanterne"));
            _nightLights.Add(PointLight(lamp, "Lumiere", new Vector3(0f, -0.05f, -0.3f), new Color(1f, 0.76f, 0.48f), 1.1f, 6f, false));
            if (!(plan.Gate is Opening gate)) return;
            Part(house, "Tour_Portail", Blocks(plan.FileName + "_Tour_Portail", 0.004f,
                new Block(new Vector3(0.1f, gate.Top + 0.1f, 0.03f), new Vector3(gate.Left - 0.05f, gate.Top / 2f, 0f)), new Block(new Vector3(0.1f, gate.Top + 0.1f, 0.03f), new Vector3(gate.Right + 0.05f, gate.Top / 2f, 0f)),
                new Block(new Vector3(gate.Width + 0.2f, 0.12f, 0.03f), new Vector3(gate.Center, gate.Top + 0.06f, 0f))), new Vector3(0f, 0f, outside - 0.01f), _trim);
            Surface(Box(house, "Seuil_Portail", new Vector3(gate.Width, 0.05f, 0.34f), new Vector3(gate.Center, -0.026f, front + 0.06f), _concrete, 0f, true), SoundId.PasDur);
        }

        private const float ParkingZ = -5.9f;

        /// <summary>À droite des livraisons si le parking est assez large, sinon devant le portail ou les fenêtres.</summary>
        private static float ParkingX(BuildingPlan plan) => plan.Shift + 5.1f < YardRight(plan) ? plan.Shift + 3.9f : plan.Gate is Opening gate ? gate.Center : YardLeft(plan) + 1.5f;

        /// <summary>Où arrive le véhicule, nez vers la rue, dans le repère du local.</summary>
        public static Transform BuildParking(GameObject space, BuildingPlan plan) =>
            Group(space, "Place_Vehicule", new Vector3(ParkingX(plan), Ground, ParkingZ - BuildingPlan.FrontWall - plan.HalfZ), 180f).transform;

        private static float YardLeft(BuildingPlan plan) => Mathf.Min(plan.Shift - 2f, plan.Gate is Opening gate ? gate.Left - 0.4f : 10f, plan.FrontWindows.Length > 0 ? -2f : 10f);
        private static float YardRight(BuildingPlan plan) => Mathf.Min(6.55f, plan.Shift + 5.2f);

        /// <summary>Retient l'emprise d'un toit, dans le repère du local : il n'y pleut pas.</summary>
        private void Shelter(BuildingPlan plan, Vector3 min, Vector3 max)
        {
            _roofs.Add(new Bounds((min + max) / 2f - new Vector3(0f, 0f, BuildingPlan.FrontWall + plan.HalfZ), max - min));
        }

        /// <summary>Devant de la maison : clôture, boîte aux lettres, massifs, arbre et herbe.</summary>
        private void BuildGarden(GameObject garden, BuildingPlan plan)
        {
            float left = YardLeft(plan), right = YardRight(plan), seed = plan.HalfX * 37f;
            bool home = plan.Style == FacadeStyle.Plaster || plan.Style == FacadeStyle.Brick;
            float wall = plan.Style == FacadeStyle.Plaster ? -1.55f : -2.11f;
            MailBox(garden, new Vector3(left - 0.32f, Ground, PlotFront + 0.35f));
            float room = left - 0.7f + 6.6f;
            if (room > 1f)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(room / 2f));
                float length = room / count;
                for (int i = 0; i < count; i++)
                    if (home) GardenFence(garden, new Vector3(-6.6f + (i + 0.5f) * length, Ground, PlotFront + 0.15f), length / 2f);
                    else Model("haie", garden, new Vector3(-6.6f + (i + 0.5f) * length, Ground, PlotFront + 0.4f), i % 2 * 180f, 0.7f, length / 1.4f);
                if (!home) Collider(garden, new Vector3(room, 2f, 0.12f), new Vector3(left - 0.7f - room / 2f, 1f + Ground, PlotFront + 0.15f));
            }
            for (float x = -6.1f; x < left - 0.7f; x += 1.15f)
            {
                bool flowers = Mathf.Repeat(x * 7.3f + seed, 2f) > 1.2f;
                Model(flowers ? "fleurs" : Mathf.Repeat(x * 3.1f, 1f) > 0.5f ? "buisson-1" : "buisson-2", garden, new Vector3(x, Ground, wall - 0.65f), x * 97f, flowers ? 0.7f : 0.85f);
            }
            if (left > -4.5f)
            {
                Tree(garden, plan.Style == FacadeStyle.Plaster ? 1 : 3, new Vector3(-5f, 0f, -5.6f), seed, 0.8f);
                Model("fleurs", garden, new Vector3(-5f, Ground, -5.6f), seed, 0.75f);
            }
            if (plan.Style == FacadeStyle.Plaster) Lawn(garden, new Rect(-6.6f, 2.6f, 13f, 5.8f), 5f); // derrière la maison
            Lawn(garden, new Rect(-6.6f, PlotFront + 0.4f, left + 6.4f, wall - PlotFront - 1.2f), seed);
            Lawn(garden, new Rect(right + 0.1f, PlotFront + 0.4f, 6.6f - right, 6f), seed);
        }

        /// <summary>Devant d'un local de montagne : sapins, muret, lanterne et bois, rien qui pousse.</summary>
        private void BuildSnowGarden(GameObject garden, BuildingPlan plan)
        {
            float left = YardLeft(plan), right = YardRight(plan), seed = plan.HalfX * 37f;
            MailBox(garden, new Vector3(left - 0.32f, Ground, PlotFront + 0.35f));
            Transform lantern = Model("lanterne", garden, new Vector3(Mathf.Min(right + 0.35f, 6.5f), Ground, PlotFront + 0.5f), seed);
            Collider(lantern.gameObject, new Vector3(0.3f, 3.6f, 0.3f), new Vector3(0f, 1.8f, 0f));
            Fragile(lantern.gameObject, 5f, 0.3f, 60f);
            _nightLights.Add(PointLight(lantern.gameObject, "Lumiere", new Vector3(0f, 3.4f, 0f), new Color(1f, 0.74f, 0.44f), 5f, 11f, false));
            float room = left - 0.8f + 6.6f;
            if (room > 1f)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(room / 2.4f));
                for (int i = 0; i < count; i++) Model("muret-" + (i % 2 + 1), garden, new Vector3(-6.6f + (i + 0.5f) * room / count, Ground, PlotFront + 0.5f), 0f, 1f, room / count / 2.4f);
                Collider(garden, new Vector3(room, 0.86f, 0.5f), new Vector3(left - 0.8f - room / 2f, 0.43f + Ground, PlotFront + 0.5f));
            }
            if (left > -4.4f)
            {
                Transform tree = Model("sapin-neige-3", garden, new Vector3(-5.3f, Ground, -5.4f), seed, 0.72f);
                Collider(tree.gameObject, new Vector3(0.6f, 3f, 0.6f), new Vector3(0f, 1.5f, 0f));
            }
            if (left > -3f)
            {
                GameObject snowman = Model("bonhomme", garden, new Vector3(-3.4f, Ground, -4.4f), 24f).gameObject;
                Collider(snowman, new Vector3(0.9f, 1.9f, 0.9f), new Vector3(0f, 0.95f, 0f));
                Fragile(snowman, 2.5f, 0.1f, 40f);
            }
        }

        /// <summary>Touffes d'herbe sur une pelouse, visibles de près seulement.</summary>
        private void Lawn(GameObject parent, Rect area, float seed)
        {
            const float step = 1.7f;
            for (float x = area.xMin + step / 2f; x < area.xMax + 0.2f; x += step)
                for (float z = area.yMin + step / 2f; z < area.yMax + 0.2f; z += step)
                {
                    float chance = Mathf.Repeat(Mathf.Sin(x * 12.9f + z * 78.2f + seed) * 437.5f, 1f);
                    var foot = new Vector3(Mathf.Min(x, area.xMax - 0.6f), Ground, Mathf.Min(z, area.yMax - 0.6f));
                    HideFarAway(Model(chance < 0.12f ? "herbe-haute" : "herbe", parent, foot, chance * 360f, 0.85f + chance * 0.3f), 0.02f);
                }
        }

        private void Tree(GameObject parent, int kind, Vector3 foot, float yaw, float scale)
        {
            Transform tree = Model("arbre-" + kind, parent, new Vector3(foot.x, Ground, foot.z), yaw, scale);
            Collider(tree.gameObject, new Vector3(0.34f, 2.4f, 0.34f), new Vector3(0f, 1.2f, 0f));
        }

        /// <summary>Neige tassée des cours et des trottoirs de montagne.</summary>
        public Material PackedSnow => Textured("NeigeTassee", new Color32(242, 246, 255, 255), 0.22f, 0.45f, "Neige_Tassee");

        /// <summary>Bitume salé et blanchi des routes de montagne.</summary>
        public Material FrostedRoad => Textured("RouteNeige", new Color32(206, 214, 232, 255), 0.42f, 0.3f, "Route_Givree");

        private void BuildYard(GameObject yard, BuildingPlan plan)
        {
            const float front = BuildingPlan.FrontWall - BuildingPlan.Wall, depth = front - PlotFront;
            float left = YardLeft(plan), right = YardRight(plan), width = right - left;
            Surface(Box(yard, "Sol", new Vector3(width, 0.1f, depth), new Vector3((left + right) / 2f, Ground - 0.045f, PlotFront + depth / 2f), plan.IsSnowy ? PackedSnow : plan.IsTropical ? Textured("Corail", new Color32(244, 236, 222, 255), 0.15f, 0.35f, "Trottoir_Corail") : _concrete, 0f, true), plan.IsSnowy ? SoundId.PasNeige : SoundId.PasDur);
            var joints = new List<Block>();
            for (int i = 1; i < 4; i++) joints.Add(new Block(new Vector3(width, 0.002f, 0.015f), new Vector3((left + right) / 2f, Ground + 0.0055f, front - i * depth / 4f)));
            if (!plan.IsSnowy) Part(yard, "Joints", Blocks(plan.FileName + "_Parking_Joints", 0f, joints.ToArray()), Vector3.zero, _roof);
            // Place du véhicule, là où elle ne gêne pas les livraisons
            float place = ParkingX(plan);
            Part(yard, "Place", Blocks("Parking_Place", 0f,
                    new Block(new Vector3(0.1f, 0.004f, 5f), new Vector3(-1.25f, 0f, 0f)), new Block(new Vector3(0.1f, 0.004f, 5f), new Vector3(1.25f, 0f, 0f)), new Block(new Vector3(2.6f, 0.004f, 0.1f), new Vector3(0f, 0f, 2.5f))), new Vector3(place, Ground + 0.007f, ParkingZ), _paint);
        }

        /// <summary>Local inoccupé : porte close, rideau baissé et vitres sombres.</summary>
        private void BuildClosedOpenings(GameObject parent, BuildingPlan plan)
        {
            const float z = BuildingPlan.FrontWall - BuildingPlan.Wall / 2f;
            GameObject door = Box(parent, "Porte", new Vector3(plan.Door.Width, plan.Door.Top, 0.06f), new Vector3(plan.Door.Center, plan.Door.Top / 2f, z), _wood, 0.004f, true);
            string where = plan.Premises == Core.Premises.Bedroom || plan.Premises == Core.Premises.SmallChalet || plan.Premises == Core.Premises.SmallVilla ? "Votre ancien logement. Vous n'y habitez plus." : "Ce local s'achète dans l'application Immobilier, sur votre ordinateur ou votre tablette.";
            door.AddComponent<InfoInteractable>().Set("displayName", plan.Name).Set("actionText", "Regarder").Set("message", where);
            Part(door, "Poignee", Lathe("Poignee_Rosace", 24, new Vector2(0f, 0.014f), new Vector2(0.024f, 0.014f), new Vector2(0.026f, 0.01f), new Vector2(0.026f, 0f)), new Vector3(0.33f, 0f, -0.03f), _metal).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (plan.Gate is Opening gate)
            {
                var slats = new List<Block>();
                for (float y = 0.0575f; y < gate.Top; y += 0.115f) slats.Add(new Block(new Vector3(gate.Width, 0.1f, 0.02f), new Vector3(0f, y, 0f)));
                slats.Add(new Block(new Vector3(gate.Width, gate.Top, 0.008f), new Vector3(0f, gate.Top / 2f, 0.008f)));
                GameObject curtain = Part(parent, "Portail", Blocks(plan.FileName + "_Portail_Ferme", 0.003f, slats.ToArray()), new Vector3(gate.Center, 0f, z), _art.Lit("Portail_Acier", new Color32(196, 200, 204, 255), 0.45f, 0.5f));
                Collider(curtain, new Vector3(gate.Width, gate.Top, 0.05f), new Vector3(0f, gate.Top / 2f, 0f));
                curtain.AddComponent<InfoInteractable>().Set("displayName", plan.Name).Set("actionText", "Regarder").Set("message", where);
            }
            int index = 1;
            foreach (Opening window in plan.FrontWindows) Pane(parent, index++, window, z);
            foreach (Opening window in plan.Back) Pane(parent, index++, window, BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall / 2f);
        }

        private void Pane(GameObject parent, int index, Opening window, float z) =>
            Box(parent, "Vitre_" + index, new Vector3(window.Width, window.Top - window.Bottom, 0.04f), new Vector3(window.Center, (window.Top + window.Bottom) / 2f, z), _glass, 0f, true);

        private void BuildDeliveryZone(GameObject zone)
        {
            const float width = 2.4f, depth = 1.8f, line = 0.07f;
            Part(zone, "Marquage", Blocks("Livraisons_Marquage", 0f,
                new Block(new Vector3(width, 0.004f, line), new Vector3(0f, 0.002f, depth / 2f)), new Block(new Vector3(width, 0.004f, line), new Vector3(0f, 0.002f, -depth / 2f)),
                new Block(new Vector3(line, 0.004f, depth), new Vector3(width / 2f, 0.002f, 0f)), new Block(new Vector3(line, 0.004f, depth), new Vector3(-width / 2f, 0.002f, 0f))), Vector3.zero, _orange);

            for (int slot = 0; slot < Core.PlayerHardware.ParcelSlots; slot++)
            {
                // Rangée la plus proche de la porte d'abord ; du côté de la porte vers l'autre.
                int row = slot / 4, column = slot % 4;
                GameObject place = Group(zone, "Emplacement_" + (slot + 1), new Vector3((column - 1.5f) * 0.56f, 0f, (1 - row) * 0.52f), 180f + (slot * 5 % 7 - 3) * 3f);
                CartonView box = _hardware.PlaceCarton(place);
                place.AddComponent<ParcelView>().Set("displayName", "Colis").Set("slot", slot).Set("box", box).Set("body", box.gameObject.AddComponent<BoxCollider>());
            }
        }

        /// <summary>Bac de recyclage à roulettes. Son couvercle s'ouvre vers la maison.</summary>
        private void BuildTrash(GameObject trash)
        {
            const float width = 0.62f, depth = 0.52f, height = 0.86f, wall = 0.022f;
            Material body = _art.Lit("Bac_Corps", new Color32(52, 66, 74, 255), 0.42f), lidPaint = _art.Lit("Bac_Couvercle", new Color32(240, 190, 62, 255), 0.42f), dark = _art.Lit("Bac_Interieur", new Color32(18, 22, 26, 255), 0.1f);
            Part(trash, "Cuve", Blocks("Bac_Cuve", 0.012f,
                new Block(new Vector3(width, height, wall), new Vector3(0f, 0.08f + height / 2f, -depth / 2f)), new Block(new Vector3(width, height, wall), new Vector3(0f, 0.08f + height / 2f, depth / 2f)),
                new Block(new Vector3(wall, height, depth), new Vector3(-width / 2f, 0.08f + height / 2f, 0f)), new Block(new Vector3(wall, height, depth), new Vector3(width / 2f, 0.08f + height / 2f, 0f)),
                new Block(new Vector3(width, 0.03f, depth), new Vector3(0f, 0.095f, 0f)),
                new Block(new Vector3(width + 0.05f, 0.05f, 0.035f), new Vector3(0f, 0.08f + height - 0.03f, -depth / 2f - 0.012f)),
                new Block(new Vector3(0.035f, 0.05f, depth + 0.03f), new Vector3(-width / 2f - 0.012f, 0.08f + height - 0.03f, 0f)), new Block(new Vector3(0.035f, 0.05f, depth + 0.03f), new Vector3(width / 2f + 0.012f, 0.08f + height - 0.03f, 0f)),
                new Block(new Vector3(0.05f, 0.62f, 0.016f), new Vector3(-width / 2f + 0.08f, 0.46f, -depth / 2f - 0.014f)), new Block(new Vector3(0.05f, 0.62f, 0.016f), new Vector3(width / 2f - 0.08f, 0.46f, -depth / 2f - 0.014f))), Vector3.zero, body);
            Box(trash, "Fond", new Vector3(width - 0.03f, 0.01f, depth - 0.03f), new Vector3(0f, 0.36f, 0f), dark, 0f);
            GameObject hinge = Group(trash, "Charniere", new Vector3(0f, 0.08f + height + 0.012f, depth / 2f + 0.01f));
            Part(hinge, "Couvercle", Blocks("Bac_Couvercle", 0.014f,
                new Block(new Vector3(width + 0.06f, 0.03f, depth + 0.06f), new Vector3(0f, 0.012f, -depth / 2f - 0.012f)), new Block(new Vector3(width - 0.08f, 0.02f, depth - 0.1f), new Vector3(0f, 0.034f, -depth / 2f)),
                new Block(new Vector3(0.24f, 0.026f, 0.045f), new Vector3(0f, 0.012f, -depth - 0.055f))), Vector3.zero, lidPaint);
            Part(trash, "Axe", Cable("Bac_Axe", 0.012f, new Vector3(-width / 2f - 0.02f, 0.09f, depth / 2f), new Vector3(width / 2f + 0.02f, 0.09f, depth / 2f)), Vector3.zero, _metal);
            Mesh tyre = Lathe("Bac_Roue", 28, new Vector2(0f, 0.024f), new Vector2(0.06f, 0.024f), new Vector2(0.088f, 0.02f), new Vector2(0.092f, 0f), new Vector2(0.088f, -0.02f), new Vector2(0.06f, -0.024f), new Vector2(0f, -0.024f));
            foreach (float side in new[] { -1f, 1f }) Part(trash, side < 0f ? "Roue_Gauche" : "Roue_Droite", tyre, new Vector3(side * (width / 2f + 0.03f), 0.092f, depth / 2f + 0.01f), _black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Carton plié dessiné sur l'avant : on comprend ce qu'il faut y mettre.
            Material sticker = _art.Lit("Bac_Etiquette", new Color32(238, 240, 240, 255), 0.4f), print = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f);
            Box(trash, "Etiquette", new Vector3(0.26f, 0.2f, 0.004f), new Vector3(0f, 0.56f, -depth / 2f - 0.0125f), sticker, 0.001f);
            Part(trash, "Dessin", Blocks("Bac_Dessin", 0f,
                new Block(new Vector3(0.12f, 0.08f, 0.002f), new Vector3(0f, -0.018f, 0f)), new Block(new Vector3(0.055f, 0.02f, 0.002f), new Vector3(-0.045f, 0.04f, 0f)), new Block(new Vector3(0.055f, 0.02f, 0.002f), new Vector3(0.045f, 0.04f, 0f))),
                new Vector3(0f, 0.55f, -depth / 2f - 0.0155f), print);
            Collider(trash, new Vector3(width + 0.06f, 1f, depth + 0.08f), new Vector3(0f, 0.5f, 0f));
            GameObject mouth = Group(trash, "Ouverture", new Vector3(0f, 0.42f, 0f));
            trash.AddComponent<TrashView>().Set("displayName", "Bac à cartons").Set("lid", hinge.transform).Set("mouth", mouth.transform).Set("carton", _hardware.Carton);
        }

        /// <summary>Camion tourné vers +Z local, qui roule vers l'ouest sur la voie proche des terrains nord.</summary>
        private void BuildVan<T>(GameObject van, string label, float stop, params (string Company, string Model, float HalfLength, float WheelRadius)[] models) where T : ServiceVan
        {
            van.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            ServiceVan.Shape[] shapes = models.Select(model =>
            {
                GameObject body = Group(van, "Vehicule_" + model.Model);
                Transform shape = Model(model.Model, body, Vector3.zero);
                bool isQuad = model.HalfLength < 1.5f;
                Collider(body, isQuad ? new Vector3(1.2f, 1.1f, 2.1f) : new Vector3(2.06f, model.HalfLength > 2.5f ? 2.2f : 1.4f, model.HalfLength * 2f), new Vector3(0f, isQuad ? 0.85f : model.HalfLength > 2.5f ? 1.45f : 1.05f, 0f));
                if (isQuad) TownBuilder.BuildRider(body, _avatar, 35120);
                BuildBeam(body, model.HalfLength);
                return new ServiceVan.Shape { company = model.Company, body = body, wheels = shape.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).ToArray(), wheelRadius = model.WheelRadius, halfLength = model.HalfLength };
            }).ToArray();

            LoopFader engine = Loop(van, "Moteur", "BoucleMoteur", 0.55f, 1.2f, 0.85f, 3f, 45f);
            var road = new Vector3(0f, RoadTop, -11.95f);
            van.AddComponent<T>().Set("displayName", label).Set("engine", engine).Set("enter", road + Vector3.right * 48f).Set("stop", road + Vector3.right * stop).Set("leave", road + Vector3.left * 48f).Define(shapes);
        }

        private void BuildBeam(GameObject body, float halfLength)
        {
            Light beam = Group(body, "Phares", new Vector3(0f, 0.8f, halfLength + 0.05f)).AddComponent<Light>();
            beam.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            beam.type = LightType.Spot;
            beam.spotAngle = 74f;
            beam.innerSpotAngle = 30f;
            beam.range = 18f;
            beam.intensity = 30f;
            beam.color = new Color(1f, 0.93f, 0.8f);
            _nightLights.Add(beam);
        }

        // ---------- Quartier ----------

        public List<GameObject> FreeHouses { get; } = new List<GameObject>();

        /// <summary>Construit la ville et renvoie sa racine.</summary>
        public GameObject BuildNeighbourhood()
        {
            var root = new GameObject("Quartier");
            GameObject ground = Group(root, "Sols");
            BuildGround(ground);

            // Une maison vide par terrain : HomesView montre celles où personne n'habite.
            for (int plot = 0; plot < Core.SharedGame.MaxPlayers; plot++)
            {
                GameObject house = Group(root, "Maison_Libre_" + (plot + 1), HomesView.PlotPosition(plot), HomesView.PlotYaw(plot));
                if (plot % 3 == 0) BuildFreeHouse(house, 1, 8.6f, 2);
                else BuildFreeHouse(house, 5, 9f, 1);
                house.SetActive(plot == 3 || plot == 5);
                FreeHouses.Add(house);
            }

            BuildGreenery(Group(root, "Vegetation"));
            BuildStreet(Group(root, "Rue"));
            BuildStreetLights(Group(root, "Eclairage_Public"));
            BuildSurroundings(Group(root, "Voisinage"));

            BuildShops(Group(root, "Avenue"));
            BuildCity(Group(root, "Centre_Ville"));
            BuildPark(Group(root, "Parc"));
            BuildSouth(Group(root, "Quartier_Sud"));
            BuildCityLights(Group(root, "Eclairage_Ville"));
            BuildLimits(Group(root, "Limites"));
            new AirfieldBuilder(_art, this).Build(Group(root, "Aerodrome", new Vector3(0f, Ground, AirfieldZ), 90f), "Avion_Ville", Core.Region.Mountain);
            Surface(Box(root, "Allee_Aerodrome", new Vector3(2.6f, 0.12f, 24f), new Vector3(AirfieldGate, Ground - 0.05f, SouthStreet - 16.6f), _concrete, 0f, true), SoundId.PasDur);
            new LandscapeBuilder(_art, Rect.MinMaxRect(-TownX, TownSouth, TownX, TownNorth), Ground, RoadCenter, (id, parent, at, yaw, scale) => Model(id, parent, at, yaw, scale)).Build(Group(root, "Paysage"));

            Finish(ground);
            return root;
        }

        private void BuildGround(GameObject ground)
        {
            const float length = 2f * (TownX + LandscapeBuilder.TunnelAt + 5f), inner = Bend - HalfRoad - Walk, outer = Bend + HalfRoad + Walk, north = TownNorth;
            const float south = 2f * RoadCenter - PlotFront;
            void Grass(string name, float x0, float x1, float z0, float z1) =>
                Surface(Box(ground, "Herbe_" + name, new Vector3(x1 - x0, 0.1f, z1 - z0), new Vector3((x0 + x1) / 2f, Ground - 0.06f, (z0 + z1) / 2f), _grass, 0f, true), SoundId.PasHerbe);
            Grass("Sud", -inner, inner, SouthStreet + HalfRoad + Walk, south);
            Grass("Sud_Est", outer, TownX, TownSouth, south);
            Grass("Sud_Ouest", -TownX, -outer, TownSouth, south);
            Grass("Sud_Bas", -outer, outer, TownSouth, SouthStreet - HalfRoad - Walk);
            Grass("Milieu", -inner, inner, PlotFront, Avenue - HalfRoad - Walk);
            Grass("Nord", -inner, inner, LotFront, ParkNorth);
            Grass("Nord_Haut", -outer, outer, Boulevard + HalfRoad + Walk, north);
            Grass("Est", outer, TownX, PlotFront, north);
            Grass("Ouest", -TownX, -outer, PlotFront, north);

            Road(ground, "Rue", -length / 2f, length / 2f, RoadFar, RoadNear);
            Road(ground, "Avenue", -Bend - HalfRoad, Bend + HalfRoad, Avenue - HalfRoad, Avenue + HalfRoad);
            Pavement(ground, "Rue_Sud", -Bend + HalfRoad, Bend - HalfRoad, RoadFar - Walk, RoadFar, 0, 1);
            Pavement(ground, "Rue_Nord", -Bend + HalfRoad, Bend - HalfRoad, RoadNear, RoadNear + Walk, 0, -1);
            Pavement(ground, "Avenue_Sud", -Bend + HalfRoad, Bend - HalfRoad, Avenue - HalfRoad - Walk, Avenue - HalfRoad, 0, 1);
            Pavement(ground, "Avenue_Nord", -Bend + HalfRoad, Bend - HalfRoad, Avenue + HalfRoad, LotFront, 0, -1);
            foreach (int side in new[] { 1, -1 })
            {
                string end = side > 0 ? "Est" : "Ouest";
                float X(float x) => side * x;
                Road(ground, "Traverse_" + end, side * Bend - HalfRoad, side * Bend + HalfRoad, RoadNear, Avenue - HalfRoad);
                Pavement(ground, "Traverse_Dedans_" + end, Mathf.Min(X(inner), X(inner + Walk)), Mathf.Max(X(inner), X(inner + Walk)), PlotFront, Avenue - HalfRoad - Walk, side, 0);
                Pavement(ground, "Rue_Sud_" + end, side > 0 ? Bend + HalfRoad : -length / 2f, side > 0 ? length / 2f : -Bend - HalfRoad, RoadFar - Walk, RoadFar, 0, 1);
                Pavement(ground, "Rue_Nord_" + end, side > 0 ? Bend + HalfRoad : -length / 2f, side > 0 ? length / 2f : -Bend - HalfRoad, RoadNear, RoadNear + Walk, 0, -1);
            }

            BuildCityGround(ground);

            var paint = new List<Block>();
            for (float x = -length / 2f + 2f; x < length / 2f; x += 4.5f)
                if (Mathf.Abs(x - 9f) > 3f && Mathf.Abs(Mathf.Abs(x) - Bend) > 5f) paint.Add(new Block(new Vector3(2.2f, 0.004f, 0.12f), new Vector3(x, RoadTop + 0.002f, RoadCenter)));
            for (float x = -45f; x < 46f; x += 4.5f)
                if (Mathf.Abs(x) > 3.4f) paint.Add(new Block(new Vector3(2.2f, 0.004f, 0.12f), new Vector3(x, RoadTop + 0.002f, Avenue)));
            for (float z = -5f; z < Avenue - 6f; z += 4.5f)
                foreach (float side in new[] { 1f, -1f }) paint.Add(new Block(new Vector3(0.12f, 0.004f, 2.2f), new Vector3(side * Bend, RoadTop + 0.002f, z)));
            // Passages piétons : devant chez soi et devant le magasin
            foreach ((float x, float from) in new[] { (9f, RoadFar), (0f, Avenue - HalfRoad) })
                for (float z = from + 0.7f; z < from + 5.6f; z += 0.95f) paint.Add(new Block(new Vector3(2.8f, 0.004f, 0.5f), new Vector3(x, RoadTop + 0.002f, z)));
            Part(ground, "Marquage", Blocks("Route_Marquage", 0f, paint.ToArray()), Vector3.zero, _paint);
        }

        private void Road(GameObject ground, string name, float x0, float x1, float z0, float z1, Material material = null) =>
            Surface(Box(ground, name, new Vector3(x1 - x0, 0.1f, z1 - z0), new Vector3((x0 + x1) / 2f, RoadTop - 0.05f, (z0 + z1) / 2f), material ?? _asphalt, 0f, true), SoundId.PasDur);

        /// <summary>Trottoir, sa bordure de pierre et son caniveau. « dx » et « dz » disent de quel côté est la route.</summary>
        private void Pavement(GameObject ground, string name, float x0, float x1, float z0, float z1, int dx, int dz)
        {
            Surface(Box(ground, "Trottoir_" + name, new Vector3(x1 - x0, 0.14f, z1 - z0), new Vector3((x0 + x1) / 2f, Ground - 0.07f, (z0 + z1) / 2f), _pavers, 0f, true), SoundId.PasDur);
            bool along = dz != 0;
            float from = along ? x0 : z0, to = along ? x1 : z1, edge = along ? (dz > 0 ? z1 : z0) - dz * 0.07f : (dx > 0 ? x1 : x0) - dx * 0.07f, way = along ? dz : dx;
            int count = Mathf.RoundToInt(to - from);
            float step = (to - from) / count;
            var stones = new List<Block>();
            for (int i = 0; i < count; i++)
            {
                float place = from + (i + 0.5f) * step;
                stones.Add(along ? new Block(new Vector3(step - 0.01f, 0.3f, 0.15f), new Vector3(place, Ground - 0.147f, edge)) : new Block(new Vector3(0.15f, 0.3f, step - 0.01f), new Vector3(edge, Ground - 0.147f, place)));
            }
            Part(ground, "Bordure_" + name, Blocks("Bordure_" + name, 0.012f, stones.ToArray()), Vector3.zero, _concrete);
            float gutter = edge + way * 0.2f, middle = (from + to) / 2f;
            Box(ground, "Caniveau_" + name, along ? new Vector3(to - from, 0.004f, 0.26f) : new Vector3(0.26f, 0.004f, to - from), along ? new Vector3(middle, RoadTop + 0.002f, gutter) : new Vector3(gutter, RoadTop + 0.002f, middle), _concrete, 0f);
        }

        /// <summary>L'avenue des magasins : parkings, place devant la boutique, maisons et arbres autour.</summary>
        private void BuildShops(GameObject parent)
        {
            float front = AvatarBuilder.ShopFront.z, half = AvatarBuilder.ShopWidth / 2f, depth = front - LotFront;
            Surface(Box(parent, "Parvis", new Vector3(half * 2f + 0.6f, 0.1f, depth), new Vector3(0f, Ground - 0.045f, LotFront + depth / 2f), _pavers, 0f, true), SoundId.PasDur);
            var lines = new List<Block>();
            foreach (float side in new[] { 1f, -1f })
            {
                const int places = 4;
                const float width = 2.8f;
                float start = half + 0.3f, total = places * width + 0.2f;
                Surface(Box(parent, side > 0f ? "Parking_Est" : "Parking_Ouest", new Vector3(total, 0.1f, depth), new Vector3(side * (start + total / 2f), Ground - 0.045f, LotFront + depth / 2f), _asphalt, 0f, true), SoundId.PasDur);
                for (int i = 0; i <= places; i++) lines.Add(new Block(new Vector3(0.1f, 0.004f, 5.2f), new Vector3(side * (start + 0.1f + i * width), Ground + 0.007f, front - 2.8f)));
                Hedge(parent, "Haie_Parking_" + side, "haie", 7, new Vector3(side * start, 0f, front + 0.4f), new Vector3(side * (start + total), 0f, front + 0.4f), 1.15f);
                foreach (float x in new[] { 3.6f, 5.6f }) Model("fleurs", parent, new Vector3(side * x, Ground, front - 0.7f), x * 90f, 0.8f);
                Transform bench = Model("banc", parent, new Vector3(side * 4.6f, Ground, LotFront + 0.9f), 0f);
                Collider(bench.gameObject, new Vector3(1.7f, 0.9f, 0.6f), new Vector3(0f, 0.45f, 0f));
            }
            // L'animalerie, à l'ouest
            float pets = PetBuilder.ShopFront.x;
            Surface(Box(parent, "Parvis_Animalerie", new Vector3(half * 2f + 0.6f, 0.1f, depth), new Vector3(pets, Ground - 0.045f, LotFront + depth / 2f), _pavers, 0f, true), SoundId.PasDur);
            foreach (float side in new[] { 1f, -1f })
            {
                foreach (float x in new[] { 3.6f, 5.6f }) Model("fleurs", parent, new Vector3(pets + side * x, Ground, front - 0.7f), x * 70f, 0.8f);
                Transform rest = Model("banc", parent, new Vector3(pets + side * 4.4f, Ground, LotFront + 0.9f), 0f);
                Collider(rest.gameObject, new Vector3(1.7f, 0.9f, 0.6f), new Vector3(0f, 0.45f, 0f));
            }
            Part(parent, "Places", Blocks("Magasin_Places", 0f, lines.ToArray()), Vector3.zero, _paint);

            int index = 0;
            foreach (float x in new[] { -46f, 31f, 45f })
            {
                House(parent, "Avenue_" + ++index, 1 + index * 2 % 6, new Vector3(x, Ground, 56f), 0f);
                Model("haie", parent, new Vector3(x - 3f, Ground, LotFront + 0.8f), 0f, 0.9f, 2f);
            }
            float[] trees = { -39f, -43f, -21.6f, 17.9f, 38f, 46.6f };
            for (int i = 0; i < trees.Length; i++) Tree(parent, i % 4 + 1, new Vector3(trees[i], 0f, 50.5f + i % 2 * 5f), i * 61f, 0.9f + i % 3 * 0.1f);
            // Jardins entre les deux rues
            for (int i = 0; i < 12; i++) Tree(parent, (i * 3 + 1) % 4 + 1, new Vector3(-44f + i * 8f, 0f, 13.5f + i * 7 % 3 * 1.6f), i * 47f, 0.85f + i % 4 * 0.08f);
        }

        /// <summary>Maison où l'on n'entre pas, mais contre laquelle on se cogne.</summary>
        private void House(GameObject parent, string name, int kind, Vector3 position, float yaw)
        {
            GameObject plot = Group(parent, name, position, yaw);
            Model("maison-" + kind, plot, Vector3.zero);
            Collider(plot, new Vector3(8.6f, 6f, 7.4f), new Vector3(0f, 3f, 0f));
        }

        /// <summary>Clôtures et barrières au bout du quartier, doublées d'un mur invisible.</summary>
        private void BuildLimits(GameObject limits)
        {
            Material wood = _products.Material("PlanchesBlanches");
            foreach (float side in new[] { 1f, -1f })
            {
                // Le mur du quartier s'ouvre sur la rue, qui continue entre deux murs jusqu'au fond du tunnel.
                const float north = RoadNear + Walk, south = RoadFar - Walk, mouth = TownX + LandscapeBuilder.TunnelAt, end0 = mouth + TunnelView.Depth - 0.3f;
                Collider(limits, new Vector3(1f, 8f, LimitNorth - north), new Vector3(side * (LimitX + 0.5f), 4f, (LimitNorth + north) / 2f));
                Collider(limits, new Vector3(1f, 8f, south - LimitSouth), new Vector3(side * (LimitX + 0.5f), 4f, (south + LimitSouth) / 2f));
                foreach (float z in new[] { north + 0.25f, south - 0.25f }) Collider(limits, new Vector3(end0 - LimitX, 8f, 0.5f), new Vector3(side * (LimitX + end0) / 2f, 4f, z));
                Collider(limits, new Vector3(0.5f, 8f, north - south), new Vector3(side * (end0 + 0.25f), 4f, RoadCenter));
                Model("panneau-montagne", limits, new Vector3(side * 71f, Ground, side > 0f ? south - 0.9f : north + 0.9f), side * 90f);
                string end = side > 0f ? "Est" : "Ouest";
                Fence(limits, "Cloture_" + end, wood, new Vector3(side * LimitX, Ground, RoadNear + Walk + 0.6f), new Vector3(side * LimitX, Ground, LimitNorth));
                Fence(limits, "Cloture_Bas_" + end, wood, new Vector3(side * LimitX, Ground, LimitSouth), new Vector3(side * LimitX, Ground, RoadFar - Walk - 0.6f));
                // Au nord, les immeubles ferment la ville ; un mur invisible bouche les passages entre eux.
                Collider(limits, new Vector3(1f, 8f, CityFront - LimitNorth), new Vector3(side * (Outer + 3.2f), 4f, (LimitNorth + CityFront) / 2f));
                Collider(limits, new Vector3(Outer - 11f, 8f, 1f), new Vector3(side * (14.2f + Outer + 2.8f) / 2f, 4f, CityFront + 0.6f));
                Collider(limits, new Vector3(1f, 8f, SquareEnd - CityFront), new Vector3(side * 14.7f, 4f, (SquareEnd + CityFront) / 2f));
                // Les barrières se lèvent devant ce qui arrive.
                foreach (float lane in new[] { 1f, -1f }) BuildGate(limits, side, lane);
            }
            Fence(limits, "Cloture_Sud_Ouest", wood, new Vector3(-LimitX, Ground, LimitSouth), new Vector3(AirfieldGate - 2.4f, Ground, LimitSouth));
            Fence(limits, "Cloture_Sud_Est", wood, new Vector3(AirfieldGate + 2.4f, Ground, LimitSouth), new Vector3(LimitX, Ground, LimitSouth));
            // Le mur du sud s'ouvre sur l'aérodrome, lui-même entouré.
            const float fieldEnd = AirfieldBuilder.Length / 2f + 3f, fieldSouth = AirfieldZ - AirfieldBuilder.HalfWidth - 3.5f;
            Collider(limits, new Vector3(LimitX + AirfieldGate - 2.4f, 8f, 0.4f), new Vector3((AirfieldGate - 2.4f - LimitX) / 2f, 4f, LimitSouth));
            Collider(limits, new Vector3(LimitX - AirfieldGate - 2.4f, 8f, 0.4f), new Vector3((AirfieldGate + 2.4f + LimitX) / 2f, 4f, LimitSouth));
            foreach (float side in new[] { 1f, -1f }) Collider(limits, new Vector3(1f, 8f, LimitSouth - fieldSouth), new Vector3(side * (fieldEnd + 0.5f), 4f, (LimitSouth + fieldSouth) / 2f));
            Collider(limits, new Vector3(fieldEnd * 2f, 8f, 1f), new Vector3(0f, 4f, fieldSouth - 0.5f));
            Collider(limits, new Vector3(30f, 8f, 1f), new Vector3(0f, 4f, SquareEnd + 0.6f));
        }

        public List<Object> Gates { get; } = new List<Object>();

        /// <summary>Barrière levante d'une voie : borne au bord de la route, bras rayé qui s'arrête au milieu.</summary>
        private void BuildGate(GameObject limits, float side, float lane)
        {
            float edge = RoadCenter + lane * (HalfRoad + 0.28f);
            GameObject gate = Group(limits, $"Barriere_{(side > 0f ? "Est" : "Ouest")}_{(lane > 0f ? "Nord" : "Sud")}", new Vector3(side * TownPlan.GateX, Ground, edge));
            Material red = _art.Lit("Barriere_Rouge", new Color32(206, 44, 36, 255), 0.35f), dark = _art.Lit("Barriere_Borne", new Color32(44, 48, 56, 255), 0.4f);
            Part(gate, "Borne", Blocks("Barriere_Borne", 0.02f, new Block(new Vector3(0.34f, 0.94f, 0.3f), new Vector3(0f, 0.47f, 0f)), new Block(new Vector3(0.42f, 0.05f, 0.38f), new Vector3(0f, 0.025f, 0f)), new Block(new Vector3(0.38f, 0.04f, 0.34f), new Vector3(0f, 0.96f, 0f))), Vector3.zero, dark);
            Part(gate, "Bandeau", Blocks("Barriere_Bandeau", 0.004f, new Block(new Vector3(0.35f, 0.07f, 0.31f), new Vector3(0f, 0.74f, 0f))), Vector3.zero, _art.Emissive("Barriere_Bandeau", new Color32(255, 176, 60, 255), 1.4f));
            GameObject arm = Group(gate, "Bras", new Vector3(side * -0.24f, 0.86f, 0f));
            Block[] Stripes(int first) => Enumerable.Range(0, 11).Where(i => i % 2 == first).Select(i => new Block(new Vector3(0.045f, 0.1f, 0.28f), new Vector3(0f, 0f, -lane * (0.05f + i * 0.28f)))).ToArray();
            string name = lane > 0f ? "Nord" : "Sud";
            Part(arm, "Rouge", Blocks("Barriere_Bras_Rouge_" + name, 0.006f, Stripes(0)), Vector3.zero, red);
            Part(arm, "Blanc", Blocks("Barriere_Bras_Blanc_" + name, 0.006f, Stripes(1)), Vector3.zero, _white);
            Part(arm, "Contrepoids", Blocks("Barriere_Contrepoids_" + name, 0.01f, new Block(new Vector3(0.09f, 0.2f, 0.3f), new Vector3(0f, 0f, lane * 0.24f))), Vector3.zero, dark);
            Collider(arm, new Vector3(0.06f, 0.12f, 3.1f), new Vector3(0f, 0f, -lane * 1.45f)); // levé, il passe au-dessus des voitures
            Fragile(arm, 2f, 0.05f, 14f);
            Gates.Add(gate.AddComponent<BoomGate>().Set("arm", arm.transform).Set("side", lane));
        }

        private void GardenFence(GameObject parent, Vector3 position, float width)
        {
            GameObject fence = Model("cloture", parent, position, 0f, 1f, width).gameObject;
            Collider(fence, new Vector3(2f, 1.1f, 0.1f), new Vector3(0f, 0.55f, 0f));
            Fragile(fence, 2.6f, 0.08f, 16f);
        }

        private void MailBox(GameObject parent, Vector3 position)
        {
            GameObject box = Model("boite-lettres", parent, position).gameObject;
            Collider(box, new Vector3(0.3f, 1.4f, 0.44f), new Vector3(0f, 0.7f, 0f));
            Fragile(box, 2.6f, 0.06f, 12f);
        }

        /// <summary>Clôture en bois à deux lisses. Chaque travée est indépendante : un poteau et deux planches, qui s'envolent séparément.</summary>
        public void Fence(GameObject parent, string name, Material wood, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 2.2f));
            float span = Mathf.Round(length / count * 100f) / 100f, stretch = length / count / span; // les travées de même longueur partagent la même forme
            GameObject fence = Group(parent, name, from, Quaternion.LookRotation(along).eulerAngles.y);
            Mesh post = Blocks("Cloture_Poteau", 0.008f, new Block(new Vector3(0.1f, 1.1f, 0.1f), new Vector3(0f, 0.55f, 0f)));
            Mesh rail = Blocks("Cloture_Lisse_" + Mathf.RoundToInt(span * 100f), 0.008f, new Block(new Vector3(0.035f, 0.12f, span - 0.02f), Vector3.zero));
            for (int i = 0; i < count; i++)
            {
                GameObject panel = Group(fence, "Travee_" + (i + 1), new Vector3(0f, 0f, i * length / count));
                Part(panel, "Poteau", post, Vector3.zero, wood);
                foreach (float y in new[] { 0.45f, 0.85f })
                {
                    GameObject board = Part(panel, "Lisse", rail, new Vector3(0f, y, span * stretch / 2f), wood);
                    board.transform.localScale = new Vector3(1f, 1f, stretch);
                }
                Collider(panel, new Vector3(0.1f, 1.1f, length / count), new Vector3(0f, 0.55f, length / count / 2f));
                Fragile(panel, 2.6f, 0.06f, 14f);
                HideFarAway(panel.transform, 0.012f);
            }
            Part(fence, "Dernier_Poteau", post, new Vector3(0f, 0f, length), wood);
        }

        /// <summary>Maison vide, sur un terrain identique à celui du joueur.</summary>
        private void BuildFreeHouse(GameObject plot, int kind, float width, int floors)
        {
            const float front = -2.1f, depth = 7.2f;
            float gate = width * 0.27f, height = floors * 2.75f + 0.35f;
            Model("maison-" + kind, plot, new Vector3(0f, Ground, front + depth / 2f));
            Collider(plot, new Vector3(width, height, depth), new Vector3(0f, height / 2f, front + depth / 2f));
            Surface(Box(plot, "Allee", new Vector3(3.2f, 0.1f, front - PlotFront), new Vector3(gate, Ground - 0.045f, (front + PlotFront) / 2f), _concrete, 0f, true), SoundId.PasDur);
            Surface(Box(plot, "Chemin", new Vector3(1.1f, 0.1f, front - PlotFront), new Vector3(-width * 0.31f, Ground - 0.045f, (front + PlotFront) / 2f), _pavers, 0f, true), SoundId.PasDur);
            GameObject door = Group(plot, "Porte_Garage", new Vector3(gate, Ground, front - 0.02f));
            Collider(door, new Vector3(2.7f, 2.3f, 0.08f), new Vector3(0f, 1.15f, 0f));
            door.AddComponent<InfoInteractable>().Set("displayName", "Maison libre").Set("actionText", "Regarder")
                .Set("message", "Cette maison est libre. En ligne, un autre joueur peut s'y installer.");

            MailBox(plot, new Vector3(-width * 0.31f - 0.85f, Ground, PlotFront + 0.35f));
            for (int i = 0; i < 2; i++) GardenFence(plot, new Vector3(-6.6f + (i + 0.5f) * 1.2f, Ground, PlotFront + 0.15f), 0.6f);
            GardenFence(plot, new Vector3(-0.6f, Ground, PlotFront + 0.15f), 1.1f);
            for (int i = 0; i < 4; i++) Model(i % 2 == 0 ? "buisson-2" : "fleurs", plot, new Vector3(-1.5f + i * 0.75f, Ground, front - 0.6f), i * 77f, 0.62f);
            Tree(plot, kind == 1 ? 3 : 2, new Vector3(-0.6f, 0f, -5.7f), kind * 50f, 0.75f);
            Lawn(plot, new Rect(-1.9f, PlotFront + 0.4f, gate + 0.2f, 5.2f), kind);
            Lawn(plot, new Rect(-6.6f, PlotFront + 0.4f, 6f - width * 0.31f, 5.8f), kind);
        }

        private void BuildGreenery(GameObject parent)
        {
            // Haies : séparations entre terrains, et fond de chaque rangée
            foreach (float side in new[] { 1f, -1f })
            {
                float Z(float z) => side > 0f ? z : 2f * RoadCenter - z;
                string end = side > 0f ? "Nord" : "Sud";
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * PlotWidth;
                    Hedge(parent, $"Haie_{end}_{i + 1}", "haie", 8, new Vector3(x, 0f, Z(PlotFront + 0.6f)), new Vector3(x, 0f, Z(8.7f)), 1.15f);
                }
                Hedge(parent, $"Haie_Fond_{end}", "haie-haute", 22, new Vector3(-23f, 0f, Z(9f)), new Vector3(23f, 0f, Z(9f)), 1.75f);
            }

            var spots = new[]
            {
                (2, new Vector3(5.4f, 0f, 11f)), (1, new Vector3(-8.6f, 0f, 11.2f)), (4, new Vector3(19.4f, 0f, 11.8f)), (3, new Vector3(9f, 0f, 11.4f)), (4, new Vector3(-20.3f, 0f, -5.4f)), (2, new Vector3(20.4f, 0f, -4f)),
                (1, new Vector3(-19.6f, 0f, -38f)), (2, new Vector3(19.8f, 0f, -38.4f)), (3, new Vector3(-9f, 0f, -38.6f)), (4, new Vector3(7.4f, 0f, -38.8f)),
                (2, new Vector3(-12f, 0f, 12.5f)), (1, new Vector3(12.6f, 0f, 13.5f)), (2, new Vector3(1.6f, 0f, 14f)), (4, new Vector3(-5.4f, 0f, 12.4f)), (1, new Vector3(-3f, 0f, -40.5f)), (2, new Vector3(13f, 0f, -41f)), (4, new Vector3(-15f, 0f, -40f))
            };
            for (int i = 0; i < spots.Length; i++) Tree(parent, spots[i].Item1, spots[i].Item2, i * 67f, 0.85f + i * 5 % 4 * 0.09f);
        }

        private void Hedge(GameObject parent, string name, string model, int sections, Vector3 from, Vector3 to, float height)
        {
            Vector3 along = to - from;
            float length = along.magnitude, step = length / sections;
            GameObject hedge = Group(parent, name, (from + to) / 2f + Vector3.up * Ground, Mathf.Abs(along.x) > Mathf.Abs(along.z) ? 0f : 90f);
            for (int i = 0; i < sections; i++) Model(model, hedge, new Vector3((i + 0.5f) * step - length / 2f, 0f, 0f), i * 7 % 3 == 0 ? 180f : 0f, 1f, step / 2f);
            Collider(hedge, new Vector3(length, height + 2f, 0.55f), new Vector3(0f, height / 2f + 1f, 0f));
        }

        /// <summary>Mobilier, plaques et fils électriques.</summary>
        private void BuildStreet(GameObject street)
        {
            float north = RoadNear + 1.35f, south = RoadFar - 1.35f;
            foreach ((float x, float z, float yaw) in new[] { (-4.4f, north, 180f), (14.6f, south, 0f) })
            {
                Transform bench = Model("banc", street, new Vector3(x, Ground, z), yaw);
                Collider(bench.gameObject, new Vector3(1.7f, 0.9f, 0.6f), new Vector3(0f, 0.45f, 0f));
                Transform bin = Model("corbeille", street, new Vector3(x - 1.5f, Ground, z));
                Collider(bin.gameObject, new Vector3(0.45f, 0.8f, 0.45f), new Vector3(0f, 0.4f, 0f));
            }
            GameObject sign = Model("panneau", street, new Vector3(6.9f, Ground, north)).gameObject;
            Collider(sign, new Vector3(0.1f, 2.5f, 0.1f), new Vector3(0f, 1.25f, 0f));
            Fragile(sign, 4f, 0.12f, 18f);
            foreach (float x in new[] { -15f, -3f, 4.5f, 17f }) Model("plaque", street, new Vector3(x, RoadTop, RoadCenter + (x > 0f ? 1.4f : -1.3f)), x * 31f);
            foreach (float x in new[] { -11f, 6.6f, 20f })
            {
                Model("avaloir", street, new Vector3(x, RoadTop + 0.004f, RoadNear - 0.3f));
                Model("avaloir", street, new Vector3(x + 3f, RoadTop + 0.004f, RoadFar + 0.3f));
            }

            const float gap = 28f, wire = 7.05f;
            for (int i = -3; i <= 3; i++)
            {
                float x = i * gap + 11f; // jamais dans une rue de traverse
                Transform pole = Model("poteau", street, new Vector3(x, Ground, RoadFar - 1.95f));
                Collider(pole.gameObject, new Vector3(0.3f, 4f, 0.3f), new Vector3(0f, 2f, 0f));
                if (i == 3) break;
                for (int line = 0; line < 4; line++)
                {
                    float z = RoadFar - 1.95f + new[] { -0.85f, -0.3f, 0.3f, 0.85f }[line], sag = 0.55f + line * 0.04f;
                    var points = new Vector3[9];
                    for (int k = 0; k < 9; k++) points[k] = new Vector3(x + gap * k / 8f, Ground + wire + 0.05f - sag * (1f - Mathf.Pow(k / 4f - 1f, 2f)), z);
                    Part(street, $"Fil_{i + 4}_{line + 1}", Cable($"Fil_{i + 4}_{line + 1}", 0.012f, points), Vector3.zero, _black);
                }
            }
        }

        private void BuildStreetLights(GameObject parent)
        {
            for (int i = 0; i < 12; i++)
            {
                bool north = i % 2 == 0;
                StreetLight(parent, new Vector3(-71.5f + i * 13f, Ground, north ? RoadNear + 0.4f : RoadFar - 0.4f), north ? 0f : 180f, i > 2 && i < 9);
            }
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 3; i++) StreetLight(parent, new Vector3(side * (Bend - HalfRoad - 0.4f), Ground, 1f + i * 15f), side > 0f ? -90f : 90f, true);
            foreach (float x in new[] { -36f, -18f, 18f, 36f }) StreetLight(parent, new Vector3(x, Ground, LotFront - Walk + 0.4f), 0f, true);
        }

        private void StreetLight(GameObject parent, Vector3 foot, float yaw, bool isLit)
        {
            Transform lamp = Model("lampadaire", parent, foot, yaw);
            Collider(lamp.gameObject, new Vector3(0.18f, 4f, 0.18f), new Vector3(0f, 2f, 0f));
            Fragile(lamp.gameObject, 7f, 0.38f, 90f);
            if (!isLit) return;
            Light light = Group(lamp.gameObject, "Lumiere", new Vector3(0f, 4.9f, -1.12f)).AddComponent<Light>();
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.type = LightType.Spot;
            light.spotAngle = 142f;
            light.innerSpotAngle = 60f;
            light.range = 15f;
            light.intensity = 110f;
            light.color = new Color(1f, 0.78f, 0.5f);
            _nightLights.Add(light);
        }

        /// <summary>Le reste de la rue et les maisons de derrière : on passe devant sans pouvoir y entrer.</summary>
        private void BuildSurroundings(GameObject parent)
        {
            int[] kinds = { 3, 2, 4, 6, 1, 5, 4, 3 };
            int index = 0;
            foreach (float side in new[] { 1f, -1f })
            {
                float Z(float z) => side > 0f ? z : 2f * RoadCenter - z;
                float yaw = side > 0f ? 0f : 180f;
                foreach (float x in new[] { -78f, -64.5f, -41.6f, -28.6f, 28.6f, 41.6f, 64.5f, 78f })
                {
                    GameObject plot = Group(parent, "Voisin_" + (index + 1), new Vector3(x, Ground, Z(1.6f + index * 5 % 3 * 0.7f)), yaw);
                    House(plot, "Maison", kinds[index * 3 % kinds.Length], Vector3.zero, 0f);
                    Box(plot, "Allee", new Vector3(3f, 0.02f, 6f), new Vector3(2.3f, 0f, -6.4f), _concrete, 0f);
                    Model("haie", plot, new Vector3(-3.6f, 0f, -9.4f), 0f, 0.9f, 2.4f);
                    Tree(plot, index % 4 + 1, new Vector3(-2.6f - index % 2, 0f, -6.6f), index * 71f, 0.8f + index % 3 * 0.1f);
                    index++;
                }
                for (int i = 0; i < 7; i++)
                    House(parent, $"Derriere_{(side > 0f ? "Nord" : "Sud")}_{i + 1}", kinds[(i * 2 + (side > 0f ? 0 : 3)) % kinds.Length], new Vector3(-40.5f + i * 13.5f, Ground, Z(24f + i % 2 * 2.5f)), yaw + 180f);
            }
            foreach (float side in new[] { 1f, -1f })
            {
                // Le long des rues de traverse, des maisons et des arbres.
                for (int i = 0; i < 4; i++) House(parent, $"Traverse_{(side > 0f ? "Est" : "Ouest")}_{i + 1}", kinds[(i * 3 + (side > 0f ? 1 : 4)) % kinds.Length], new Vector3(side * (LimitX + 7f), Ground, 15f + i * 13f), side * 90f);
                for (int i = 0; i < 5; i++) Model("arbre-" + (i % 4 + 1), parent, new Vector3(side * (LimitX + 1.8f), Ground, 8.6f + i * 13f), i * 57f, 0.9f);
                for (int i = 0; i < 4; i++) Model("arbre-" + (i % 4 + 1), parent, new Vector3(side * (87f + i % 2 * 2f), Ground, RoadCenter - 13.5f + i * 9f), i * 80f);
            }
        }

        // ---------- Ciel ----------

        /// <summary>Lampe de dehors, allumée par le ciel quand la nuit tombe.</summary>
        public void LightAtNight(Light light) => _nightLights.Add(light);

        /// <summary>Construit le ciel, commun à toutes les régions. À appeler quand tous les décors sont faits.</summary>
        public SkyView BuildSky()
        {
            var holder = new GameObject("Ciel");
            var sun = Group(holder, "Soleil").AddComponent<Light>();
            sun.transform.rotation = Quaternion.Euler(31f, 236f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 3f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            // Reflets de dehors : le ciel seul, assez léger pour être refait en jouant. Ceux des pièces passent avant.
            var probe = Group(holder, "Reflets_Du_Ciel", new Vector3(0f, 3f, RoadCenter)).AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.size = new Vector3(260f, 60f, 200f);
            probe.resolution = 256;
            probe.importance = 0;

            var road = new Vector4(RoadFar, RoadNear, RoadTop + 0.012f, 0f);
            Material drops = _art.Rain("Pluie", new Color(0.8f, 0.87f, 0.95f, 0.34f), false, road), splashes = _art.Rain("Pluie_Eclaboussures", new Color(0.85f, 0.9f, 0.96f, 0.42f), true, road);
            GameObject rain = Part(holder, "Gouttes", Drops("Pluie_Gouttes", 3600), Vector3.zero, drops), ground = Part(holder, "Eclaboussures", Drops("Pluie_Eclaboussures", 700), Vector3.zero, splashes);
            var renderers = new List<Object>();
            foreach (GameObject item in new[] { rain, ground })
            {
                var renderer = item.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = renderer.enabled = false;
                renderers.Add(renderer);
            }

            Material flakes = _art.Rain("Neige_Flocons", new Color(1f, 1f, 1f, 0.86f), false, road);
            flakes.SetFloat("_Flake", 1f);
            GameObject snow = Part(holder, "Flocons", Drops("Neige_Flocons", 14000), Vector3.zero, flakes);
            var falling = snow.GetComponent<MeshRenderer>();
            falling.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            falling.receiveShadows = falling.enabled = false;

            // Poudrerie : la neige que le vent soulève au ras du sol pendant une tempête
            Material drift = _art.Rain("Neige_Poudrerie", new Color(1f, 1f, 1f, 0.3f), false, road);
            drift.SetFloat("_Flake", 2f);
            var blown = Part(holder, "Poudrerie", Drops("Neige_Poudrerie", 420), Vector3.zero, drift).GetComponent<MeshRenderer>();
            blown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            blown.receiveShadows = blown.enabled = false;

            // Fenêtres, lampadaires et phares, dans l'ordre de ProductBuilder.NightNames
            var glows = new[] { new Color(1f, 0.66f, 0.32f) * 1.15f, new Color(1f, 0.8f, 0.5f) * 6f, new Color(1f, 0.93f, 0.8f) * 5f };
            var night = new SkyView.NightMaterial[glows.Length];
            for (int i = 0; i < night.Length; i++) night[i] = new SkyView.NightMaterial { material = _products.Material(ProductBuilder.NightNames[i]), glow = glows[i] };
            foreach (Object item in _nightLights) ((Light)item).enabled = false;

            var sky = holder.AddComponent<SkyView>().Set("sun", sun).Set("skyReflections", probe).Set("skyMaterial", _art.Sky()).Set("rain", renderers.ToArray()).Set("snow", new Object[] { falling, blown }).Set("nightLights", _nightLights.ToArray())
                .Set("wetMaterials", new Object[] { _asphalt, _concrete, _pavers, _paint });
            return sky.Define(night);
        }

        /// <summary>Quatre sommets confondus par goutte : le shader les écarte et les déplace.</summary>
        private static Mesh Drops(string name, int count)
        {
            var random = new System.Random(7);
            float Next() => (float)random.NextDouble();
            var seeds = new List<Vector3>();
            var corners = new List<Vector2>();
            var extras = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < count; i++)
            {
                var seed = new Vector3(Next(), Next(), Next());
                var extra = new Vector2((i + 0.5f) / count, Next());
                foreach (Vector2 corner in new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) })
                {
                    seeds.Add(seed);
                    corners.Add(corner);
                    extras.Add(extra);
                }
                foreach (int corner in new[] { 0, 1, 2, 0, 2, 3 }) triangles.Add(i * 4 + corner);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(seeds);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, extras);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // elle suit la caméra : toujours affichée
            return mesh;
        }
    }
}
