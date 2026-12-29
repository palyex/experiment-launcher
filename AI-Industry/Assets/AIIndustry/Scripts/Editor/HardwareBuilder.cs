using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit tout ce qui sert au montage : le PC que le joueur pose où il veut, les cartons, les prises et la box.
    /// Repère d'une machine : X de l'arrière vers la façade, Y vers le haut, côté ouvert vers -Z ; origine en bas à l'arrière.
    /// </summary>
    internal sealed class HardwareBuilder : SceneBuilder
    {
        /// <summary>Pièce qui porte chaque catégorie. Dans l'ordre : une pièce qui en porte d'autres vient avant elles.</summary>
        private static readonly (ComponentCategory Part, ComponentCategory? Support)[] Mounts =
        {
            (ComponentCategory.Case, null),
            (ComponentCategory.PowerSupply, ComponentCategory.Case),
            (ComponentCategory.Motherboard, ComponentCategory.Case),
            (ComponentCategory.Processor, ComponentCategory.Motherboard),
            (ComponentCategory.Cooler, ComponentCategory.Motherboard),
            (ComponentCategory.Memory, ComponentCategory.Motherboard),
            (ComponentCategory.Storage, ComponentCategory.Motherboard),
            (ComponentCategory.GraphicsCard, ComponentCategory.Motherboard)
        };

        private const int Ports = 8;
        private const float PortGap = 0.0178f;

        private readonly ProductBuilder _products;
        private readonly ProductModelLibrary _models;
        public ProductModelLibrary Models => _models;
        private readonly CoolerScreen _screen;
        private readonly Material _steel, _hologram, _reachable, _tooFar;

        /// <summary>Prefab du carton de livraison.</summary>
        public CartonView Carton { get; }

        /// <summary>Prefabs d'un PC et d'un serveur à monter.</summary>
        private MachineView Machine { get; }
        private MachineView Server { get; }

        /// <summary>Prefab d'une multiprise posée.</summary>
        private PowerStripView Strip { get; }

        public HardwareBuilder(ArtLibrary art, ProductBuilder products, ProductModelLibrary models) : base(art)
        {
            _products = products;
            _models = models;
            _steel = products.Material("Acier");
            _hologram = art.Transparent("Apercu_Piece", new Color(0.45f, 0.72f, 1f, 0.3f), 0f, false);
            _reachable = art.Emissive("Prise_A_Portee", new Color32(84, 236, 150, 255), 2.4f);
            _tooFar = art.Emissive("Prise_Trop_Loin", new Color32(255, 78, 58, 255), 2.4f);
            Carton = BuildCarton();
            _screen = BuildScreen();
            Machine = BuildMachine("PC", false);
            Server = BuildMachine("Serveur", true);
            Strip = BuildStrip();
        }

        // ---------- PC du joueur ----------

        /// <summary>Endroit où apparaissent les PC du joueur, copies du prefab.</summary>
        public void BuildMachines(GameObject parent) => parent.AddComponent<MachinesView>().Set("displayName", "PC").Set("prefab", Machine).Set("serverPrefab", Server);

        private MachineView BuildMachine(string name, bool isServer)
        {
            var machine = new GameObject(name);
            GameObject place = Group(machine, "Place"), chassis = Group(place, "Chassis");
            GameObject screw = BuildScrew(chassis);
            AssemblyTools tools = BuildTools(chassis);
            var slots = new Dictionary<ComponentCategory, PartSlot>();
            foreach ((ComponentCategory part, ComponentCategory? support) in Mounts)
            {
                PartSlot slot = Group(chassis, "Place_" + part).AddComponent<PartSlot>().Set("models", _models).Set("category", part).Set("screw", screw).Set("tools", tools).Set("hologram", _hologram).Set("isServer", isServer);
                if (support != null) slot.Set("support", slots[support.Value]);
                slots.Add(part, slot);
            }

            PowerCable[] cables =
            {
                PowerCable(chassis, "Cable_Carte_Mere", 12, Vector3.up, new Vector3(0.012f, 0.054f, 0.014f)),
                PowerCable(chassis, "Cable_Processeur", 4, Vector3.right, new Vector3(0.02f, 0.011f, 0.014f)),
                PowerCable(chassis, "Cable_Carte_Graphique", 8, Vector3.right, new Vector3(0.038f, 0.011f, 0.014f))
            };

            MachineView view = machine.AddComponent<MachineView>().Set("displayName", "votre PC").Set("isServer", isServer)
                .Set("place", place.transform).Set("film", BuildFilm(chassis)).Set("coolerScreen", _screen).Set("chassis", chassis.transform)
                .Set("slots", slots.Values.ToArray()).Set("charm", Group(chassis, "Anneau_Charm").AddComponent<CharmHook>().Set("models", _models)).Set("cables", cables).Set("assemblyCamera", BuildCamera(place, isServer)).Set("sparkle", BuildSparkle(machine))
                .Set("powerCord", WallCord(machine, "Cordon_Secteur", "fiche-appareil", "fiche-secteur", 0.0038f)).Set("powerSleeve", _products.Material("CableNoir"))
                .Set("networkCord", WallCord(machine, "Cordon_Internet", "fiche-reseau", "fiche-reseau", 0.0029f)).Set("networkSleeve", _products.Material("CableBleu"))
                .Set("fan", Loop(chassis, "Souffle", "BoucleVentilateur", isServer ? 0.13f : 0.11f, 2.5f, 0.5f, 0.5f, isServer ? 6f : 5f));
            SetSleeves(view, ("", "Noir"), ("cables-jojo", "CableRouge"), ("cordon-jojo", "CableRouge"), ("reseau-jojo", "CableRouge"), ("cables-palyex", "CablePalyex"), ("cordon-palyex", "CablePalyex"), ("reseau-palyex", "CablePalyex"), ("cables-blancs", "Blanc"), ("cables-corail", "Corail"), ("cables-bleus", "Bleu"), ("cables-or", "Or"), ("cables-noirs", "Noir"), ("cables-violets", "Violet"), ("cables-menthe", "Menthe"), ("cables-roses", "Rose"), ("cables-sapin", "Sapin"), ("cables-aurore", "Polaire"),
                ("cordon-corail-3", "CableCorail"), ("cordon-blanc-5", "CableBlanc"), ("reseau-blanc-5", "CableBlanc"), ("reseau-violet-10", "CableViolet"),
                ("cordon-violet-8", "CableViolet"), ("reseau-corail-5", "CableCorail"), ("reseau-blanc-20", "CableBlanc"),
                ("cables-lagon", "CableLagon"), ("cables-lave", "CableLave"), ("cordon-lagon-12", "CableLagon"), ("reseau-lagon-20", "CableLagon"));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(machine, ArtLibrary.Root + $"/Prefabs/{name}.prefab");
            Object.DestroyImmediate(machine);
            return prefab.GetComponent<MachineView>();
        }

        /// <summary>Câble entre le PC et le mur, avec une vraie fiche à chaque bout.</summary>
        internal CordView WallCord(GameObject machine, string name, string start, string end, float radius)
        {
            PowerCable cable = PowerCable(machine, name, 1, Vector3.up, Vector3.one * 0.01f);
            cable.Set("strandRadius", radius).Set("startPlug", _products.Place(start, cable.gameObject).transform).Set("endPlug", _products.Place(end, cable.gameObject).transform);
            return cable.gameObject.AddComponent<CordView>().Set("radius", radius);
        }

        // ---------- Prises ----------

        /// <summary>Rend une prise murale utilisable : la plaque est au point (0, 0, 0) et regarde vers -Z.</summary>
        public void MakeSocket(GameObject socket, string id, int extraRank)
        {
            GameObject plug = Group(socket, "Point_Fiche", new Vector3(0f, 0f, -0.0105f));
            Collider(socket, new Vector3(0.16f, 0.16f, 0.05f), new Vector3(0f, 0f, -0.02f));
            Marker(socket, id, SocketKind.Power, plug.transform, new Vector3(0f, 0f, -0.011f), 0.062f);
            socket.GetComponent<SocketView>().Set("extraRank", extraRank);
        }

        /// <summary>Box internet ou répétiteur, au mur. Ses huit ports sont dessous, un par PC.</summary>
        /// <param name="drop">Hauteur au-dessus de la plinthe : la fibre y descend tout droit. 0 : elle part le long du mur.</param>
        public void BuildInternetBox(GameObject box, string id, float drop = 0f)
        {
            Part(box, "Coque", Soft("Box_Coque", new Vector3(0.23f, 0.17f, 0.04f), 0.018f), new Vector3(0f, 0f, -0.024f), _products.Material("Blanc"));
            Part(box, "Bandeau", Blocks("Box_Bandeau", 0.001f, new Block(new Vector3(0.19f, 0.003f, 0.002f), new Vector3(0f, -0.045f, -0.0445f))), Vector3.zero, _products.Material("Gris"));
            Material on = _art.Emissive("Box_Voyant", new Color32(110, 190, 255, 255), 2.6f);
            for (int i = 0; i < 4; i++) Box(box, "Voyant_" + (i + 1), new Vector3(0.008f, 0.003f, 0.002f), new Vector3(-0.082f + i * 0.018f, -0.058f, -0.0445f), on, 0f);
            Part(box, "Port", Blocks("Box_Port", 0.001f, Enumerable.Range(0, Ports).Select(i => new Block(new Vector3(0.0145f, 0.006f, 0.016f), new Vector3((i - (Ports - 1) / 2f) * PortGap, -0.085f, -0.024f))).ToArray()), Vector3.zero, _black);
            if (drop > 0f) CablePart(box, "Fibre", 0.0022f, _white, new Vector3(-0.1f, -0.08f, -0.012f), new Vector3(-0.1f, -0.2f, -0.006f), new Vector3(-0.1f, -drop, -0.006f));
            else CablePart(box, "Fibre", 0.0022f, _white, new Vector3(-0.1f, -0.08f, -0.012f), new Vector3(-0.1f, -0.2f, -0.006f), new Vector3(-0.1f, -0.54f, -0.006f), new Vector3(0.08f, -0.555f, -0.016f), new Vector3(0.55f, -0.555f, -0.016f));
            GameObject plug = Group(box, "Point_Fiche", new Vector3(-(Ports - 1) / 2f * PortGap, -0.0885f, -0.024f));
            plug.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Collider(box, new Vector3(0.26f, 0.24f, 0.06f), new Vector3(0f, -0.02f, -0.024f));
            Marker(box, id, SocketKind.Network, plug.transform, new Vector3(0f, -0.092f, -0.024f), 0.03f).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            box.GetComponent<SocketView>().Set("ports", Ports).Set("portGap", PortGap);
        }

        /// <summary>Anneau lumineux qui apparaît quand le joueur tient le bon câble.</summary>
        private GameObject Marker(GameObject socket, string id, SocketKind kind, Transform plug, Vector3 position, float radius)
        {
            GameObject marker = Group(socket, "Repere", position);
            Part(marker, "Anneau", Lathe(kind == SocketKind.Power ? "Repere_Prise" : "Repere_Box", 48, new Vector2(radius, 0f), new Vector2(radius, 0.004f), new Vector2(radius + 0.007f, 0.004f), new Vector2(radius + 0.007f, 0f)), Vector3.zero, _reachable).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            marker.SetActive(false);
            socket.AddComponent<SocketView>().Set("displayName", kind == SocketKind.Power ? "Prise" : "Box internet").Set("socketId", id).Set("kind", kind).Set("plugPoint", plug)
                .Set("marker", marker.transform.GetChild(0).GetComponent<Renderer>()).Set("reachable", _reachable).Set("tooFar", _tooFar);
            return marker;
        }

        // ---------- Cartons ----------

        public void BuildRoomItems(GameObject parent)
        {
            var root = new GameObject("Objet_Pose");
            RoomItemView item = root.AddComponent<RoomItemView>().Set("displayName", "Objet posé").Set("models", _models).Set("carton", PlaceCarton(root)).Set("body", root.AddComponent<BoxCollider>());
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(item.gameObject, ArtLibrary.Root + "/Prefabs/ObjetPose.prefab");
            Object.DestroyImmediate(root);
            parent.AddComponent<RoomItemsView>().Set("displayName", "Objets posés").Set("prefab", prefab.GetComponent<RoomItemView>()).Set("strip", Strip);
        }

        /// <summary>Prefab d'une multiprise posée : son modèle arrive avec le produit, seuls le câble et le repère sont communs.</summary>
        private PowerStripView BuildStrip()
        {
            var root = new GameObject("Multiprise_Posee");
            GameObject marker = Group(root, "Repere", new Vector3(0f, 0.075f, 0f));
            Renderer ring = Part(marker, "Anneau", Lathe("Repere_Multiprise", 48, new Vector2(0.062f, 0f), new Vector2(0.062f, 0.004f), new Vector2(0.069f, 0.004f), new Vector2(0.069f, 0f)), Vector3.zero, _reachable).GetComponent<Renderer>();
            marker.SetActive(true);
            ring.gameObject.SetActive(false);
            PowerStripView view = root.AddComponent<PowerStripView>().Set("displayName", "Multiprise").Set("kind", SocketKind.Power).Set("plugPoint", root.transform)
                .Set("marker", ring).Set("reachable", _reachable).Set("tooFar", _tooFar).Set("models", _models).Set("body", root.AddComponent<BoxCollider>())
                .Set("cord", WallCord(root, "Cable_Mural", "fiche-appareil", "fiche-secteur", 0.0042f)).Set("darkSleeve", _products.Material("CableNoir")).Set("lightSleeve", _products.Material("CableBlanc"));
            // Chargée, elle rougeoie et l'air fume au-dessus.
            ParticleSystem haze = AccidentBuilder.Column(root, "Fumee", 40, 1.6f, 2.8f, 0.12f, 0.26f, 0.02f, 0.05f, 10f, -0.01f, new Color(0.8f, 0.8f, 0.82f, 0.2f), _art.SnowDust("Neige_Poudre"), 4f);
            haze.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            view.Set("haze", haze).Set("glow", PointLight(root, "Chaleur", new Vector3(0f, 0.12f, 0f), new Color(1f, 0.32f, 0.1f), 0f, 1.1f, false));
            foreach (Renderer part in root.transform.Find("Cable_Mural").GetComponentsInChildren<Renderer>(true)) part.enabled &= !IsChildOf(part.transform, "fiche-appareil"); // de ce côté, le câble sort de la coque
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ArtLibrary.Root + "/Prefabs/MultiprisePosee.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PowerStripView>();
        }

        private static bool IsChildOf(Transform item, string name)
        {
            for (Transform step = item; step != null; step = step.parent) if (step.name.StartsWith(name)) return true;
            return false;
        }

        public CartonView PlaceCarton(GameObject parent) => ((GameObject)PrefabUtility.InstantiatePrefab(Carton.gameObject, parent.transform)).GetComponent<CartonView>();

        /// <summary>Carton d'un mètre de côté, mis à la bonne taille par le jeu : fermé, ouvert ou plié.</summary>
        private CartonView BuildCarton()
        {
            Material card = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f);
            Material inside = _art.Lit("Carton_Interieur", new Color32(158, 118, 78, 255), 0.05f), edge = _art.Lit("Carton_Tranche", new Color32(132, 96, 62, 255), 0.05f);
            Material tape = _art.Lit("Ruban_Adhesif", new Color32(208, 180, 134, 255), 0.55f), band = _art.Lit("Ruban_Boutique", new Color32(232, 86, 54, 255), 0.5f);
            var root = new GameObject("Carton");

            GameObject closed = Group(root, "Ferme");
            Box(closed, "Boite", Vector3.one, new Vector3(0f, 0.5f, 0f), card, 0.008f);
            Part(closed, "Fente", Blocks("Carton_Fente", 0f, new Block(new Vector3(0.985f, 0.0015f, 0.008f), new Vector3(0f, 1.0002f, 0f))), Vector3.zero, edge);
            Part(closed, "Ruban", Blocks("Carton_Ruban", 0f,
                new Block(new Vector3(1.003f, 0.003f, 0.15f), new Vector3(0f, 1f, 0f)),
                new Block(new Vector3(0.003f, 0.24f, 0.15f), new Vector3(0.5005f, 0.88f, 0f)), new Block(new Vector3(0.003f, 0.24f, 0.15f), new Vector3(-0.5005f, 0.88f, 0f))), Vector3.zero, tape);
            Part(closed, "Marque", Blocks("Carton_Marque", 0f,
                new Block(new Vector3(1.002f, 0.07f, 1.002f), new Vector3(0f, 0.13f, 0f))), Vector3.zero, band);

            const float wall = 0.014f;
            GameObject open = Group(root, "Ouvert");
            Part(open, "Parois", Blocks("Carton_Parois", 0f,
                new Block(new Vector3(1f, 1f, wall), new Vector3(0f, 0.5f, -0.5f + wall / 2f)), new Block(new Vector3(1f, 1f, wall), new Vector3(0f, 0.5f, 0.5f - wall / 2f)),
                new Block(new Vector3(wall, 1f, 1f), new Vector3(-0.5f + wall / 2f, 0.5f, 0f)), new Block(new Vector3(wall, 1f, 1f), new Vector3(0.5f - wall / 2f, 0.5f, 0f))), Vector3.zero, card);
            Part(open, "Fond", Blocks("Carton_Fond", 0f, new Block(new Vector3(0.97f, 0.02f, 0.97f), new Vector3(0f, 0.02f, 0f)),
                new Block(new Vector3(0.972f, 0.97f, 0.002f), new Vector3(0f, 0.49f, 0.5f - wall - 0.001f)), new Block(new Vector3(0.972f, 0.97f, 0.002f), new Vector3(0f, 0.49f, -0.5f + wall + 0.001f)),
                new Block(new Vector3(0.002f, 0.97f, 0.972f), new Vector3(0.5f - wall - 0.001f, 0.49f, 0f)), new Block(new Vector3(0.002f, 0.97f, 0.972f), new Vector3(-0.5f + wall + 0.001f, 0.49f, 0f))), Vector3.zero, inside);
            Mesh longFlap = Blocks("Carton_Rabat_Long", 0f, new Block(new Vector3(0.99f, wall, 0.46f), new Vector3(0f, 0f, 0.23f))), shortFlap = Blocks("Carton_Rabat_Court", 0f, new Block(new Vector3(0.97f, wall, 0.3f), new Vector3(0f, 0f, 0.15f)));
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                GameObject flap = Part(open, "Rabat_" + (i + 1), i % 2 == 0 ? longFlap : shortFlap, Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.495f) + Vector3.up * 0.995f, card);
                flap.transform.localRotation = Quaternion.Euler(i % 2 == 0 ? 38f : 24f, yaw, 0f);
            }

            GameObject flat = Group(root, "Plie");
            Part(flat, "Feuilles", Blocks("Carton_Feuilles", 0f,
                new Block(new Vector3(1f, 0.36f, 1f), new Vector3(0f, 0.18f, 0f)), new Block(new Vector3(0.985f, 0.36f, 0.99f), new Vector3(0.006f, 0.64f, 0.004f)),
                new Block(new Vector3(0.47f, 0.16f, 0.3f), new Vector3(-0.25f, 0.9f, 0.34f)), new Block(new Vector3(0.47f, 0.16f, 0.3f), new Vector3(0.25f, 0.9f, 0.34f))), Vector3.zero, card);
            Part(flat, "Plis", Blocks("Carton_Plis", 0f,
                new Block(new Vector3(0.96f, 0.26f, 0.97f), new Vector3(0f, 0.41f, 0f)), new Block(new Vector3(0.006f, 0.02f, 0.99f), new Vector3(0.18f, 0.815f, 0f)), new Block(new Vector3(0.98f, 0.02f, 0.008f), new Vector3(0f, 0.815f, 0.18f))), Vector3.zero, edge);

            // Étiquette de la boutique avec la photo du produit
            GameObject photo = Part(root, "Photo", Picture("Carton_Photo", 1f, 1f), Vector3.zero, _art.Transparent("Carton_Photo", Color.white, 0.2f, true));
            Part(photo, "Etiquette", Picture("Carton_Etiquette", 1.06f, 1.06f), new Vector3(0f, 0f, 0.0007f), _products.Material("Etiquette"));
            foreach (Renderer item in photo.GetComponentsInChildren<Renderer>()) item.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            root.AddComponent<CartonView>().Set("models", _models).Set("shapes", new Object[] { closed.transform, open.transform, flat.transform }).Set("photo", photo.GetComponent<Renderer>());
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ArtLibrary.Root + "/Prefabs/Carton.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CartonView>();
        }

        // ---------- Détails du PC ----------

        /// <summary>Vis cruciforme, tête vers -Z. Copiée sur chaque trou de la carte mère.</summary>
        private GameObject BuildScrew(GameObject machine)
        {
            GameObject screw = Group(machine, "Vis_Modele");
            Part(screw, "Tete", Lathe("Vis_Tete", 18, new Vector2(0f, 0.0018f), new Vector2(0.0022f, 0.0016f), new Vector2(0.0034f, 0.0006f), new Vector2(0.0034f, 0f)), Vector3.zero, _steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Part(screw, "Croix", Blocks("Vis_Croix", 0f,
                new Block(new Vector3(0.0034f, 0.0007f, 0.0004f), new Vector3(0f, 0f, -0.0018f)), new Block(new Vector3(0.0007f, 0.0034f, 0.0004f), new Vector3(0f, 0f, -0.0018f))), Vector3.zero, _black);
            screw.SetActive(false);
            return screw;
        }

        /// <summary>Tournevis, seringue et pâte. Chaque place en fait sa copie quand elle en a besoin.</summary>
        private AssemblyTools BuildTools(GameObject machine)
        {
            GameObject holder = Group(machine, "Outils_Modele");
            Transform Tool(string id, GameObject parent) => _products.Place(id, parent).transform;
            Transform syringe = Tool("outil-seringue", holder);
            AssemblyTools tools = holder.AddComponent<AssemblyTools>().Set("screwdriver", Tool("outil-tournevis", holder)).Set("syringe", syringe).Set("plunger", Tool("outil-piston", syringe.gameObject)).Set("paste", Tool("outil-pate", holder));
            foreach (Collider item in holder.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(item);
            holder.SetActive(false);
            return tools;
        }

        /// <summary>Prefab de l'écran d'une pompe : un disque juste devant la vitre du modèle, à l'intérieur de son anneau lumineux.</summary>
        private CoolerScreen BuildScreen()
        {
            var root = new GameObject("Ecran_Watercooling");
            root.transform.localPosition = new Vector3(0f, 0f, -0.0417f);
            root.AddComponent<MeshFilter>().sharedMesh = _art.Save(Disc("Ecran_Pompe", 0.0252f, 48)); // sans fichier, le prefab perdrait sa forme
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _art.Unlit("Ecran_Pompe", Color.black);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject panel = Group(root, "Affichage");
            panel.SetActive(false);
            root.AddComponent<CoolerScreen>().Set("document", panel.AddComponent<UnityEngine.UIElements.UIDocument>()).Set("settings", ProjectBuilder.BuildPanelSettings())
                .Set("font", AssetDatabase.LoadAssetAtPath<Font>(ArtLibrary.Root + "/UI/Polices/Manrope_700Bold.ttf"));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ArtLibrary.Root + "/Prefabs/Ecran_Watercooling.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CoolerScreen>();
        }

        /// <summary>Studio des pièces, loin sous la rue : personne n'y va, seule sa caméra le voit.</summary>
        public PartStudio BuildStudio()
        {
            var root = new GameObject("Studio_Pieces");
            root.transform.position = new Vector3(40f, -60f, 0f);
            Material wall = _art.Lit("Studio_Pieces_Fond", new Color32(20, 26, 46, 255), 0.1f);
            const float half = 4f;
            foreach (float side in new[] { -1f, 1f })
            {
                Box(root, "Mur_X_" + side, new Vector3(0.1f, half * 2f, half * 2f), new Vector3(side * half, 0f, 0f), wall, 0f);
                Box(root, "Mur_Y_" + side, new Vector3(half * 2f, 0.1f, half * 2f), new Vector3(0f, side * half, 0f), wall, 0f);
                Box(root, "Mur_Z_" + side, new Vector3(half * 2f, half * 2f, 0.1f), new Vector3(0f, 0f, side * half), wall, 0f);
            }
            AddLights(root, 1f);
            var camera = Group(root, "Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 26f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            PartStudio studio = root.AddComponent<PartStudio>().Set("library", _models).Set("view", camera).Set("turntable", Group(root, "Plateau").transform).Set("screen", _screen);
            root.SetActive(false);
            return studio;
        }

        private void AddLights(GameObject root, float strength)
        {
            foreach ((Vector3 from, Color color, float power) in new[] { (new Vector3(-1.6f, 2f, -2.2f), new Color(1f, 0.95f, 0.88f), 62f), (new Vector3(2.2f, 0.7f, -1.8f), new Color(0.78f, 0.87f, 1f), 34f), (new Vector3(0.6f, 1.8f, 2.4f), new Color(0.62f, 0.78f, 1f), 58f) })
            {
                Light light = Group(root, "Projecteur", from).AddComponent<Light>();
                light.transform.LookAt(root.transform.position);
                light.type = LightType.Spot;
                light.spotAngle = 60f;
                light.innerSpotAngle = 30f;
                light.range = 7f;
                light.intensity = power * strength;
                light.color = color;
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>Studio de la boutique : fond uni de la couleur de la page. Ses murs ne se voient pas, ils cachent le soleil.</summary>
        public ShopStudio BuildShopStudio()
        {
            var root = new GameObject("Studio_Boutique");
            root.transform.position = new Vector3(40f, -60f, 24f);
            const float half = 6f;
            foreach (float side in new[] { -1f, 1f })
                foreach ((Vector3 size, Vector3 at) in new[] { (new Vector3(0.1f, 12f, 12f), Vector3.right), (new Vector3(12f, 0.1f, 12f), Vector3.up), (new Vector3(12f, 12f, 0.1f), Vector3.forward) })
                    Box(root, "Cache", size, at * (side * half), _black, 0f).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            AddLights(root, 0.17f); // pas d'étalonnage ici : au-delà, les blancs brûlent
            var camera = Group(root, "Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 24f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            ShopStudio studio = root.AddComponent<ShopStudio>().Set("library", _models).Set("view", camera).Set("screen", _screen)
                .Set("stageTable", Group(root, "Scene").transform).Set("shelfTable", Group(root, "Rayon").transform);
            root.SetActive(false);
            return studio;
        }

        private ProtectiveFilm BuildFilm(GameObject chassis)
        {
            GameObject holder = Group(chassis, "Film_Protection");
            holder.AddComponent<MeshFilter>();
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _art.Transparent("Film_Protection", new Color(0.5f, 0.74f, 1f, 0.3f), 0.92f, true);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ProtectiveFilm film = holder.AddComponent<ProtectiveFilm>();
            holder.SetActive(false);
            return film;
        }

        /// <summary>Éclats dorés et lueur brève, déplacés là où une pièce s'enclenche.</summary>
        private AssemblySparkle BuildSparkle(GameObject machine)
        {
            GameObject holder = Group(machine, "Eclats");
            var sparks = holder.AddComponent<ParticleSystem>();
            sparks.Stop();
            ParticleSystem.MainModule main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.008f);
            main.gravityModifier = 0.35f;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = false; // émis à la demande
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 58f;
            shape.radius = 0.04f;
            ParticleSystem.SizeOverLifetimeModule size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _art.Emissive("Eclat", new Color32(255, 206, 128, 255), 3f);
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light glow = PointLight(holder, "Lueur", new Vector3(0f, 0f, 0.12f), new Color(1f, 0.86f, 0.62f), 0f, 0.9f, false);
            return holder.AddComponent<AssemblySparkle>().Set("sparks", sparks).Set("glow", glow).Set("confetti", BuildConfetti(holder)).Set("rings", BuildRings(holder));
        }

        /// <summary>Anneaux plats de 1 m de rayon, agrandis par AssemblySparkle.</summary>
        private Object[] BuildRings(GameObject holder)
        {
            Mesh ring = _art.Save(Lathe("Onde_Montage", 72, new Vector2(0.945f, 0f), new Vector2(0.975f, 0f), new Vector2(1f, 0f)));
            Material light = _art.Transparent("Onde_Montage", new Color(1f, 0.83f, 0.5f, 0.75f), 0f, false);
            light.SetFloat("_Cull", 0f);
            var rings = new Object[4];
            for (int i = 0; i < rings.Length; i++)
            {
                GameObject root = Group(holder, "Onde_" + (i + 1));
                root.AddComponent<MeshFilter>().sharedMesh = ring;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = light;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rings[i] = renderer;
            }
            return rings;
        }

        /// <summary>Confettis de papier : ils montent, tournent et retombent doucement.</summary>
        private ParticleSystem BuildConfetti(GameObject parent)
        {
            GameObject holder = Group(parent, "Confettis");
            var paper = holder.AddComponent<ParticleSystem>();
            paper.Stop();
            ParticleSystem.MainModule main = paper.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 260;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.016f, 0.03f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.32f;
            var colors = new Gradient
            {
                mode = GradientMode.Fixed,
                colorKeys = new[]
                {
                    new GradientColorKey(new Color(1f, 0.78f, 0.28f), 0.2f), new GradientColorKey(new Color(0.36f, 0.72f, 1f), 0.4f), new GradientColorKey(new Color(0.98f, 0.44f, 0.42f), 0.6f),
                    new GradientColorKey(new Color(0.42f, 0.88f, 0.62f), 0.8f), new GradientColorKey(Color.white, 1f)
                },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            };
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            ParticleSystem.EmissionModule emission = paper.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = paper.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.12f;
            ParticleSystem.LimitVelocityOverLifetimeModule air = paper.limitVelocityOverLifetime;
            air.enabled = true;
            air.drag = 1.7f;
            ParticleSystem.RotationOverLifetimeModule spin = paper.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            ParticleSystem.SizeOverLifetimeModule size = paper.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.05f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _art.Paper("Confettis");
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.mesh = _art.Save(Picture("Confetti", 1f, 0.6f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return paper;
        }

        private PowerCable PowerCable(GameObject machine, string name, int strands, Vector3 spread, Vector3 plug)
        {
            GameObject cable = Group(machine, name);
            cable.AddComponent<MeshFilter>();
            cable.AddComponent<MeshRenderer>().sharedMaterials = new[] { _products.Material("Noir"), _products.Material("Puce") };
            cable.SetActive(false);
            return cable.AddComponent<PowerCable>().Set("strands", strands).Set("strandRadius", 0.002f).Set("spread", spread).Set("plugSize", plug);
        }

        /// <summary>Vue rapprochée du PC. Il est décalé vers la gauche : sa fiche occupe la droite de l'écran.</summary>
        private static AssemblyCamera BuildCamera(GameObject place, bool isServer)
        {
            GameObject viewPoint = Group(place, "Vue_Rapprochee", isServer ? new Vector3(0.75f, 1.35f, -2.75f) : new Vector3(0.16f, 1.12f, -0.62f));
            viewPoint.transform.localRotation = Quaternion.LookRotation((isServer ? new Vector3(0.55f, 0.98f, 0f) : new Vector3(0.16f, 0.12f, 0.02f)) - viewPoint.transform.localPosition, Vector3.up);
            GameObject holder = Group(place, "Camera_Fiche");
            var camera = holder.AddComponent<Camera>();
            camera.nearClipPlane = 0.04f;
            camera.farClipPlane = 60f;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // Lampe allumée seulement pendant que la fiche est ouverte.
            GameObject lampHolder = Group(holder, "Lampe");
            lampHolder.transform.localPosition = new Vector3(-0.35f, 0.25f, 0.05f);
            lampHolder.transform.localRotation = Quaternion.LookRotation(new Vector3(0.2f, -0.08f, 1f));
            var lamp = lampHolder.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 80f;
            lamp.innerSpotAngle = 30f;
            lamp.range = isServer ? 6f : 3f;
            lamp.color = new Color(1f, 0.97f, 0.92f);
            lamp.intensity = isServer ? 5f : 1.35f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowNearPlane = 0.1f;
            holder.SetActive(false);
            return holder.AddComponent<AssemblyCamera>().Set("viewPoint", viewPoint.transform).Set("lamp", lamp);
        }

        private void SetSleeves(MachineView view, params (string Product, string Material)[] sleeves)
        {
            var serialized = new SerializedObject(view);
            SerializedProperty list = serialized.FindProperty("sleeves");
            list.arraySize = sleeves.Length;
            for (int i = 0; i < sleeves.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("productId").stringValue = sleeves[i].Product;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue = _products.Material(sleeves[i].Material);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
