using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Intérieur des maisons où l'on vient installer un PC : la pièce, ses meubles, le bureau et ses câbles, et celui qui y habite.</summary>
    internal sealed class CustomerRoomBuilder : SceneBuilder
    {
        private const float Wall = 0.2f, Ceiling = 2.7f, DoorWidth = 1.7f, DoorHeight = 2.2f, DeskTop = 0.76f, DeskWidth = 2f, DeskDepth = 0.75f, SpotX = -0.25f;

        /// <summary>Qui ouvre la porte, et comment il est habillé.</summary>
        private static readonly Dictionary<string, (string Name, string Outfit)> s_residents = new Dictionary<string, (string, string)>
        {
            ["paillote"] = ("Moana", "peau-chocolat cheveux-chignon teinture-noir visage-joues haut-tshirt tissu-rouge court-vert pieds-chaussons"),
            ["voile"] = ("Teva", "peau-sable cheveux-courts teinture-brun visage-sourire haut-maillot tissu-bleu court-bleu pieds-baskets tete-casquette"),
            ["tortues"] = ("Hina", "peau-corail cheveux-longs teinture-noir visage-rousseur haut-tshirt tissu-vert bas-beige pieds-baskets tete-bob"),
            ["phare"] = ("Maëlle", "peau-rose cheveux-chignon teinture-blanc visage-sourire haut-pull tissu-bleu bas-noir pieds-bottes yeux-rondes"),
            ["plongee"] = ("Kai", "peau-turquoise cheveux-pics teinture-bleu visage-sourire haut-tshirt tissu-orange court-bleu pieds-palmes"),
            ["surf"] = ("Nalu", "peau-chocolat cheveux-longs teinture-blond visage-barbe court-rouge yeux-soleil"),
            ["pilotis"] = ("Leilani", "peau-sable cheveux-couettes teinture-noir visage-joues haut-costume bas-noir pieds-mocassins"),
            ["volcan"] = ("Tama", "peau-orange cheveux-pics teinture-blanc visage-moustache haut-blouse bas-gris pieds-baskets yeux-rondes")
        };

        private readonly ProductBuilder _products;
        private readonly OutsideBuilder _outside;
        private readonly Material _teak, _floor, _ivory, _ink, _brass, _glass, _mark;

        public CustomerRoomBuilder(ArtLibrary art, ProductBuilder products, OutsideBuilder outside) : base(art)
        {
            _products = products;
            _outside = outside;
            _teak = products.Material("BoisIroko");
            _floor = products.Material("BoisPonton");
            _ivory = art.Lit("Visite_Blanc", new Color32(242, 239, 230, 255), 0.35f);
            _ink = art.Lit("Visite_Noir", new Color32(24, 26, 30, 255), 0.45f);
            _brass = art.Lit("Visite_Laiton", new Color32(196, 158, 92, 255), 0.6f, 0.9f);
            _glass = products.Material("Vitrine_Verre");
            _mark = art.Emissive("Visite_Repere", new Color32(255, 158, 52, 255), 2.2f);
        }

        // ---------- Maison ----------

        /// <summary>Murs solides autour de la pièce : on y entre par la porte, pas à travers.</summary>
        public static void Enclose(GameObject house, float width, float depth, float floor)
        {
            float front = -depth / 2f + 1.1f, back = depth / 2f, middle = (front + back) / 2f, side = (width - DoorWidth) / 2f;
            foreach (float x in new[] { -1f, 1f })
            {
                Collider(house, new Vector3(side, Ceiling, Wall), new Vector3(x * (DoorWidth + side) / 2f, floor + Ceiling / 2f, front + Wall / 2f));
                Collider(house, new Vector3(Wall, Ceiling, back - front), new Vector3(x * (width - Wall) / 2f, floor + Ceiling / 2f, middle));
            }
            Collider(house, new Vector3(width, Ceiling, Wall), new Vector3(0f, floor + Ceiling / 2f, back - Wall / 2f));
            Collider(house, new Vector3(DoorWidth, Ceiling - DoorHeight, Wall), new Vector3(0f, floor + (DoorHeight + Ceiling) / 2f, front + Wall / 2f));
            Collider(house, new Vector3(width, 6f - Ceiling, back - front), new Vector3(0f, floor + (6f + Ceiling) / 2f, middle)); // la toiture
            Collider(house, new Vector3(width, 0.3f, back - front), new Vector3(0f, floor - 0.15f, middle));
        }

        public CustomerRoom BuildHouse(GameObject house, string kind, string customer, float width, float depth, float floor)
        {
            float front = -depth / 2f + 1.1f, a = front + Wall, b = depth / 2f - Wall, hx = width / 2f - Wall, middle = (a + b) / 2f;
            GameObject room = Group(house, "Piece_" + kind, new Vector3(0f, floor, 0f));
            GameObject ground = Box(room, "Parquet", new Vector3(hx * 2f, 0.04f, b - front - 0.1f), new Vector3(0f, -0.02f, (b + front + 0.1f) / 2f), _floor, 0f, true);
            Surface(ground, SoundId.PasBois);
            Box(room, "Plafond", new Vector3(hx * 2f, 0.04f, b - a), new Vector3(0f, Ceiling + 0.02f, middle), _ivory, 0f);
            for (int i = 0; i < 4; i++) Box(room, "Poutre", new Vector3(0.11f, 0.13f, b - a), new Vector3(Mathf.Lerp(-hx + 0.5f, hx - 0.5f, i / 3f), Ceiling - 0.065f, middle), _teak, 0.008f);
            foreach (float x in new[] { -1f, 1f })
            {
                Box(room, "Plinthe_Cote", new Vector3(0.018f, 0.09f, b - a), new Vector3(x * (hx - 0.009f), 0.045f, middle), _ivory, 0.004f);
                Box(room, "Plinthe_Entree", new Vector3(hx - DoorWidth / 2f - 0.04f, 0.09f, 0.018f), new Vector3(x * (hx + DoorWidth / 2f + 0.04f) / 2f, 0.045f, a + 0.009f), _ivory, 0.004f);
            }
            Box(room, "Plinthe_Fond", new Vector3(hx * 2f, 0.09f, 0.018f), new Vector3(0f, 0.045f, b - 0.009f), _ivory, 0.004f);
            Lamp(room, new Vector3(0f, Ceiling, middle - 0.1f));
            Furnish(room, customer, hx, a, b);

            GameObject desk = Group(room, "Bureau", new Vector3(0f, 0f, b - DeskDepth / 2f - 0.01f));
            Part(desk, "Plateau", Blocks("Visite_Plateau", 0.008f, new Block(new Vector3(DeskWidth, 0.045f, DeskDepth), new Vector3(0f, DeskTop - 0.0225f, 0f))), Vector3.zero, _teak);
            Part(desk, "Pieds", Blocks("Visite_Pieds", 0.006f,
                new Block(new Vector3(0.05f, 0.715f, 0.05f), new Vector3(-0.93f, 0.357f, -0.31f)), new Block(new Vector3(0.05f, 0.715f, 0.05f), new Vector3(-0.93f, 0.357f, 0.31f)),
                new Block(new Vector3(0.05f, 0.05f, 0.57f), new Vector3(-0.93f, 0.12f, 0f)), new Block(new Vector3(1.4f, 0.09f, 0.025f), new Vector3(-0.2f, 0.66f, 0.3f)),
                new Block(new Vector3(0.46f, 0.7f, 0.66f), new Vector3(0.74f, 0.365f, 0.01f))), Vector3.zero, _ivory);
            Part(desk, "Tiroirs", Blocks("Visite_Tiroirs", 0.004f, Enumerable.Range(0, 3).Select(i => new Block(new Vector3(0.42f, 0.2f, 0.016f), new Vector3(0.74f, 0.14f + i * 0.215f, -0.327f))).ToArray()), Vector3.zero, _teak);
            Part(desk, "Boutons", Blocks("Visite_Boutons", 0.004f, Enumerable.Range(0, 3).Select(i => new Block(new Vector3(0.1f, 0.014f, 0.02f), new Vector3(0.74f, 0.2f + i * 0.215f, -0.342f))).ToArray()), Vector3.zero, _brass);
            Collider(desk, new Vector3(DeskWidth, DeskTop, DeskDepth), new Vector3(0f, DeskTop / 2f, 0f));

            GameObject visit = Group(room, "Visite");
            Transform[] leaves = { Leaf(visit, front, -1f), Leaf(visit, front, 1f) };
            Vector3 home = new Vector3(1.5f, 0f, b - 1f);
            Transform waits = Group(visit, "Place_Client", home, -72f).transform, opens = Group(visit, "Accueil_Client", new Vector3(0.12f, 0f, a + 0.8f), 180f).transform;
            return Install(visit, Group(visit, "Poste", new Vector3(0f, DeskTop, b - DeskDepth / 2f - 0.01f)), customer, waits, opens)
                .Set("leaves", leaves.Cast<Object>().ToArray()).Set("inside", new Bounds(new Vector3(0f, 1.35f, middle), new Vector3(hx * 2f, 2.7f, b - a)));
        }

        /// <summary>Comptoir en plein air : pas de porte, on installe le PC sur le bar.</summary>
        /// <param name="top">Milieu du comptoir, sur le dessus.</param>
        public CustomerRoom BuildCounter(GameObject bar, string customer, Vector3 top, Vector3 resident)
        {
            GameObject visit = Group(bar, "Visite");
            Transform waits = Group(visit, "Place_Client", resident, 200f).transform;
            return Install(visit, Group(visit, "Poste", top), customer, waits, waits);
        }

        /// <summary>Battant vitré, son pivot sur le montant. Il s'ouvre vers l'intérieur.</summary>
        private Transform Leaf(GameObject visit, float front, float side)
        {
            GameObject leaf = Group(visit, side < 0f ? "Battant_Gauche" : "Battant_Droit", new Vector3(side * 0.79f, 0f, front + 0.09f));
            float x = -side;
            string name = side < 0f ? "Visite_BattantG_" : "Visite_BattantD_";
            Part(leaf, "Cadre", Blocks(name + "Cadre", 0.006f,
                new Block(new Vector3(0.075f, 2.12f, 0.05f), new Vector3(x * 0.03f, 1.08f, 0f)), new Block(new Vector3(0.075f, 2.12f, 0.05f), new Vector3(x * 0.745f, 1.08f, 0f)),
                new Block(new Vector3(0.66f, 0.09f, 0.05f), new Vector3(x * 0.388f, 2.095f, 0f)), new Block(new Vector3(0.66f, 0.09f, 0.05f), new Vector3(x * 0.388f, 0.62f, 0f)), new Block(new Vector3(0.66f, 0.1f, 0.05f), new Vector3(x * 0.388f, 0.07f, 0f)),
                new Block(new Vector3(0.66f, 0.47f, 0.03f), new Vector3(x * 0.388f, 0.345f, 0f)), new Block(new Vector3(0.022f, 1.4f, 0.03f), new Vector3(x * 0.388f, 1.36f, 0f)), new Block(new Vector3(0.66f, 0.022f, 0.03f), new Vector3(x * 0.388f, 1.36f, 0f))), Vector3.zero, _teak);
            Part(leaf, "Vitre", Blocks(name + "Vitre", 0f, new Block(new Vector3(0.66f, 1.4f, 0.008f), new Vector3(x * 0.388f, 1.36f, 0f))), Vector3.zero, _glass).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Part(leaf, "Poignee", Blocks(name + "Poignee", 0.004f, new Block(new Vector3(0.018f, 0.2f, 0.018f), new Vector3(x * 0.745f, 1.04f, -0.055f)), new Block(new Vector3(0.018f, 0.2f, 0.018f), new Vector3(x * 0.745f, 1.04f, 0.055f)),
                new Block(new Vector3(0.014f, 0.014f, 0.11f), new Vector3(x * 0.745f, 1.12f, 0f)), new Block(new Vector3(0.014f, 0.014f, 0.11f), new Vector3(x * 0.745f, 0.96f, 0f))), Vector3.zero, _brass);
            return leaf.transform;
        }

        private void Lamp(GameObject room, Vector3 top)
        {
            GameObject lamp = Group(room, "Suspension", top);
            Part(lamp, "Fil", Lathe("Visite_Fil", 8, new Vector2(0.004f, -0.42f), new Vector2(0.004f, 0f)), Vector3.zero, _ink);
            Part(lamp, "Abat_Jour", Lathe("Visite_Abat_Jour", 36, new Vector2(0.235f, -0.62f), new Vector2(0.24f, -0.62f), new Vector2(0.09f, -0.42f), new Vector2(0f, -0.41f)), Vector3.zero, _products.Material("Bambou"));
            Part(lamp, "Ampoule", Lathe("Visite_Ampoule", 20, new Vector2(0f, -0.645f), new Vector2(0.045f, -0.62f), new Vector2(0.055f, -0.58f), new Vector2(0.03f, -0.52f), new Vector2(0f, -0.51f)), Vector3.zero, _art.Emissive("Visite_Ampoule", new Color32(255, 214, 158, 255), 3f));
            PointLight(lamp, "Lumiere", new Vector3(0f, -0.75f, 0f), new Color(1f, 0.8f, 0.58f), 5.5f, 7f, false);
        }

        // ---------- Meubles ----------

        private void Furnish(GameObject room, string customer, float hx, float a, float b)
        {
            void Put(string id, Vector3 position, float yaw, Vector3 size)
            {
                GameObject item = _products.Place(id, room).gameObject;
                item.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                if (size != default) Collider(item, size, new Vector3(0f, size.y / 2f, 0f));
            }
            var sofa = new Vector3(1.76f, 0.85f, 0.86f);
            var shelf = new Vector3(1.1f, 2f, 0.3f);
            Put("deco-banquette", new Vector3(-hx + 0.46f, 0f, a + 1.35f), -90f, sofa);
            Put("deco-table-tronc", new Vector3(-hx + 1.4f, 0f, a + 1.5f), 0f, new Vector3(0.68f, 0.42f, 0.68f));
            Put("deco-grande-plante", new Vector3(-hx + 0.35f, 0f, b - 0.4f), 30f, new Vector3(0.36f, 0.9f, 0.36f));
            Put("deco-pouf", new Vector3(0.52f, 0f, b - 1.12f), 0f, default);
            Color32 rug = customer == "voile" || customer == "plongee" ? new Color32(48, 122, 142, 255) : customer == "tortues" ? new Color32(92, 134, 88, 255) : customer == "volcan" ? new Color32(186, 84, 52, 255) : new Color32(222, 170, 92, 255);
            Material weave = _art.Lit("Visite_Tapis_" + customer, rug, 0.04f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.8f, tiling: 5f);
            Box(room, "Tapis_" + customer, new Vector3(2.1f, 0.014f, 1.7f), new Vector3(-hx + 1.45f, 0.007f, a + 1.4f), weave, 0.004f);
            switch (customer)
            {
                case "pilotis":
                    Put("deco-cuisine", new Vector3(hx - 0.32f, 0f, a + 1.12f), 90f, new Vector3(2.1f, 1.85f, 0.62f));
                    Put("deco-porte-manteau", new Vector3(-1.5f, 1.72f, a), 180f, default);
                    break;
                case "plongee":
                    Put("deco-aquarium", new Vector3(hx - 0.34f, 0f, a + 1.2f), 90f, new Vector3(1.5f, 1.4f, 0.55f));
                    break;
                case "surf":
                    Put("deco-guitare", new Vector3(-hx, 2.35f, b - 1.2f), -90f, default);
                    Put("deco-fauteuil", new Vector3(hx - 0.6f, 0f, a + 0.9f), 130f, new Vector3(0.9f, 0.9f, 0.8f));
                    Put("deco-lampadaire", new Vector3(hx - 0.3f, 0f, a + 1.75f), 0f, new Vector3(0.36f, 1.6f, 0.36f));
                    break;
                case "volcan":
                    Put("deco-bibliotheque", new Vector3(hx - 0.17f, 0f, a + 0.62f), 90f, shelf);
                    Put("deco-robot", new Vector3(-0.86f, DeskTop, b - 0.18f), 20f, default);
                    Put("deco-table-repas", new Vector3(hx - 0.7f, 0f, a + 2f), 0f, new Vector3(0.84f, 0.76f, 0.84f));
                    break;
                default:
                    Put("deco-bibliotheque", new Vector3(hx - 0.17f, 0f, a + 0.62f), 90f, shelf);
                    Put("deco-fauteuil", new Vector3(hx - 0.6f, 0f, a + 1.85f), 105f, new Vector3(0.9f, 0.9f, 0.8f));
                    break;
            }
        }

        // ---------- Poste où l'on installe le PC ----------

        /// <summary>« place » : milieu du dessus du bureau, l'utilisateur est du côté -Z.</summary>
        private CustomerRoom Install(GameObject visit, GameObject place, string customer, Transform waits, Transform opens)
        {
            // Le PC, son repère, et tout ce que l'on vise.
            Transform spot = Group(place, "Emplacement_PC", new Vector3(SpotX, 0f, -0.02f)).transform;
            GameObject target = Group(place, "A_Installer", spot.localPosition);
            Collider(target, new Vector3(0.62f, 0.4f, 0.56f), new Vector3(0f, 0.2f, 0f));
            GameObject mark = Part(spot.gameObject, "Repere", Blocks("Visite_Repere", 0f,
                new Block(new Vector3(0.52f, 0.004f, 0.012f), new Vector3(0f, 0.003f, -0.13f)), new Block(new Vector3(0.52f, 0.004f, 0.012f), new Vector3(0f, 0.003f, 0.13f)),
                new Block(new Vector3(0.012f, 0.004f, 0.248f), new Vector3(-0.254f, 0.003f, 0f)), new Block(new Vector3(0.012f, 0.004f, 0.248f), new Vector3(0.254f, 0.003f, 0f))), Vector3.zero, _mark);
            InstallPoint point = target.AddComponent<InstallPoint>().Set("displayName", "Le bureau du client").Set("mark", mark).Set("highlightRenderers", new Object[] { mark.GetComponent<Renderer>() });

            CustomerScreen screen = BuildMonitor(place, out Transform video);
            Part(place, "Clavier", Blocks("Visite_Clavier", 0.004f, Keys().ToArray()), new Vector3(0.5f, 0f, -0.2f), _ivory);
            Part(place, "Souris", Soft("Visite_Souris", new Vector3(0.06f, 0.034f, 0.1f), 0.016f, 0.004f), new Vector3(0.82f, 0.018f, -0.2f), _ivory);
            GameObject outlet = Box(place, "Prises", new Vector3(0.2f, 0.1f, 0.03f), new Vector3(-0.72f, 0.2f, 0.355f), _ivory, 0.006f);
            Part(outlet, "Trous", Blocks("Visite_Prises_Trous", 0.002f, new Block(new Vector3(0.044f, 0.044f, 0.004f), new Vector3(-0.045f, 0f, -0.0155f)), new Block(new Vector3(0.022f, 0.022f, 0.004f), new Vector3(0.05f, 0f, -0.0155f))), Vector3.zero, _ink);
            Box(outlet, "Pied", new Vector3(0.03f, 0.16f, 0.016f), new Vector3(0f, -0.12f, 0.004f), _ivory, 0.002f);

            Transform From(string name, float x) => Group(outlet, name, new Vector3(x, 0f, -0.02f), 180f).transform;
            Object[] cables =
            {
                Cable(place, "Cable_Alimentation", "Câble d'alimentation", CustomerCable.Power, "fiche-appareil", 0.0038f, "CableNoir", From("Depart_Secteur", -0.045f), 0f, 1.5f),
                Cable(place, "Cable_Reseau", "Câble internet", CustomerCable.Network, "fiche-reseau", 0.0029f, "CableBleu", From("Depart_Reseau", 0.05f), 1f, 1.5f),
                Cable(place, "Cable_Ecran", "Câble de l'écran", CustomerCable.Screen, null, 0.0034f, "CableViolet", video, 2f, 2.1f)
            };
            return visit.AddComponent<CustomerRoom>().Set("customerId", customer).Set("spot", spot).Set("desk", point).Set("cables", cables).Set("screen", screen).Set("resident", BuildResident(visit, customer, waits, opens));
        }

        private static IEnumerable<Block> Keys()
        {
            yield return new Block(new Vector3(0.42f, 0.014f, 0.14f), new Vector3(0f, 0.007f, 0f));
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 14; i++)
                    if (row > 0 || i < 4 || i > 9) yield return new Block(new Vector3(0.0235f, 0.007f, 0.02f), new Vector3((i - 6.5f) * 0.0288f, 0.0172f, (row - 2f) * 0.0255f));
            yield return new Block(new Vector3(0.166f, 0.007f, 0.02f), new Vector3(0f, 0.0172f, -0.051f));
        }

        private CustomerScreen BuildMonitor(GameObject place, out Transform video)
        {
            GameObject monitor = Group(place, "Ecran", new Vector3(0.5f, 0f, 0.14f), 6f);
            Part(monitor, "Pied", Blocks("Visite_Ecran_Pied", 0.004f, new Block(new Vector3(0.26f, 0.012f, 0.17f), new Vector3(0f, 0.006f, 0.02f)), new Block(new Vector3(0.045f, 0.24f, 0.02f), new Vector3(0f, 0.125f, 0.055f))), Vector3.zero, _brass);
            GameObject shell = Part(monitor, "Coque", Blocks("Visite_Ecran_Coque", 0.005f, new Block(new Vector3(0.66f, 0.386f, 0.022f), new Vector3(0f, 0.34f, 0.02f)), new Block(new Vector3(0.3f, 0.16f, 0.022f), new Vector3(0f, 0.31f, 0.04f))), Vector3.zero, _ink);
            Collider(shell, new Vector3(0.66f, 0.386f, 0.04f), new Vector3(0f, 0.34f, 0.03f));
            GameObject face = Part(monitor, "Image", Picture("Visite_Ecran_Image", 0.642f, 0.361f), new Vector3(0f, 0.341f, 0.0085f), _art.Unlit("Visite_Ecran", Color.black));
            face.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject page = Group(face, "Affichage");
            page.SetActive(false);
            Light glow = PointLight(monitor, "Lueur", new Vector3(0f, 0.34f, -0.3f), Color.white, 0.2f, 2.2f, false);
            video = Group(monitor, "Sortie_Video", new Vector3(-0.1f, 0.27f, 0.055f), -60f).transform;
            Font Load(string name) => AssetDatabase.LoadAssetAtPath<Font>(ArtLibrary.Root + $"/UI/Polices/{name}.ttf");
            return face.AddComponent<CustomerScreen>().Set("document", page.AddComponent<UIDocument>()).Set("settings", ProjectBuilder.BuildPanelSettings())
                .Set("title", Load("Manrope_700Bold")).Set("text", Load("Manrope_500Medium")).Set("glow", glow);
        }

        /// <summary>Câble posé à gauche du PC, sa fiche vers nous. « rank » : sa place dans la rangée.</summary>
        private InstallCable Cable(GameObject place, string name, string label, CustomerCable cable, string plug, float radius, string sleeve, Transform source, float rank, float length)
        {
            GameObject target = Group(place, name, new Vector3(-0.7f - rank * 0.03f, 0f, -0.27f + rank * 0.14f));
            Collider(target, new Vector3(0.2f, 0.08f, 0.13f), new Vector3(-0.03f, 0.04f, 0f));
            Transform rest = Group(target, "Repos", new Vector3(0f, 0.012f, 0f), -90f).transform;
            GameObject ring = Part(target, "Anneau", Lathe("Visite_Anneau", 36, new Vector2(0.047f, 0.002f), new Vector2(0.055f, 0.002f)), new Vector3(-0.022f, 0f, 0f), _mark);
            CordView cord = _outside.Hardware.WallCord(target, "Fil", "fiche-reseau", plug ?? "fiche-reseau", radius);
            if (plug == null) VideoPlug(cord);
            return target.AddComponent<InstallCable>().Set("displayName", label).Set("cable", cable).Set("cord", cord).Set("sleeve", _products.Material(sleeve)).Set("source", source).Set("rest", rest).Set("ring", ring.transform).Set("length", length)
                .Set("highlightRenderers", new Object[] { ring.GetComponent<Renderer>() });
        }

        /// <summary>Fiche vidéo, vers +X comme les autres.</summary>
        private void VideoPlug(CordView cord)
        {
            foreach (string end in new[] { "startPlug", "endPlug" })
            {
                GameObject plug = Group(cord.gameObject, end == "endPlug" ? "Fiche_Video" : "Fiche_Video_Ecran");
                Part(plug, "Metal", Blocks("Visite_Video_Metal", 0.0008f, new Block(new Vector3(0.012f, 0.0048f, 0.0142f), new Vector3(-0.001f, 0f, 0f))), Vector3.zero, _products.Material("Acier"));
                Part(plug, "Corps", Blocks("Visite_Video_Corps", 0.002f, new Block(new Vector3(0.028f, 0.0115f, 0.0205f), new Vector3(-0.021f, 0f, 0f)), new Block(new Vector3(0.014f, 0.0075f, 0.0085f), new Vector3(-0.041f, 0f, 0f))), Vector3.zero, _ink);
                PowerCable cable = cord.GetComponent<PowerCable>();
                var old = (Transform)new SerializedObject(cable).FindProperty(end).objectReferenceValue;
                Object.DestroyImmediate(old.gameObject);
                cable.Set(end, plug.transform);
            }
        }

        private CustomerResident BuildResident(GameObject visit, string customer, Transform waits, Transform opens)
        {
            (string name, string outfit) = s_residents[customer];
            GameObject root = Group(visit, "Habitant");
            var body = (AvatarView)PrefabUtility.InstantiatePrefab(_outside.Avatar, root.transform);
            body.transform.SetPositionAndRotation(waits.position, waits.rotation);
            CapsuleCollider shape = body.gameObject.AddComponent<CapsuleCollider>();
            shape.radius = 0.24f;
            shape.height = 1.62f;
            shape.center = new Vector3(0f, 0.82f, 0f);
            return root.AddComponent<CustomerResident>().Set("displayName", name).Set("firstName", name).Set("avatar", body).Set("solid", shape).Set("home", waits).Set("doorway", opens)
                .Set("outfit", outfit.Split(' '));
        }
    }
}
