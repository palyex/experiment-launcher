using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Base de tous les locaux. Repère : X vers l'est, Z vers le nord, origine au centre du sol, porte au sud.
    /// Chacun garde le même coin sud-est : porte, tableau électrique, box, armoire, bureau et vieil ordinateur.
    /// </summary>
    internal abstract class InteriorBuilder : SceneBuilder
    {
        /// <summary>Demi-dimensions de la chambre : le coin bureau est dessiné dans son repère.</summary>
        protected const float CornerX = 2.2f, CornerZ = 1.9f;
        protected const float Wall = BuildingPlan.Wall;

        protected readonly HardwareBuilder _hardware;
        protected readonly OutsideBuilder _outside;
        protected readonly ProductBuilder _products;
        private readonly BuildingPlan _plan;
        private readonly List<Object> _computerSpots = new List<Object>(), _serverSpots = new List<Object>(), _docks = new List<Object>();
        protected DeviceView _breaker;

        protected InteriorBuilder(ArtLibrary art, ProductBuilder products, HardwareBuilder hardware, OutsideBuilder outside, BuildingPlan plan) : base(art)
        {
            _products = products;
            _hardware = hardware;
            _outside = outside;
            _plan = plan;
        }

        /// <summary>Vitrines à prévoir à chaque niveau : d'abord là où l'on vit.</summary>
        private (float Floor, int Count)[] ShowcaseCounts => Premises == Premises.Bedroom ? new[] { (0f, 1) }
            : _plan.Storeys.Length == 0 ? new[] { (0f, Premises == Premises.LargeChalet || Premises == Premises.LargeVilla ? 3 : 2) }
            : _plan.Storeys.Reverse().Select(floor => (floor, _plan.Storeys.Length > 1 ? 2 : 3)).Append((0f, 1)).ToArray();

        protected float HalfX => _plan.HalfX;
        protected float HalfZ => _plan.HalfZ;
        protected float Height => _plan.Height;
        protected Premises Premises => _plan.Premises;

        /// <summary>Tout ce qui est propre à ce local : sols, murs, prises, éclairage, mobilier.</summary>
        protected abstract void Furnish(GameObject interior, GameObject corner);

        public PlayerSpaceView Build()
        {
            var root = new GameObject("Espace_" + _plan.FileName);
            root.transform.SetPositionAndRotation(_plan.Origin, Quaternion.Euler(0f, _plan.Yaw, 0f));
            GameObject occupied = Group(root, "Habite"), vacant = Group(root, "Ferme");
            GameObject interior = Group(occupied, "Interieur");
            GameObject corner = Group(interior, "Coin_Bureau", new Vector3(HalfX - CornerX, 0f, CornerZ - HalfZ));
            _breaker = BuildPowerPanel(Group(corner, "Tableau_Electrique", new Vector3(0.42f, 1.5f, -CornerZ), 180f)); // tout le reste en dépend
            BuildDoor(Group(corner, "Porte", new Vector3(-0.9f, 0f, -CornerZ), 180f));
            BuildElectrician(corner);
            BuildWardrobe(Group(corner, "Armoire", new Vector3(1.66f, 0f, -1.59f), 180f));
            _hardware.BuildInternetBox(Group(corner, "Box_Internet", new Vector3(0.42f, 0.62f, -CornerZ), 180f), "box-internet");
            // S'il y a un étage, la chambre et le PC principal sont en haut, juste au-dessus de l'entrée.
            bool isUpstairs = _plan.HomeFloor > 0f;
            GameObject home = isUpstairs ? Group(interior, "Coin_Chambre", corner.transform.localPosition + Vector3.up * _plan.HomeFloor) : corner;
            BuildDesk(Group(home, "Bureau", new Vector3(1.79f, 0f, 0.1f), 90f));
            BuildChair(Group(home, "Chaise", new Vector3(1.12f, 0f, 0.3f), 68f));
            BuildDeskPower(home);
            if (Premises != Premises.Bedroom) Place("deco-cadres-2", home, new Vector3(CornerX, 1.78f, 0.12f), 90f);
            if (Premises >= Premises.Warehouse && Premises != Premises.SmallChalet && Premises != Premises.SmallVilla) Place("deco-porte-manteau", corner, new Vector3(-1.9f, 1.72f, -CornerZ), 180f);
            if (isUpstairs)
            {
                BuildBedroom(home);
                BuildEntrance(corner);
            }
            if (_plan.Gate is Opening gate) BuildGate(Group(interior, "Portail", new Vector3(gate.Center, 0f, -HalfZ), 180f), gate);
            Furnish(interior, corner);
            // En dernier : le menuisier ne propose que les murs restés libres.
            new ShowcaseBuilder(_art, _products, _outside.Avatar).Build(interior, _plan, ShowcaseCounts);
            BuildReflections(interior);
            _outside.BuildPlot(root, occupied, vacant, _plan);
            _hardware.BuildMachines(Group(occupied, "PC_Du_Joueur"));
            _hardware.BuildRoomItems(Group(occupied, "Objets_Poses"));

            GameObject spawn = isUpstairs ? Group(home, "Point_Depart", new Vector3(0.1f, 0.02f, 1f), 128f) : Group(corner, "Point_Depart", new Vector3(-0.75f, 0.02f, -1.2f), 58f);
            Finish(root);

            PlayerSpaceView space = root.AddComponent<PlayerSpaceView>().Set("premises", Premises).Set("displayName", _plan.Name).Set("spawnPoint", spawn.transform).Set("parkingSpot", OutsideBuilder.BuildParking(root, _plan))
                .Set("interiorSize", new Vector3(HalfX * 2f, Height, HalfZ * 2f)).Set("computerSpots", _computerSpots.ToArray()).Set("serverSpots", _serverSpots.ToArray()).Set("docks", _docks.ToArray()).Set("occupied", occupied).Set("vacant", vacant).Set("topFloor", _plan.TopStorey);
            if (OutsideBuilder.BuildMooring(root, _plan) is Transform mooring) space.Set("mooringSpot", mooring);
            _outside.Entrust(space);
            return space;
        }

        // ---------- Structure ----------

        /// <summary>Sol, plafond et murs. Les murs nord et sud sont percés selon le plan, comme les façades.</summary>
        protected void BuildShell(GameObject parent, Material floor, SoundId footstep, Material walls, Material west, Material ceiling)
        {
            float outerX = HalfX * 2f + Wall * 2f, outerZ = HalfZ * 2f + Wall * 2f;
            Surface(Box(parent, "Sol", new Vector3(outerX, 0.1f, outerZ), new Vector3(0f, -0.05f, 0f), floor, 0f, true), footstep);
            Box(parent, "Plafond", new Vector3(outerX, 0.1f, outerZ), new Vector3(0f, Height + 0.05f, 0f), ceiling, 0f, true);
            Box(parent, "Mur_Est", new Vector3(Wall, Height, HalfZ * 2f), new Vector3(HalfX + Wall / 2f, Height / 2f, 0f), walls, 0f, true, true);
            Box(parent, "Mur_Ouest", new Vector3(Wall, Height, HalfZ * 2f), new Vector3(-HalfX - Wall / 2f, Height / 2f, 0f), west, 0f, true, true);
            PiercedWall(parent, "Mur_Nord", HalfZ + Wall / 2f, Wall, HalfX + Wall, 0f, Height, _plan.Storeys, walls, _plan.Back);
            PiercedWall(parent, "Mur_Sud", -HalfZ - Wall / 2f, Wall, HalfX + Wall, 0f, Height, _plan.Storeys, walls, _plan.Front);
        }

        /// <summary>Plinthe tout autour, interrompue devant la porte et le portail.</summary>
        protected void BuildSkirting(GameObject parent, float height, float depth, Material material)
        {
            var blocks = new List<Block>
            {
                new Block(new Vector3(depth, height, HalfZ * 2f), new Vector3(HalfX - depth / 2f, height / 2f, 0f)),
                new Block(new Vector3(depth, height, HalfZ * 2f), new Vector3(-HalfX + depth / 2f, height / 2f, 0f))
            };
            if (_plan.Bay is Opening bay)
            {
                foreach ((float from, float to) in new[] { (-HalfX, bay.Left - 0.05f), (bay.Right + 0.05f, HalfX) })
                    if (to - from > 0.02f) blocks.Add(new Block(new Vector3(to - from, height, depth), new Vector3((from + to) / 2f, height / 2f, HalfZ - depth / 2f)));
            }
            else blocks.Add(new Block(new Vector3(HalfX * 2f, height, depth), new Vector3(0f, height / 2f, HalfZ - depth / 2f)));
            float x = -HalfX;
            foreach (Opening opening in _plan.Front.Where(item => item.Bottom < 0.05f).OrderBy(item => item.Center))
            {
                float width = opening.Left - 0.05f - x;
                if (width > 0.02f) blocks.Add(new Block(new Vector3(width, height, depth), new Vector3(x + width / 2f, height / 2f, -HalfZ + depth / 2f)));
                x = opening.Right + 0.05f;
            }
            blocks.Add(new Block(new Vector3(HalfX - x, height, depth), new Vector3((HalfX + x) / 2f, height / 2f, -HalfZ + depth / 2f)));
            Part(parent, "Plinthes", Blocks(_plan.FileName + "_Plinthes", 0.003f, blocks.ToArray()), Vector3.zero, material);
        }

        /// <summary>Fenêtre fixe : cadre et vitre claire.</summary>
        protected void BuildGlazing(GameObject parent, string name, Opening opening, float wallZ, int columns, Material frame)
        {
            float width = opening.Width, height = opening.Top - opening.Bottom, midY = (opening.Top + opening.Bottom) / 2f;
            GameObject window = Group(parent, name, new Vector3(opening.Center, midY, wallZ));
            var bars = new List<Block>
            {
                new Block(new Vector3(width, 0.06f, 0.07f), new Vector3(0f, height / 2f - 0.03f, 0f)), new Block(new Vector3(width, 0.06f, 0.07f), new Vector3(0f, 0.03f - height / 2f, 0f))
            };
            for (int i = 0; i <= columns; i++) bars.Add(new Block(new Vector3(0.055f, height, 0.07f), new Vector3((width - 0.055f) * (i / (float)columns - 0.5f), 0f, 0f)));
            Part(window, "Cadre", Blocks(name + "_Cadre", 0.005f, bars.ToArray()), Vector3.zero, frame);
            Box(window, "Vitre", new Vector3(width, height, 0.012f), Vector3.zero, _art.Transparent("Vitre", new Color(0.8f, 0.9f, 0.95f, 0.06f), 0.95f, true), 0f, true)
                .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Baie vitrée que l'on ouvre et que l'on ferme : ses deux vantaux coulissent dehors, le long de la façade. Ouverte au départ.</summary>
        protected void BuildBay(GameObject parent, string name, Opening bay, string id, string label, Material wood, Color32 curtain)
        {
            float height = bay.Top - bay.Bottom, away = bay.Center > 0f ? -1f : 1f, leaf = bay.Width / 2f + 0.04f;
            GameObject frame = Group(parent, "Baie" + (bay.Bottom > 0.5f ? "_" + id : ""), new Vector3(bay.Center, bay.Bottom, HalfZ + Wall / 2f));
            Part(frame, "Cadre", Blocks(name + "_Baie_Cadre", 0.006f,
                new Block(new Vector3(0.09f, height, Wall + 0.12f), new Vector3(bay.Width / 2f - 0.045f, height / 2f, 0f)), new Block(new Vector3(0.09f, height, Wall + 0.12f), new Vector3(0.045f - bay.Width / 2f, height / 2f, 0f)),
                new Block(new Vector3(bay.Width, 0.1f, Wall + 0.12f), new Vector3(0f, height - 0.05f, 0f)), new Block(new Vector3(bay.Width, 0.02f, Wall + 0.1f), new Vector3(0f, 0.005f, 0f)),
                new Block(new Vector3(bay.Width * 1.5f + 0.1f, 0.07f, 0.15f), new Vector3(away * bay.Width / 4f, height + 0.01f, Wall / 2f + 0.128f))), Vector3.zero, wood); // le rail, qui déborde du côté où l'on range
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
                    new Block(new Vector3(leaf, 0.07f, 0.04f), new Vector3(0f, height - 0.055f, 0f)), new Block(new Vector3(leaf, 0.12f, 0.04f), new Vector3(0f, 0.08f, 0f))), Vector3.zero, wood);
                Box(panel, "Vitre", new Vector3(leaf - 0.1f, height - 0.2f, 0.01f), new Vector3(0f, height / 2f + 0.02f, 0f), glass, 0f).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Box(panel, "Poignee", new Vector3(0.022f, 0.34f, 0.075f), new Vector3(-side * away * (leaf / 2f - 0.03f), 1.05f, 0f), _black, 0.006f);
                Collider(panel, new Vector3(leaf, height - 0.04f, 0.05f), new Vector3(0f, height / 2f, 0f));
                leaves[i] = panel.transform;
            }
            frame.AddComponent<SlidingDeviceVisual>().Set("device", device).Set("leaves", leaves.Cast<Object>().ToArray()).Set("closedAt", closed).Set("openAt", open);
            // Rideaux
            Material linen = _art.Lit(curtain.r == 248 ? "Rideau_Lin" : "Rideau_" + curtain.r + "_" + curtain.g, curtain, 0.04f, normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f, doubleSided: true);
            foreach (float side in new[] { 1f, -1f })
            {
                var folds = new List<Block>();
                for (int i = 0; i < 6; i++) folds.Add(new Block(new Vector3(0.05f, height + 0.04f, 0.035f), new Vector3(side * (bay.Width / 2f - 0.02f + i * 0.047f), (height + 0.04f) / 2f + 0.03f, -Wall / 2f - 0.075f - (i % 2) * 0.026f)));
                Part(frame, "Rideau", Blocks(name + (side > 0f ? "_Rideau_Est" : "_Rideau_Ouest"), 0.016f, folds.ToArray()), Vector3.zero, linen);
            }
            CablePart(frame, name + "_Tringle", 0.014f, wood, new Vector3(-bay.Width / 2f - 0.36f, height + 0.1f, -Wall / 2f - 0.09f), new Vector3(0f, height + 0.1f, -Wall / 2f - 0.09f), new Vector3(bay.Width / 2f + 0.36f, height + 0.1f, -Wall / 2f - 0.09f));
        }

        /// <summary>Réglette sous un étage, toujours allumée : les serveurs et l'atelier restent visibles.</summary>
        protected void BaseLight(GameObject parent, Vector3 place, float ceiling)
        {
            GameObject lamp = Group(parent, "Veilleuse", place);
            Box(lamp, "Reglette", new Vector3(1.4f, 0.03f, 0.06f), new Vector3(0f, ceiling - 0.22f - place.y, 0f), _art.Emissive("Veilleuse_Iles", new Color32(255, 226, 184, 255), 2f), 0f).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(lamp, "Lumiere", Vector3.zero, new Color(1f, 0.9f, 0.76f), 3f, 6.5f, false);
        }

        /// <summary>Rideau métallique, avec une commande dedans et une dehors.</summary>
        private void BuildGate(GameObject parent, Opening opening)
        {
            const float slat = 0.115f;
            float width = opening.Width, height = opening.Top, side = -width / 2f - 0.22f, outside = Wall + 0.05f;
            Material steel = _art.Lit("Portail_Acier", new Color32(196, 200, 204, 255), 0.45f, 0.5f), box = _art.Lit("Commande_Jaune", new Color32(240, 186, 52, 255), 0.4f);
            GameObject curtain = Group(parent, "Rideau", new Vector3(0f, 0f, 0.08f));
            Mesh lame = Blocks("Portail_Lame", 0.004f, new Block(new Vector3(width - 0.02f, slat * 1.02f, 0.012f), Vector3.zero), new Block(new Vector3(width - 0.02f, slat * 0.3f, 0.026f), new Vector3(0f, -slat * 0.36f, 0f)));
            int count = Mathf.CeilToInt(height / slat);
            var slats = new Object[count];
            for (int i = 0; i < count; i++) slats[i] = Part(curtain, "Lame_" + (i + 1), lame, new Vector3(0f, slat * (i + 0.5f), 0f), i == 0 ? _black : steel).transform;
            var body = curtain.AddComponent<BoxCollider>();
            body.size = new Vector3(width, height, 0.06f);
            body.center = new Vector3(0f, height / 2f, 0f);
            Part(parent, "Glissieres", Blocks(_plan.FileName + "_Glissieres", 0.004f,
                new Block(new Vector3(0.05f, height, Wall), new Vector3(width / 2f - 0.01f, height / 2f, Wall / 2f)), new Block(new Vector3(0.05f, height, Wall), new Vector3(-width / 2f + 0.01f, height / 2f, Wall / 2f)),
                new Block(new Vector3(width + 0.16f, 0.26f, 0.24f), new Vector3(0f, height + 0.15f, -0.12f))), Vector3.zero, _metal);
            foreach (bool inside in new[] { true, false })
            {
                GameObject control = Group(parent, inside ? "Commande_Interieure" : "Commande_Exterieure", new Vector3(side, 1.2f, inside ? 0f : outside), inside ? 0f : 180f);
                Box(control, "Boitier", new Vector3(0.09f, 0.16f, 0.05f), new Vector3(0f, 0f, -0.025f), box, 0.008f);
                Mesh button = Lathe("Commande_Bouton", 24, new Vector2(0f, 0.01f), new Vector2(0.018f, 0.008f), new Vector2(0.021f, 0f));
                Part(control, "Monter", button, new Vector3(0f, 0.038f, -0.05f), _art.Lit("Bouton_Vert", new Color32(48, 158, 92, 255), 0.5f)).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Part(control, "Descendre", button, new Vector3(0f, -0.038f, -0.05f), _art.Lit("Bouton_Rouge", new Color32(200, 54, 44, 255), 0.5f)).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Collider(control, new Vector3(0.18f, 0.26f, 0.09f), new Vector3(0f, 0f, -0.03f));
            }
            DeviceView device = Device(parent, EnergyCatalog.GateId, "le portail", null, false, true).Set("turnOnText", "Ouvrir").Set("turnOffText", "Fermer").Set("onSound", SoundId.PorteOuvre).Set("offSound", SoundId.PorteFerme);
            parent.AddComponent<ShutterDeviceVisual>().Set("device", device).Set("slats", slats).Set("body", body).Set("slatHeight", slat).Set("opening", height);
        }

        private void BuildDoor(GameObject parent)
        {
            Part(parent, "Encadrement", Blocks("Porte_Encadrement", 0.005f,
                new Block(new Vector3(0.08f, 2.13f, 0.2f), new Vector3(-0.44f, 1.065f, 0.08f)),
                new Block(new Vector3(0.08f, 2.13f, 0.2f), new Vector3(0.44f, 1.065f, 0.08f)),
                new Block(new Vector3(0.96f, 0.08f, 0.2f), new Vector3(0f, 2.09f, 0.08f))), Vector3.zero, _white);

            // Le battant tourne autour de ses gonds et s'ouvre vers l'extérieur.
            GameObject hinge = Group(parent, "Gonds", new Vector3(0.4f, 0f, 0.05f));
            GameObject door = Part(hinge, "Battant", Blocks("Porte_Battant", 0.006f,
                new Block(new Vector3(0.80f, 2.04f, 0.035f), new Vector3(0f, 1.025f, 0.05f)),
                new Block(new Vector3(0.56f, 0.70f, 0.055f), new Vector3(0f, 0.52f, 0.05f)),
                new Block(new Vector3(0.56f, 0.86f, 0.055f), new Vector3(0f, 1.45f, 0.05f))), new Vector3(-0.4f, 0f, -0.05f), _wood);
            Collider(hinge, new Vector3(0.80f, 2.04f, 0.05f), new Vector3(-0.4f, 1.025f, 0f));
            Mesh rosette = Lathe("Poignee_Rosace", 24, new Vector2(0f, 0.014f), new Vector2(0.024f, 0.014f), new Vector2(0.026f, 0.01f), new Vector2(0.026f, 0f));
            Mesh lever = Cable("Poignee_Bequille", 0.009f, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, -0.05f), new Vector3(0.02f, 0f, -0.06f), new Vector3(0.11f, 0f, -0.06f));
            foreach (float side in new[] { 1f, -1f })
            {
                GameObject handle = Group(door, side > 0f ? "Poignee_Interieure" : "Poignee_Exterieure", new Vector3(-0.33f, 1.02f, 0.05f - side * 0.018f));
                handle.transform.localScale = new Vector3(1f, 1f, side);
                Part(handle, "Rosace", rosette, Vector3.zero, _metal).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Part(handle, "Bequille", lever, Vector3.zero, _metal);
            }
            DeviceView device = Device(hinge, "porte", "la porte", null, false, true).Set("turnOnText", "Ouvrir").Set("turnOffText", "Fermer")
                .Set("onSound", SoundId.PorteOuvre).Set("offSound", SoundId.PorteFerme);
            _door = hinge.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", hinge.transform)
                .Set("onAngles", new Vector3(0f, 88f, 0f)).Set("offAngles", Vector3.zero).Set("duration", 0.4f);
        }

        // ---------- Prises, éclairage, refroidissement ----------

        /// <summary>Prise murale où brancher un PC. Celles de rang 0 sont fournies, avec une place de PC juste devant.</summary>
        protected void PcSocket(GameObject parent, string id, Vector3 position, float yaw, int extraRank = 0, float spot = 0.62f)
        {
            _hardware.MakeSocket(WallSocket(parent, "Prise_" + id, position, yaw), "prise-" + id, extraRank);
            if (extraRank > 0) return;
            GameObject place = Group(parent, "Place_PC_" + id, new Vector3(position.x, _plan.Storeys.LastOrDefault(floor => floor < position.y), position.z) - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * spot, yaw);
            _computerSpots.Add(place.transform);
        }

        /// <summary>Borne technique au milieu de la salle : quatre prises que l'électricien peut poser, dans cet ordre.</summary>
        protected void BuildIsland(GameObject island, string id, params int[] ranks)
        {
            const float half = 0.16f;
            Box(island, "Borne", new Vector3(half * 2f, 1.15f, half * 2f), new Vector3(0f, 0.575f, 0f), _art.Lit("Borne_Technique", new Color32(58, 66, 80, 255), 0.45f, 0.3f), 0.01f, true);
            Box(island, "Anneau", new Vector3(half * 2f + 0.012f, 0.018f, half * 2f + 0.012f), new Vector3(0f, 1.02f, 0f), _art.Emissive("Ligne_Bleue", new Color32(64, 150, 255, 255), 2.4f), 0f);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                PcSocket(island, $"{id}-{i + 1}", Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -half) + Vector3.up * 0.4f, yaw, ranks[i]);
            }
        }

        /// <summary>
        /// Rangée de serveurs contre le mur nord, au rez-de-chaussée. Chaque baie a sa prise juste à sa droite : on la vise sans passer derrière.
        /// </summary>
        /// <param name="ranks">Rang de chaque prise : 0 si elle est fournie, sinon l'ordre dans lequel l'électricien les ajoute.</param>
        protected void ServerRow(GameObject parent, float firstX, params int[] ranks)
        {
            const float pitch = 1.3f, fromWall = 0.76f;
            for (int i = 0; i < ranks.Length; i++)
            {
                float x = firstX + i * pitch;
                _serverSpots.Add(Group(parent, "Place_Serveur_" + (i + 1), new Vector3(x, 0f, HalfZ - fromWall)).transform);
                string id = "serveur-" + (i + 1);
                _hardware.MakeSocket(WallSocket(parent, "Prise_" + id, new Vector3(x + pitch / 2f, 0.42f, HalfZ), 0f), "prise-" + id, ranks[i]);
            }
        }

        /// <summary>Quai : les baies commandées arrivent ici, porte vers le chariot élévateur.</summary>
        protected void Docks(GameObject parent, float firstX, float z)
        {
            const float pitch = 1.2f;
            Material yellow = _art.Lit("Marquage_Jaune", new Color32(244, 194, 48, 255), 0.35f);
            var lines = new List<Block>();
            for (int i = 0; i < 3; i++)
            {
                float x = firstX + i * pitch;
                _docks.Add(Group(parent, "Quai_" + (i + 1), new Vector3(x, 0f, z), 180f).transform);
                foreach (float side in new[] { -1f, 1f })
                    foreach (float end in new[] { -1f, 1f })
                    {
                        lines.Add(new Block(new Vector3(0.24f, 0.003f, 0.05f), new Vector3(x + side * 0.38f, 0.002f, z + end * 0.62f)));
                        lines.Add(new Block(new Vector3(0.05f, 0.003f, 0.24f), new Vector3(x + side * 0.475f, 0.002f, z + end * 0.525f)));
                    }
            }
            Part(parent, "Quai_Marquage", Blocks(_plan.FileName + "_Quai", 0f, lines.ToArray()), Vector3.zero, yellow);
        }

        /// <summary>Interrupteur près de la porte, pour tout l'éclairage du local.</summary>
        protected DeviceView LightSwitch(GameObject corner, params Light[] lights)
        {
            GameObject wallSwitch = Group(corner, "Interrupteur_Mural", new Vector3(-0.3f, 1.12f, -CornerZ), 180f);
            Part(wallSwitch, "Plaque", Blocks("Interrupteur_Plaque", 0.004f, new Block(new Vector3(0.084f, 0.084f, 0.01f), new Vector3(0f, 0f, -0.005f))), Vector3.zero, _white);
            GameObject pivot = Group(wallSwitch, "Bascule", new Vector3(0f, 0f, -0.011f));
            Part(pivot, "Touche", Blocks("Interrupteur_Touche", 0.003f, new Block(new Vector3(0.046f, 0.052f, 0.008f), Vector3.zero)), Vector3.zero, _white);
            Collider(wallSwitch, new Vector3(0.14f, 0.14f, 0.04f), new Vector3(0f, 0f, -0.01f));
            DeviceView device = Device(wallSwitch, "plafonnier", "Éclairage", _breaker, false, true, Mathf.Max(60, lights.Length * 45));
            wallSwitch.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", pivot.transform);
            wallSwitch.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", lights.Cast<Object>().ToArray());
            return device;
        }

        /// <summary>Tubes lumineux, tous sur le même interrupteur. Chacun pend du plafond ou du plancher de l'étage.</summary>
        /// <param name="places">Position de chaque tube, hauteur comprise.</param>
        protected void CeilingTubes(GameObject parent, GameObject corner, float length, float intensity, float range, Color color, params Vector3[] places)
        {
            Material off = _art.Lit("Tube_Eteint", new Color32(224, 228, 230, 255), 0.5f);
            Mesh body = Blocks($"Tube_Coque_{length:0.0}", 0.006f, new Block(new Vector3(length, 0.05f, 0.16f), new Vector3(0f, 0.045f, 0f)), new Block(new Vector3(length + 0.02f, 0.02f, 0.2f), new Vector3(0f, 0.075f, 0f)));
            Mesh tube = Blocks($"Tube_{length:0.0}", 0.01f, new Block(new Vector3(length - 0.06f, 0.028f, 0.03f), new Vector3(0f, 0.008f, 0.04f)), new Block(new Vector3(length - 0.06f, 0.028f, 0.03f), new Vector3(0f, 0.008f, -0.04f)));
            var lights = new List<Light>();
            var tubes = new List<GameObject>();
            for (int i = 0; i < places.Length; i++)
            {
                GameObject lamp = Group(parent, "Tubes_" + (i + 1), places[i]);
                float drop = _plan.CeilingOver(places[i].y) - places[i].y;
                Part(lamp, "Coque", body, Vector3.zero, _white);
                if (drop > 0.2f) Part(lamp, "Chaines", Blocks($"Tube_Chaines_{length:0.0}_{drop:0.00}", 0f, new Block(new Vector3(0.008f, drop, 0.008f), new Vector3(length * 0.38f, drop / 2f + 0.05f, 0f)), new Block(new Vector3(0.008f, drop, 0.008f), new Vector3(-length * 0.38f, drop / 2f + 0.05f, 0f))), Vector3.zero, _metal);
                GameObject glow = Part(lamp, "Tube", tube, Vector3.zero, off);
                glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tubes.Add(glow);
                lights.Add(PointLight(lamp, "Lumiere", new Vector3(0f, -0.12f, 0f), color, intensity, range, i < 2));
            }
            DeviceView device = LightSwitch(corner, lights.ToArray());
            foreach (GameObject glow in tubes) Glow(glow, device, "Tube_Allume", new Color32(244, 249, 255, 255), 2.6f, off);
        }

        /// <summary>Le ventilateur se déplace ; il n'a donc pas de câble fixe, seulement celui qui traîne derrière lui.</summary>
        protected void BuildFan(GameObject parent, Vector3 position, float yaw, float scale)
        {
            GameObject fan = Cooling(parent, Equipment.Fan, "Ventilateur", position, yaw, new Vector3(0.44f, 1.3f, 0.36f), new Vector3(0f, 0.65f, 0f), 0.24f, new Vector3(0f, 1.08f, 0f));
            GameObject cable = Group(fan, "Cable");
            CablePart(cable, "Cable_Ventilateur", 0.0035f, _white, new Vector3(0.16f, 0.006f, 0.33f), new Vector3(0.24f, 0.006f, 0.3f), new Vector3(0.27f, 0.006f, 0.18f), new Vector3(0.24f, 0.006f, 0.05f));
            fan.GetComponent<EquipmentView>().Set("onFloor", new Object[] { cable });
            fan.transform.localScale = Vector3.one * scale;
        }

        /// <param name="yaw">Direction du mur derrière l'appareil.</param>
        protected void BuildAirConditioner(GameObject parent, Equipment equipment, Vector3 position, float yaw, float scale)
        {
            GameObject unit = Cooling(parent, equipment, EnergyTextsFor(equipment), position, yaw, new Vector3(0.86f, 0.32f, 0.24f), new Vector3(0f, 0f, -0.11f), 0.17f, Vector3.zero);
            Box(unit, "Gaine", new Vector3(0.05f, 0.42f, 0.045f), new Vector3(-0.45f, 0.13f, -0.0225f), _white, 0.004f);
            unit.transform.localScale = Vector3.one * scale;
        }

        private static string EnergyTextsFor(Equipment equipment) => equipment == Equipment.AirConditioner ? "Climatiseur" : equipment == Equipment.SecondAirConditioner ? "Climatiseur 2" : "Climatiseur 3";

        private GameObject Cooling(GameObject parent, Equipment equipment, string label, Vector3 position, float yaw, Vector3 size, Vector3 center, float volume, Vector3 sound)
        {
            string id = EnergyCatalog.DeviceId(equipment);
            GameObject group = Group(parent, label.Replace(' ', '_'), position, yaw);
            ProductModel model = _products.Place(equipment == Equipment.Fan ? id : EnergyCatalog.DeviceId(Equipment.AirConditioner), group);
            Collider(group, size, center);
            DeviceView device = Device(group, id, label, _breaker, false, true, EnergyCatalog.Watts(Premises, equipment));
            group.AddComponent<ModelDeviceVisual>().Set("device", device).Set("model", model);
            LoopFader loop = Loop(group, "Souffle", equipment == Equipment.Fan ? "BoucleVentilateur" : "BoucleClimatiseur", volume, 1.2f, 0.5f, 0.8f, 7f);
            loop.transform.localPosition = sound;
            group.AddComponent<LoopDeviceVisual>().Set("device", device).Set("loop", loop);
            group.AddComponent<EquipmentView>().Set("equipment", equipment);
            return group;
        }

        private GameObject WallSocket(GameObject parent, string name, Vector3 position, float yaw)
        {
            GameObject socket = Group(parent, name, position, yaw);
            Part(socket, "Plaque", Blocks("Prise_Plaque", 0.004f, new Block(new Vector3(0.084f, 0.084f, 0.01f), new Vector3(0f, 0f, -0.005f))), Vector3.zero, _white);
            Part(socket, "Creux", Lathe("Prise_Creux", 28, new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.022f, 0.002f), new Vector2(0.026f, 0.002f), new Vector2(0.027f, 0f)), new Vector3(0f, 0f, -0.0102f), _art.Lit("Prise_Creux", new Color32(150, 148, 142, 255), 0.3f))
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            return socket;
        }

        private void BuildReflections(GameObject parent)
        {
            var probeObject = new GameObject("Reflets");
            probeObject.transform.SetParent(parent.transform, false);
            probeObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; // SkyView les refait quand la lumière change
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(HalfX * 2f, Height, HalfZ * 2f);
            probe.center = new Vector3(0f, Height / 2f - 1.3f, 0f);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.intensity = 0.7f;
        }

        // ---------- Coin bureau : posé face au joueur (-Z local) ----------

        /// <summary>Pose un objet de décor fait dans Blender (voir Outils/blender/mobilier.py).</summary>
        protected Transform Place(string id, GameObject parent, Vector3 position, float yaw)
        {
            Transform item = _products.Place(id, parent).transform;
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return item;
        }

        /// <summary>Un meuble que l'on contourne ; dos vers +Z avant rotation.</summary>
        protected void Furniture(string id, GameObject parent, Vector3 position, float yaw, Vector3 size)
        {
            GameObject item = _products.Place(id, parent).gameObject;
            item.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Collider(item, size, new Vector3(0f, size.y / 2f, 0f));
        }

        protected void Sofa(GameObject room, Vector3 position, float yaw) => Furniture("deco-banquette", room, position, yaw, new Vector3(1.76f, 0.85f, 0.86f));
        protected void Armchair(GameObject room, Vector3 position, float yaw) => Furniture("deco-fauteuil", room, position, yaw, new Vector3(0.9f, 0.9f, 0.8f));
        protected void TrunkTable(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-table-tronc", room, position, yaw, new Vector3(0.68f, 0.42f, 0.68f));
        protected void Dresser(GameObject room, Vector3 position, float yaw) => Furniture("deco-vaisselier", room, position, yaw, new Vector3(1.3f, 2f, 0.46f));

        protected void DoubleBed(GameObject room, Vector3 position, float yaw) => Furniture("deco-lit-double", room, position, yaw, new Vector3(1.76f, 0.62f, 2.1f));
        protected void Nightstand(GameObject room, Vector3 position, float yaw) => Furniture("deco-chevet", room, position, yaw, new Vector3(0.48f, 0.52f, 0.42f));
        protected void Bookcase(GameObject room, Vector3 position, float yaw) => Furniture("deco-bibliotheque", room, position, yaw, new Vector3(1.1f, 2f, 0.3f));
        protected void Television(GameObject room, Vector3 position, float yaw) => Furniture("deco-meuble-tele", room, position, yaw, new Vector3(1.7f, 0.5f, 0.42f));
        protected void Kitchen(GameObject room, Vector3 position, float yaw) => Furniture("deco-cuisine", room, position, yaw, new Vector3(2.1f, 1.85f, 0.62f));
        protected void DiningTable(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-table-repas", room, position, yaw, new Vector3(0.84f, 0.76f, 0.84f));
        protected void FloorLamp(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-lampadaire", room, position, yaw, new Vector3(0.36f, 1.6f, 0.36f));
        protected void Monstera(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-grande-plante", room, position, yaw, new Vector3(0.36f, 0.9f, 0.36f));
        protected void Pouf(GameObject room, Vector3 position, float yaw = 0f) => Furniture("deco-pouf", room, position, yaw, new Vector3(0.48f, 0.4f, 0.48f));

        /// <summary>Chambre de l'étage, autour du bureau : lit contre la façade, chevet, lampe et tableaux.</summary>
        private void BuildBedroom(GameObject home)
        {
            GameObject room = Group(home, "Chambre_A_Coucher");
            BuildRug(room, "Tapis_Chambre_" + _plan.FileName, new Vector3(-0.98f, 0f, -0.1f), new Vector2(2.1f, 1.7f), new Color32(206, 196, 176, 255));
            DoubleBed(room, new Vector3(-0.98f, 0f, -0.86f), 180f);
            Nightstand(room, new Vector3(0.2f, 0f, -CornerZ + 0.23f), 180f);
            FloorLamp(room, new Vector3(1.92f, 0f, -CornerZ + 0.27f), 20f);
        }

        /// <summary>Entrée des grands logements : cuisine contre le mur est, petite table et patères près de la porte.</summary>
        private void BuildEntrance(GameObject corner)
        {
            GameObject entrance = Group(corner, "Entree");
            Kitchen(entrance, new Vector3(CornerX - 0.32f, 0f, 0.02f), 90f);
            DiningTable(entrance, new Vector3(0.1f, 0f, 0.95f), 90f);
        }

        /// <summary>Coin salon : télévision dos à un mur ou au garde-corps, canapé en face.</summary>
        /// <param name="yaw">Direction de ce qu'il y a derrière la télévision.</param>
        protected void BuildLounge(GameObject room, Vector3 television, float yaw, Color32 rug)
        {
            GameObject lounge = Group(room, "Salon", television, yaw);
            Television(lounge, Vector3.zero, 0f);
            BuildRug(lounge, "Tapis_Salon_" + _plan.FileName, new Vector3(0f, 0f, -1.75f), new Vector2(2.4f, 1.9f), rug);
            Sofa(lounge, new Vector3(0f, 0f, -2.55f), 180f);
            TrunkTable(lounge, new Vector3(0.1f, 0f, -1.5f), 25f);
            Pouf(lounge, new Vector3(1.15f, 0f, -1.5f), 12f);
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

        /// <summary>Peau de mouton ou tapis de laine, sans collision.</summary>
        protected void BuildRug(GameObject parent, string name, Vector3 center, Vector2 size, Color32 color)
        {
            Box(parent, name, new Vector3(size.x, 0.014f, size.y), center + Vector3.up * 0.007f, _art.Lit(name, color, 0.03f, normalMap: "Tissu_Normales", normalScale: 1f, tiling: 5f), 0.006f);
            Box(parent, name + "_Bande", new Vector3(size.x - 0.24f, 0.003f, size.y - 0.24f), center + Vector3.up * 0.0155f, _art.Lit(name + "_Bande", new Color32((byte)(color.r * 0.72f), (byte)(color.g * 0.66f), (byte)(color.b * 0.66f), 255), 0.03f), 0f);
        }

        private void BuildWardrobe(GameObject parent)
        {
            GameObject body = Part(parent, "Corps", Blocks("Armoire", 0.006f,
                new Block(new Vector3(1.0f, 1.98f, 0.54f), new Vector3(0f, 1.05f, 0.01f)),
                new Block(new Vector3(1.04f, 0.03f, 0.60f), new Vector3(0f, 2.055f, 0f)),
                new Block(new Vector3(0.94f, 0.06f, 0.5f), new Vector3(0f, 0.03f, 0.02f))), Vector3.zero, _wood);
            Collider(body, new Vector3(1.04f, 2.07f, 0.6f), new Vector3(0f, 1.035f, 0f));
            Part(parent, "Portes", Blocks("Armoire_Portes", 0.005f,
                new Block(new Vector3(0.485f, 1.90f, 0.02f), new Vector3(-0.247f, 1.06f, -0.272f)),
                new Block(new Vector3(0.485f, 1.90f, 0.02f), new Vector3(0.247f, 1.06f, -0.272f))), Vector3.zero, _white);
            Part(parent, "Poignees", Blocks("Armoire_Poignees", 0.004f,
                new Block(new Vector3(0.012f, 0.18f, 0.022f), new Vector3(-0.045f, 1.08f, -0.292f)),
                new Block(new Vector3(0.012f, 0.18f, 0.022f), new Vector3(0.045f, 1.08f, -0.292f))), Vector3.zero, _metal);
            parent.AddComponent<StorageView>().Set("displayName", "Armoire");
        }

        private void BuildChair(GameObject parent)
        {
            Material fabric = _art.Lit("Tissu_Chaise", new Color32(66, 78, 90, 255), 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f);
            Part(parent, "Assise", Soft("Chaise_Assise", new Vector3(0.46f, 0.08f, 0.45f), 0.036f, 0.008f), new Vector3(0f, 0.47f, 0f), fabric);
            Part(parent, "Dossier", Soft("Chaise_Dossier", new Vector3(0.42f, 0.48f, 0.065f), 0.03f), new Vector3(0f, 0.82f, -0.23f), fabric).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Part(parent, "Support", Cable("Chaise_Support", 0.016f, new Vector3(0f, 0.42f, -0.05f), new Vector3(0f, 0.42f, -0.24f), new Vector3(0f, 0.5f, -0.28f), new Vector3(0f, 0.8f, -0.275f)), Vector3.zero, _metal);
            Part(parent, "Colonne", Lathe("Chaise_Colonne", 20, new Vector2(0.08f, 0.44f), new Vector2(0.08f, 0.42f), new Vector2(0.024f, 0.41f), new Vector2(0.024f, 0.1f), new Vector2(0.04f, 0.1f), new Vector2(0.04f, 0.06f)), Vector3.zero, _metal);
            Mesh leg = Blocks("Chaise_Pied", 0.008f, new Block(new Vector3(0.036f, 0.028f, 0.27f), new Vector3(0f, 0.075f, 0.15f)));
            Mesh wheel = Soft("Chaise_Roulette", new Vector3(0.036f, 0.056f, 0.056f), 0.018f);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 36f + i * 72f, 0f);
                Part(parent, "Pied_" + (i + 1), leg, Vector3.zero, _metal).transform.localRotation = turn;
                Part(parent, "Roulette_" + (i + 1), wheel, turn * new Vector3(0f, 0.029f, 0.265f), _black).transform.localRotation = turn;
            }
            Collider(parent, new Vector3(0.48f, 0.52f, 0.48f), new Vector3(0f, 0.26f, 0f));
            Collider(parent, new Vector3(0.42f, 0.5f, 0.1f), new Vector3(0f, 0.82f, -0.24f));
        }

        private void BuildDesk(GameObject parent)
        {
            GameObject desk = Part(parent, "Plateau", Blocks("Bureau_Plateau", 0.006f, new Block(new Vector3(1.5f, 0.03f, 0.7f), new Vector3(0f, 0.735f, 0f))), Vector3.zero, _wood);
            Collider(desk, new Vector3(1.5f, 0.03f, 0.7f), new Vector3(0f, 0.735f, 0f));
            GameObject legs = Part(parent, "Pietement", Blocks("Bureau_Pietement", 0.004f,
                new Block(new Vector3(0.035f, 0.72f, 0.035f), new Vector3(0.71f, 0.36f, -0.31f)),
                new Block(new Vector3(0.035f, 0.72f, 0.035f), new Vector3(0.71f, 0.36f, 0.31f)),
                new Block(new Vector3(0.035f, 0.035f, 0.6f), new Vector3(0.71f, 0.7f, 0f)),
                new Block(new Vector3(1.1f, 0.05f, 0.02f), new Vector3(0.15f, 0.68f, 0.3f))), Vector3.zero, _metal);
            Collider(legs, new Vector3(0.05f, 0.72f, 0.66f), new Vector3(0.71f, 0.36f, 0f));

            GameObject drawers = Part(parent, "Caisson", Blocks("Bureau_Caisson", 0.005f,
                new Block(new Vector3(0.4f, 0.70f, 0.6f), new Vector3(-0.54f, 0.37f, 0.02f)),
                new Block(new Vector3(0.37f, 0.19f, 0.018f), new Vector3(-0.54f, 0.61f, -0.286f)),
                new Block(new Vector3(0.37f, 0.19f, 0.018f), new Vector3(-0.54f, 0.41f, -0.286f)),
                new Block(new Vector3(0.37f, 0.27f, 0.018f), new Vector3(-0.54f, 0.17f, -0.286f))), Vector3.zero, _white);
            Collider(drawers, new Vector3(0.4f, 0.72f, 0.62f), new Vector3(-0.54f, 0.36f, 0.01f));
            Part(parent, "Poignees", Blocks("Bureau_Poignees", 0.003f,
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.66f, -0.302f)),
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.46f, -0.302f)),
                new Block(new Vector3(0.12f, 0.012f, 0.02f), new Vector3(-0.54f, 0.26f, -0.302f))), Vector3.zero, _metal);

            Part(parent, "Tapis_Souris", Blocks("Tapis_Souris", 0.002f, new Block(new Vector3(0.24f, 0.004f, 0.2f), Vector3.zero)), new Vector3(0.24f, 0.752f, -0.17f), _black);
            Part(parent, "Souris", Soft("Souris", new Vector3(0.06f, 0.034f, 0.1f), 0.016f, 0.004f), new Vector3(0.24f, 0.771f, -0.17f), _plastic);

            Place("deco-enceinte", parent, new Vector3(-0.468f, 0.75f, 0.13f), -14f);
            Place("deco-enceinte", parent, new Vector3(0.245f, 0.75f, 0.13f), 14f);
            Place("deco-tasse", parent, new Vector3(-0.47f, 0.752f, -0.17f), -160f);
            Place("deco-crayons", parent, new Vector3(0.345f, 0.75f, 0.22f), 0f);
            Place("deco-notes", parent, new Vector3(0.3f, 1.27f, 0.409f), 0f);

            GameObject keyboard = Group(parent, "Clavier", new Vector3(-0.12f, 0.75f, -0.17f));
            Part(keyboard, "Socle_Clavier", Blocks("Clavier_Socle", 0.004f, new Block(new Vector3(0.44f, 0.018f, 0.145f), new Vector3(0f, 0.009f, 0f))), Vector3.zero, _plastic);
            var keys = new List<Block>();
            for (int row = 0; row < 5; row++)
            for (int column = 0; column < 20; column++)
            {
                if (column == 15 || row == 0 && column >= 4 && column <= 9) continue;
                keys.Add(new Block(new Vector3(0.0175f, 0.01f, 0.0205f), new Vector3(-0.2f + column * 0.0211f, 0.021f, -0.049f + row * 0.0245f)));
            }
            keys.Add(new Block(new Vector3(0.123f, 0.01f, 0.0205f), new Vector3(-0.2f + 6.5f * 0.0211f, 0.021f, -0.049f)));
            Part(keyboard, "Touches", Blocks("Clavier_Touches", 0.002f, keys.ToArray()), Vector3.zero, _art.Lit("Touches", new Color32(226, 222, 212, 255), 0.3f));
        }

        private DeviceView BuildComputer(GameObject desk, DeviceView powerStrip)
        {
            GameObject tower = Group(desk, "Ordinateur", new Vector3(0.52f, 0.75f, 0.06f));
            Part(tower, "Boitier", Blocks("PC_Boitier", 0.006f, new Block(new Vector3(0.19f, 0.41f, 0.42f), new Vector3(0f, 0.213f, 0f))), Vector3.zero, _plastic);
            Part(tower, "Facade", Blocks("PC_Facade", 0.005f,
                new Block(new Vector3(0.186f, 0.40f, 0.014f), new Vector3(0f, 0.213f, -0.214f)),
                new Block(new Vector3(0.152f, 0.040f, 0.008f), new Vector3(0f, 0.376f, -0.223f)),
                new Block(new Vector3(0.152f, 0.040f, 0.008f), new Vector3(0f, 0.330f, -0.223f))), Vector3.zero, _art.Lit("Plastique_Creme", new Color32(220, 215, 201, 255), 0.35f));
            var dark = new List<Block> { new Block(new Vector3(0.104f, 0.004f, 0.004f), new Vector3(-0.012f, 0.380f, -0.227f)) };
            for (int i = 0; i < 8; i++) dark.Add(new Block(new Vector3(0.12f, 0.005f, 0.004f), new Vector3(0f, 0.055f + i * 0.013f, -0.2215f)));
            dark.Add(new Block(new Vector3(0.014f, 0.006f, 0.004f), new Vector3(0.03f, 0.2f, -0.2215f)));
            dark.Add(new Block(new Vector3(0.014f, 0.006f, 0.004f), new Vector3(0.055f, 0.2f, -0.2215f)));
            Part(tower, "Fentes", Blocks("PC_Fentes", 0.001f, dark.ToArray()), Vector3.zero, _black);
            Part(tower, "Pieds", Blocks("PC_Pieds", 0.002f,
                new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(-0.07f, 0.005f, -0.17f)), new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(0.07f, 0.005f, -0.17f)),
                new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(-0.07f, 0.005f, 0.17f)), new Block(new Vector3(0.03f, 0.012f, 0.03f), new Vector3(0.07f, 0.005f, 0.17f))), Vector3.zero, _black);
            Part(tower, "Bouton_Marche", Lathe("PC_Bouton", 28, new Vector2(0f, 0.006f), new Vector2(0.012f, 0.006f), new Vector2(0.0135f, 0.004f), new Vector2(0.0135f, 0f)), new Vector3(0f, 0.255f, -0.221f), _plastic)
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            GameObject led = Part(tower, "Voyant", Blocks("PC_Voyant", 0.001f, new Block(new Vector3(0.008f, 0.005f, 0.004f), Vector3.zero)), new Vector3(-0.045f, 0.2f, -0.2215f), _black);
            Collider(tower, new Vector3(0.2f, 0.42f, 0.44f), new Vector3(0f, 0.21f, 0f));
            DeviceView device = Device(tower, "ordinateur", "Vieil ordinateur", powerStrip, false, false, 130);
            Glow(led, device, "Voyant_Vert", new Color32(120, 255, 150, 255), 3f, _black);
            tower.AddComponent<LoopDeviceVisual>().Set("device", device).Set("loop", Loop(tower, "Souffle", "BoucleVentilateur", 0.09f, 2.5f, 0.5f, 0.6f, 5f));

            // L'écran suit l'ordinateur : il s'allume et s'éteint avec lui.
            GameObject monitor = Group(desk, "Ecran", new Vector3(-0.12f, 0.75f, 0.14f));
            Part(monitor, "Pied", Blocks("Ecran_Pied", 0.006f,
                new Block(new Vector3(0.24f, 0.012f, 0.17f), new Vector3(0f, 0.006f, 0.02f)),
                new Block(new Vector3(0.05f, 0.2f, 0.024f), new Vector3(0f, 0.1f, 0.05f))), Vector3.zero, _black);
            GameObject panel = Part(monitor, "Coque", Blocks("Ecran_Coque", 0.006f,
                new Block(new Vector3(0.58f, 0.352f, 0.03f), new Vector3(0f, 0.3f, 0.02f)),
                new Block(new Vector3(0.3f, 0.2f, 0.03f), new Vector3(0f, 0.27f, 0.045f))), Vector3.zero, _black);
            Collider(panel, new Vector3(0.58f, 0.352f, 0.06f), new Vector3(0f, 0.3f, 0.03f));
            Material off = _art.Lit("Ecran_Eteint", new Color32(12, 13, 16, 255), 0.82f);
            GameObject screen = Part(monitor, "Dalle", Picture("Ecran_Dalle", 0.548f, 0.308f), new Vector3(0f, 0.304f, 0.0042f), off);
            screen.AddComponent<MaterialDeviceVisual>().Set("device", device).Set("target", screen.GetComponent<Renderer>())
                .Set("runningMaterial", _art.Emissive("Ecran_Allume", Color.white, 1.15f, "Ecran")).Set("stoppedMaterial", off);
            Light glow = PointLight(monitor, "Lueur", new Vector3(0f, 0.32f, -0.22f), new Color(0.5f, 0.8f, 0.95f), 0.22f, 1.6f, false);
            monitor.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { glow });
            monitor.AddComponent<ComputerScreenView>().Set("displayName", "Écran").Set("computer", device);
            return device;
        }

        private void BuildDeskLamp(GameObject desk, DeviceView powerStrip)
        {
            GameObject lamp = Group(desk, "Lampe_Bureau", new Vector3(-0.6f, 0.75f, 0.18f), 35f);
            Material painted = _art.Lit("Lampe_Metal", new Color32(196, 92, 58, 255), 0.5f);
            Part(lamp, "Socle", Lathe("Lampe_Socle", 36, new Vector2(0f, 0.022f), new Vector2(0.06f, 0.022f), new Vector2(0.072f, 0.016f), new Vector2(0.075f, 0f)), Vector3.zero, painted);
            Part(lamp, "Bras", Cable("Lampe_Bras", 0.007f, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.2f, 0.05f), new Vector3(0f, 0.38f, 0.03f), new Vector3(0f, 0.42f, -0.06f), new Vector3(0f, 0.4f, -0.13f)), Vector3.zero, _metal);
            GameObject head = Group(lamp, "Tete", new Vector3(0f, 0.39f, -0.15f));
            head.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Material shade = _art.Lit("Lampe_Metal_Interieur", new Color32(196, 92, 58, 255), 0.5f, doubleSided: true);
            Part(head, "Reflecteur", Lathe("Lampe_Reflecteur", 40, new Vector2(0.078f, -0.07f), new Vector2(0.058f, -0.02f), new Vector2(0.028f, 0.02f), new Vector2(0.022f, 0.045f), new Vector2(0f, 0.05f)), Vector3.zero, shade);
            Material bulbOff = _art.Lit("Ampoule_Eteinte", new Color32(230, 228, 220, 255), 0.6f);
            GameObject bulb = Part(head, "Ampoule", Soft("Ampoule", new Vector3(0.05f, 0.06f, 0.05f), 0.025f), new Vector3(0f, -0.03f, 0f), bulbOff);

            var spotObject = new GameObject("Lumiere");
            spotObject.transform.SetParent(head.transform, false);
            spotObject.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.065f, 0f), Quaternion.Euler(90f, 0f, 0f));
            var spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 118f;
            spot.innerSpotAngle = 60f;
            spot.color = new Color(1f, 0.82f, 0.6f);
            spot.intensity = 1.8f;
            spot.range = 2.6f;
            spot.shadows = LightShadows.Soft;
            spot.shadowNearPlane = 0.1f;

            Collider(lamp, new Vector3(0.18f, 0.46f, 0.34f), new Vector3(0f, 0.23f, -0.06f));
            DeviceView device = Device(lamp, "lampe-bureau", "Lampe de bureau", powerStrip, false, true, 12);
            lamp.AddComponent<LightDeviceVisual>().Set("device", device).Set("lights", new Object[] { spot });
            Glow(bulb, device, "Ampoule_Allumee", new Color32(255, 222, 170, 255), 5f, bulbOff);
        }

        // ---------- Électricité ----------

        private void BuildDeskPower(GameObject corner)
        {
            GameObject group = Group(corner, "Electricite");
            WallSocket(group, "Prise_Bureau", new Vector3(CornerX, 0.28f, -1.02f), 90f);

            // Multiprise au sol, entre le bureau et l'armoire
            GameObject strip = Group(group, "Multiprise", new Vector3(1.86f, 0f, -0.96f), 90f);
            Part(strip, "Corps", Blocks("Multiprise", 0.008f, new Block(new Vector3(0.36f, 0.042f, 0.066f), new Vector3(0f, 0.021f, 0f))), Vector3.zero, _white);
            Mesh hole = Lathe("Multiprise_Trou", 28, new Vector2(0f, 0f), new Vector2(0.019f, 0f), new Vector2(0.021f, 0.002f), new Vector2(0.024f, 0.002f), new Vector2(0.025f, 0f));
            for (int i = 0; i < 4; i++) Part(strip, "Prise_" + (i + 1), hole, new Vector3(0.14f - i * 0.063f, 0.042f, 0f), _art.Lit("Prise_Creux", new Color32(150, 148, 142, 255), 0.3f));
            GameObject pivot = Group(strip, "Interrupteur", new Vector3(-0.135f, 0.043f, 0f));
            Material rockerOff = _art.Lit("Interrupteur_Eteint", new Color32(110, 28, 24, 255), 0.5f);
            GameObject rocker = Part(pivot, "Bascule", Blocks("Multiprise_Bascule", 0.003f, new Block(new Vector3(0.028f, 0.014f, 0.022f), Vector3.zero)), Vector3.zero, rockerOff);
            Collider(strip, new Vector3(0.42f, 0.12f, 0.15f), new Vector3(0f, 0.06f, 0f));
            DeviceView powerStrip = Device(strip, "multiprise", "Multiprise", _breaker, true, true);
            strip.AddComponent<RockerDeviceVisual>().Set("device", powerStrip).Set("rocker", pivot.transform)
                .Set("onAngles", new Vector3(0f, 0f, 9f)).Set("offAngles", new Vector3(0f, 0f, -9f));
            Glow(rocker, powerStrip, "Interrupteur_Allume", new Color32(255, 66, 44, 255), 2.2f, rockerOff);

            GameObject desk = corner.transform.Find("Bureau").gameObject;
            BuildComputer(desk, powerStrip);
            BuildDeskLamp(desk, powerStrip);

            // Câbles réels : mur -> multiprise -> appareils
            Mesh plug = Lathe("Fiche", 20, new Vector2(0f, 0.034f), new Vector2(0.009f, 0.034f), new Vector2(0.017f, 0.026f), new Vector2(0.018f, 0f));
            GameObject cables = Group(group, "Cables");
            Vector3 Socket(int i) => new Vector3(1.86f, 0.042f, -0.96f - (0.14f - i * 0.063f));
            for (int i = 1; i < 4; i++) Part(cables, "Fiche_" + i, plug, Socket(i), _black);
            Part(cables, "Fiche_Mur", plug, new Vector3(CornerX - 0.012f, 0.28f, -1.02f), _white).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CablePart(cables, "Cable_Multiprise", 0.0045f, _white, new Vector3(CornerX - 0.045f, 0.28f, -1.02f), new Vector3(2.1f, 0.24f, -1.04f), new Vector3(2.1f, 0.06f, -1.12f), new Vector3(2.0f, 0.006f, -1.2f), new Vector3(1.88f, 0.008f, -1.2f), new Vector3(1.86f, 0.02f, -1.14f));
            CablePart(cables, "Cable_Ordinateur", 0.004f, _black, Socket(1) + Vector3.up * 0.03f, new Vector3(1.92f, 0.13f, -1.0f), new Vector3(2.08f, 0.05f, -0.86f), new Vector3(2.13f, 0.2f, -0.6f), new Vector3(2.165f, 0.7f, -0.46f), new Vector3(2.13f, 0.84f, -0.42f), new Vector3(2.05f, 0.84f, -0.42f));
            CablePart(cables, "Cable_Ecran", 0.004f, _black, Socket(2) + Vector3.up * 0.03f, new Vector3(1.94f, 0.12f, -0.9f), new Vector3(2.05f, 0.02f, -0.74f), new Vector3(2.12f, 0.12f, -0.3f), new Vector3(2.165f, 0.6f, 0.05f), new Vector3(2.155f, 0.9f, 0.2f), new Vector3(1.99f, 0.98f, 0.22f));
            CablePart(cables, "Cable_Lampe", 0.0035f, _black, Socket(3) + Vector3.up * 0.03f, new Vector3(1.93f, 0.1f, -0.8f), new Vector3(2.02f, 0.012f, -0.6f), new Vector3(2.1f, 0.05f, 0.1f), new Vector3(2.165f, 0.4f, 0.55f), new Vector3(2.15f, 0.77f, 0.66f), new Vector3(2.02f, 0.757f, 0.69f));
        }

        private PowerPanelView _panel;
        private RockerDeviceVisual _door;

        /// <summary>L'électricien, caché tant que personne ne l'appelle. La porte et le tableau sont toujours à la même distance l'un de l'autre.</summary>
        private void BuildElectrician(GameObject corner)
        {
            GameObject root = Group(corner, "Electricien");
            Transform Step(string name, float x, float z, float yaw) => Group(root, name, new Vector3(x, 0f, z), yaw).transform;
            var path = new Object[] { Step("Dehors", -0.9f, -CornerZ - 1.5f, 0f), Step("Entree", -0.9f, -CornerZ + 0.75f, 0f), Step("Tableau", 0.42f, -CornerZ + 0.56f, 180f) };
            GameObject body = Group(root, "Personnage");
            var look = (AvatarView)PrefabUtility.InstantiatePrefab(_outside.Avatar, body.transform);
            CapsuleCollider shape = body.AddComponent<CapsuleCollider>();
            shape.enabled = false; // solide seulement au tableau : il ne coince personne dans l'entrée
            shape.radius = 0.27f;
            shape.height = 1.62f;
            shape.center = new Vector3(0f, 0.82f, 0f);

            // Bras tendu, la main est au bout de l'axe -Y.
            Material yellow = _art.Lit("Outil_Jaune", new Color32(240, 184, 36, 255), 0.4f), rubber = _art.Lit("Outil_Noir", new Color32(28, 30, 34, 255), 0.3f);
            GameObject driver = Group(look.RightArm.gameObject, "Visseuse", new Vector3(0f, -0.4f, 0.01f));
            Box(driver, "Moteur_Visseuse", new Vector3(0.05f, 0.13f, 0.055f), new Vector3(0f, -0.05f, 0.05f), yellow, 0.01f);
            Box(driver, "Mandrin", new Vector3(0.03f, 0.05f, 0.03f), new Vector3(0f, -0.14f, 0.05f), rubber, 0.006f);
            Box(driver, "Embout", new Vector3(0.007f, 0.07f, 0.007f), new Vector3(0f, -0.2f, 0.05f), _metal, 0.001f);
            Box(driver, "Manche_Visseuse", new Vector3(0.034f, 0.045f, 0.1f), new Vector3(0f, -0.02f, -0.02f), rubber, 0.008f);
            Box(driver, "Batterie", new Vector3(0.055f, 0.085f, 0.04f), new Vector3(0f, -0.03f, -0.085f), rubber, 0.006f);
            GameObject tester = Group(look.LeftArm.gameObject, "Testeur", new Vector3(0f, -0.42f, 0.05f));
            Box(tester, "Boitier_Testeur", new Vector3(0.08f, 0.15f, 0.034f), Vector3.zero, yellow, 0.008f);
            Box(tester, "Ecran_Testeur", new Vector3(0.056f, 0.04f, 0.002f), new Vector3(0f, 0.035f, 0.018f), _art.Emissive("Ecran_Testeur", new Color32(150, 236, 170, 255), 1.1f), 0f);
            Box(tester, "Molette_Testeur", new Vector3(0.036f, 0.036f, 0.01f), new Vector3(0f, -0.03f, 0.02f), rubber, 0.006f);
            driver.SetActive(false);
            tester.SetActive(false);

            GameObject arc = Group(root, "Etincelles", new Vector3(0.4f, 1.36f, -CornerZ + 0.17f));
            var sparks = arc.AddComponent<ParticleSystem>();
            sparks.Stop();
            ParticleSystem.MainModule main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.0025f, 0.006f);
            main.gravityModifier = 0.8f;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule cone = sparks.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.angle = 55f;
            cone.radius = 0.01f;
            var streaks = arc.GetComponent<ParticleSystemRenderer>();
            streaks.sharedMaterial = _art.Emissive("Etincelle_Choc", new Color32(255, 188, 96, 255), 7f);
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.03f;
            streaks.lengthScale = 1f;
            streaks.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light flash = PointLight(arc, "Eclair", new Vector3(0f, 0f, 0.05f), new Color(0.72f, 0.84f, 1f), 0f, 2.4f, false);
            flash.enabled = false;
            root.AddComponent<ElectricianView>().Set("avatar", look).Set("body", body).Set("solid", shape).Set("panel", _panel).Set("door", _door).Set("path", path).Set("driver", driver).Set("tester", tester).Set("sparks", sparks).Set("flash", flash);
        }

        /// <summary>Compteur, disjoncteur de branchement et coffret. L'écran et les voyants montrent la consommation en direct.</summary>
        private DeviceView BuildPowerPanel(GameObject parent)
        {
            _products.Place("tableau", parent);
            Collider(parent, new Vector3(0.36f, 0.72f, 0.12f), new Vector3(0f, 0f, -0.05f));

            Material segmentOff = _art.Lit("Voyant_Eteint", new Color32(40, 45, 54, 255), 0.4f);
            Mesh segment = Blocks("Tableau_Segment", 0.0008f, new Block(new Vector3(0.0074f, 0.009f, 0.002f), Vector3.zero));
            var segments = new Object[14];
            for (int i = 0; i < segments.Length; i++) // vu de face, de gauche à droite
                segments[i] = Part(parent, "Segment_" + (i + 1), segment, new Vector3(-0.066f + (i - 6.5f) * 0.0091f, 0.241f, -0.0818f), segmentOff).GetComponent<Renderer>();

            // Écran : cinq chiffres à sept segments, puis « W »
            Box(parent, "Ecran_Fond", new Vector3(0.12f, 0.05f, 0.0006f), new Vector3(-0.066f, 0.284f, -0.0837f), _art.Emissive("Compteur_Ecran", new Color32(150, 196, 128, 255), 0.42f), 0f);
            Material ink = _art.Lit("Compteur_Chiffres", new Color32(20, 30, 20, 255), 0.2f);
            Mesh[] glyphs = Enumerable.Range(0, 10).Select(digit => _art.Save(Digit(digit))).ToArray();
            var digits = new Object[5];
            for (int i = 0; i < digits.Length; i++)
            {
                GameObject place = Group(parent, "Chiffre_" + (i + 1), new Vector3(-0.108f + i * 0.0178f, 0.281f, -0.0843f));
                digits[i] = place.AddComponent<MeshFilter>();
                place.AddComponent<MeshRenderer>().sharedMaterial = ink;
            }
            const float unit = -0.0145f;
            Part(parent, "Watts", Blocks("Compteur_W", 0f, new Block(new Vector3(0.0018f, 0.013f, 0.0003f), new Vector3(-0.0052f, 0f, 0f)), new Block(new Vector3(0.0018f, 0.013f, 0.0003f), new Vector3(0.0052f, 0f, 0f)),
                new Block(new Vector3(0.0018f, 0.008f, 0.0003f), new Vector3(0f, -0.0025f, 0f)), new Block(new Vector3(0.012f, 0.0018f, 0.0003f), new Vector3(0f, -0.0065f, 0f))), new Vector3(unit, 0.2755f, -0.0843f), ink);
            GameObject pulse = Box(parent, "Impulsion", new Vector3(0.006f, 0.006f, 0.002f), new Vector3(-0.004f, 0.214f, -0.0836f), segmentOff, 0.001f);

            GameObject pivot = Group(parent, "Levier", new Vector3(0.096f, 0.23f, -0.076f));
            Part(pivot, "Manette", Blocks("Tableau_Levier", 0.003f, new Block(new Vector3(0.04f, 0.018f, 0.032f), new Vector3(0f, 0f, -0.012f))), Vector3.zero, _art.Lit("Tableau_Manette", new Color32(34, 92, 200, 255), 0.5f));
            GameObject lamp = Part(parent, "Voyant", Lathe("Tableau_Voyant", 24, new Vector2(0f, 0.004f), new Vector2(0.005f, 0.003f), new Vector2(0.007f, 0f)), new Vector3(0.1225f, 0.26f, -0.0745f), segmentOff);
            lamp.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // Porte fumée du coffret, fils que l'électricien en sort, et un voyant par palier de puissance.
            GameObject cover = Group(parent, "Porte_Coffret", new Vector3(-0.165f, -0.148f, -0.1205f));
            Box(cover, "Vitre_Coffret", new Vector3(0.33f, 0.384f, 0.004f), new Vector3(0.165f, 0f, 0f), _art.Transparent("Coffret_Fume", new Color(0.1f, 0.13f, 0.16f, 0.34f), 0.9f, true), 0.0015f);
            foreach (float y in new[] { -0.187f, 0.187f }) Box(cover, "Cadre_Coffret", new Vector3(0.334f, 0.012f, 0.03f), new Vector3(0.165f, y, 0.012f), _white, 0.002f);
            foreach (float x in new[] { 0.004f, 0.326f }) Box(cover, "Cadre_Coffret_Cote", new Vector3(0.01f, 0.386f, 0.03f), new Vector3(x, 0f, 0.012f), _white, 0.002f);
            Box(cover, "Poignee_Coffret", new Vector3(0.012f, 0.06f, 0.014f), new Vector3(0.31f, 0f, -0.007f), _metal, 0.003f);
            GameObject wires = Group(parent, "Fils_Sortis");
            var tints = new[] { new Color32(196, 52, 44, 255), new Color32(44, 92, 190, 255), new Color32(222, 186, 50, 255), new Color32(120, 74, 48, 255) };
            for (int i = 0; i < 6; i++)
            {
                float x = -0.1f + i * 0.036f, low = -0.2f - 0.035f * (i * 7 % 4), far = -0.16f - 0.018f * (i * 5 % 4);
                CablePart(wires, "Fil_Coffret_" + (i + 1), 0.0028f, _art.Lit("Fil_Coffret_" + (i % 4), tints[i % 4], 0.4f), new Vector3(x, -0.07f, -0.112f), new Vector3(x + 0.004f, -0.085f, far), new Vector3(x + 0.012f, low, far - 0.02f), new Vector3(x + 0.02f, low + 0.03f, far + 0.01f), new Vector3(x + 0.016f, -0.236f, -0.114f));
            }
            wires.SetActive(false);
            Material levelOn = _art.Emissive("Voyant_Palier", new Color32(80, 176, 255, 255), 2.4f);
            var levels = new Object[3];
            for (int i = 0; i < levels.Length; i++) levels[i] = Box(parent, "Palier_" + (i + 1), new Vector3(0.022f, 0.007f, 0.004f), new Vector3(-0.094f + i * 0.028f, 0.345f, -0.0195f), segmentOff, 0.001f).GetComponent<Renderer>();

            DeviceView device = Device(parent, EnergyCatalog.BreakerId, "le courant", null, true, true).Set("turnOnText", "Remettre").Set("turnOffText", "Couper")
                .Set("onSound", SoundId.Disjoncteur).Set("offSound", SoundId.Disjoncteur);
            parent.AddComponent<RockerDeviceVisual>().Set("device", device).Set("rocker", pivot.transform)
                .Set("onAngles", new Vector3(38f, 0f, 0f)).Set("offAngles", new Vector3(-38f, 0f, 0f)).Set("duration", 0.06f);
            Glow(lamp, device, "Voyant_Courant", new Color32(120, 255, 150, 255), 2.4f, _art.Emissive("Voyant_Coupure", new Color32(255, 60, 44, 255), 2.6f));
            _panel = parent.AddComponent<PowerPanelView>().Set("cover", cover.transform).Set("wires", wires).Set("levels", levels).Set("levelOn", levelOn).Set("segments", segments).Set("off", segmentOff)
                .Set("normal", _art.Emissive("Segment_Normal", new Color32(110, 240, 150, 255), 1.5f)).Set("high", _art.Emissive("Segment_Haut", new Color32(255, 186, 84, 255), 1.7f))
                .Set("overload", _art.Emissive("Segment_Surcharge", new Color32(255, 60, 44, 255), 2.2f))
                .Set("digits", digits).Set("glyphs", glyphs.Cast<Object>().ToArray()).Set("pulse", pulse.GetComponent<Renderer>());
            return device;
        }

        /// <summary>Chiffre à sept segments, haut de 2,4 cm.</summary>
        private static Mesh Digit(int value)
        {
            // Haut, haut droite, bas droite, bas, bas gauche, haut gauche, milieu
            string[] lit = { "1111110", "0110000", "1101101", "1111001", "0110011", "1011011", "1011111", "1110000", "1111111", "1111011" };
            const float w = 0.0106f, h = 0.0115f, thick = 0.0021f, deep = 0.0003f;
            Vector3 flat = new Vector3(w - thick, thick, deep), tall = new Vector3(thick, h - thick, deep);
            var places = new[]
            {
                new Block(flat, new Vector3(0f, h, 0f)), new Block(tall, new Vector3(w / 2f, h / 2f, 0f)), new Block(tall, new Vector3(w / 2f, -h / 2f, 0f)), new Block(flat, new Vector3(0f, -h, 0f)),
                new Block(tall, new Vector3(-w / 2f, -h / 2f, 0f)), new Block(tall, new Vector3(-w / 2f, h / 2f, 0f)), new Block(flat, Vector3.zero)
            };
            return Blocks("Chiffre_" + value, 0f, places.Where((block, i) => lit[value][i] == '1').ToArray());
        }
    }
}
