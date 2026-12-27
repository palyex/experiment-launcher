using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit les modèles des composants et l'établi.
    /// Repère d'une machine : X de l'arrière vers la façade, Y vers le haut, côté ouvert vers -Z ;
    /// origine en bas à l'arrière. Sur l'établi elle est couchée, côté ouvert vers le plafond.
    /// </summary>
    internal sealed class HardwareBuilder : SceneBuilder
    {
        private const float CaseBack = 0.1f, CaseOpening = -0.066f, BenchTop = 0.8f, BezelWidth = 0.035f;

        // Points de fixation, valables pour tous les boîtiers et toutes les cartes mères.
        private static readonly Dictionary<ComponentCategory, Vector3> Mounts = new Dictionary<ComponentCategory, Vector3>
        {
            [ComponentCategory.Case] = Vector3.zero,
            [ComponentCategory.PowerSupply] = new Vector3(0.084f, 0.053f, 0.014f),
            [ComponentCategory.Motherboard] = new Vector3(0.012f, 0.115f, 0.09f),
            [ComponentCategory.Processor] = new Vector3(0.112f, 0.26f, 0.084f),
            [ComponentCategory.Cooler] = new Vector3(0.112f, 0.26f, 0.079f),
            [ComponentCategory.Memory] = new Vector3(0.177f, 0.26f, 0.084f),
            [ComponentCategory.Storage] = new Vector3(0.302f, 0.262f, 0.09f),
            [ComponentCategory.GraphicsCard] = new Vector3(0.018f, 0.17f, 0.082f)
        };

        private readonly Material _steel, _gold, _green, _blue, _orange;
        private ProductModelLibrary _models;

        public HardwareBuilder(ArtLibrary art) : base(art)
        {
            _steel = art.Lit("Acier", new Color32(176, 180, 184, 255), 0.6f, 0.8f);
            _gold = art.Lit("Contacts", new Color32(214, 172, 92, 255), 0.6f, 0.8f);
            _green = art.Lit("Circuit_Vert", new Color32(38, 84, 66, 255), 0.45f);
            _blue = art.Lit("Composant_Bleu", new Color32(64, 104, 150, 255), 0.45f);
            _orange = art.Lit("Composant_Orange", new Color32(214, 116, 58, 255), 0.45f);
        }

        // ---------- Modèles des produits ----------

        public ProductModelLibrary BuildProducts(ProductModelLibrary library)
        {
            const string folder = ArtLibrary.Root + "/Prefabs/Produits";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ArtLibrary.Root + "/Prefabs", "Produits");

            var models = new List<ProductModel>();
            foreach (ProductDefinition product in ProductCatalog.All)
            {
                var root = new GameObject(product.Id);
                ProductModel model = root.AddComponent<ProductModel>().Set("productId", product.Id);
                Build(root, product, model);
                models.Add(PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{product.Id}.prefab").GetComponent<ProductModel>());
                Object.DestroyImmediate(root);
            }
            _models = library.Set("models", models.ToArray());
            return _models;
        }

        private void Build(GameObject root, ProductDefinition product, ProductModel model)
        {
            // Rang du produit dans sa catégorie : du plus simple au plus haut de gamme.
            int rank = ProductCatalog.All.Where(other => other.Category == product.Category).ToList().IndexOf(product);
            Material accent = new[] { _blue, _orange, _gold }[rank];
            switch (product.Category)
            {
                case ComponentCategory.Case: BuildCase(root, model, product.Format == BoardFormat.Compact ? new Vector2(0.36f, 0.36f) : new Vector2(0.43f, 0.45f), rank == 0 ? _plastic : _metal); break;
                case ComponentCategory.PowerSupply: BuildPowerSupply(root, accent); break;
                case ComponentCategory.Motherboard: BuildMotherboard(root, product.Format, accent); break;
                case ComponentCategory.Processor:
                    Box(root, "Support", new Vector3(0.042f, 0.042f, 0.002f), new Vector3(0f, 0f, -0.001f), _green, 0f);
                    Box(root, "Capot", new Vector3(0.032f, 0.032f, 0.004f), new Vector3(0f, 0f, -0.004f), _steel, 0.001f);
                    Box(root, "Repere", new Vector3(0.012f, 0.004f, 0.0004f), new Vector3(0f, 0.008f, -0.0061f), accent, 0f);
                    Collider(root, new Vector3(0.046f, 0.046f, 0.008f), new Vector3(0f, 0f, -0.004f));
                    break;
                case ComponentCategory.Cooler: BuildCooler(root, rank == 0 ? 0.078f : 0.094f, rank == 0 ? 0.034f : 0.082f, accent); break;
                case ComponentCategory.Memory: BuildMemory(root, rank == 0 ? 1 : 2, rank == 2 ? 0.042f : 0.032f, accent); break;
                case ComponentCategory.Storage:
                    Box(root, "Coque", new Vector3(0.1f, 0.07f, 0.008f), new Vector3(0f, 0f, -0.004f), _black, 0.002f);
                    Box(root, "Etiquette", new Vector3(0.07f, 0.04f, 0.0004f), new Vector3(0f, 0.004f, -0.0082f), accent, 0f);
                    Collider(root, new Vector3(0.1f, 0.07f, 0.012f), new Vector3(0f, 0f, -0.006f));
                    break;
                case ComponentCategory.GraphicsCard: BuildGraphicsCard(root, product.LengthMm / 1000f, rank + 1, accent); break;
            }
        }

        private void BuildCase(GameObject root, ProductModel model, Vector2 size, Material body)
        {
            const float t = 0.006f, depth = CaseBack - CaseOpening, middle = (CaseBack + CaseOpening) / 2f;
            float length = size.x, height = size.y;
            var panels = new[]
            {
                new Block(new Vector3(length, height, t), new Vector3(length / 2f, height / 2f, CaseBack - t / 2f)),
                new Block(new Vector3(length, t, depth), new Vector3(length / 2f, t / 2f, middle)),
                new Block(new Vector3(length, t, depth), new Vector3(length / 2f, height - t / 2f, middle)),
                new Block(new Vector3(t, height, depth), new Vector3(t / 2f, height / 2f, middle))
            };
            var bezel = new Block(new Vector3(BezelWidth, height, depth), new Vector3(length + BezelWidth / 2f, height / 2f, middle));
            Part(root, "Caisse", Blocks(root.name + "_Caisse", 0.0015f, panels), Vector3.zero, body);
            Part(root, "Facade", Blocks(root.name + "_Facade", 0.008f, bezel), Vector3.zero, _black);
            var slits = new List<Block>();
            for (float y = 0.05f; y < height * 0.62f; y += 0.016f) slits.Add(new Block(new Vector3(0.002f, 0.006f, depth * 0.74f), new Vector3(length + BezelWidth, y, middle)));
            Part(root, "Aeration", Blocks(root.name + "_Aeration", 0f, slits.ToArray()), Vector3.zero, _metal);
            foreach (Block panel in panels) Collider(root, panel.Size, panel.Center);
            Collider(root, bezel.Size, bezel.Center);
            model.Set("powerButtonPoint", Group(root, "Point_Bouton", new Vector3(length + BezelWidth / 2f, height * 0.55f, CaseOpening)).transform);
        }

        private void BuildPowerSupply(GameObject root, Material accent)
        {
            var size = new Vector3(0.15f, 0.086f, 0.15f);
            Box(root, "Bloc", size, Vector3.zero, _black, 0.003f);
            Box(root, "Bande", new Vector3(0.151f, 0.014f, 0.151f), new Vector3(0f, -0.022f, 0f), accent, 0.001f);
            Box(root, "Etiquette", new Vector3(0.09f, 0.036f, 0.001f), new Vector3(0f, 0.016f, -0.0752f), _white, 0f);
            Part(root, "Prises", Blocks(root.name + "_Prises", 0.001f,
                new Block(new Vector3(0.004f, 0.018f, 0.05f), new Vector3(0.0765f, 0.018f, -0.03f)),
                new Block(new Vector3(0.004f, 0.018f, 0.03f), new Vector3(0.0765f, 0.018f, 0.03f))), Vector3.zero, _metal);
            Collider(root, size, Vector3.zero);
        }

        private void BuildMotherboard(GameObject root, BoardFormat format, Material accent)
        {
            float height = format == BoardFormat.Compact ? 0.215f : 0.3f;
            Box(root, "Circuit", new Vector3(0.205f, height, 0.003f), new Vector3(0.1025f, height / 2f, -0.0015f), format == BoardFormat.Compact ? _green : _black, 0.0005f);
            var dark = new List<Block>
            {
                new Block(new Vector3(0.052f, 0.052f, 0.003f), new Vector3(0.1f, 0.145f, -0.0045f)),       // support du processeur
                new Block(new Vector3(0.006f, 0.13f, 0.006f), new Vector3(0.165f, 0.145f, -0.006f)),        // mémoire
                new Block(new Vector3(0.006f, 0.13f, 0.006f), new Vector3(0.178f, 0.145f, -0.006f)),
                new Block(new Vector3(0.09f, 0.007f, 0.008f), new Vector3(0.075f, 0.055f, -0.007f)),        // carte graphique
                new Block(new Vector3(0.09f, 0.007f, 0.008f), new Vector3(0.075f, 0.022f, -0.007f))
            };
            Part(root, "Connecteurs", Blocks(root.name + "_Connecteurs", 0.0005f, dark.ToArray()), Vector3.zero, format == BoardFormat.Compact ? _black : _plastic);
            Part(root, "Prises_Arriere", Blocks(root.name + "_Prises_Arriere", 0.001f,
                new Block(new Vector3(0.026f, 0.11f, 0.03f), new Vector3(0.013f, 0.15f, -0.018f)),
                new Block(new Vector3(0.012f, 0.05f, 0.012f), new Vector3(0.197f, 0.14f, -0.009f))), Vector3.zero, _steel);
            var sinks = new List<Block> { new Block(new Vector3(0.036f, 0.036f, 0.01f), new Vector3(0.155f, 0.034f, -0.008f)) };
            if (format == BoardFormat.Standard) sinks.Add(new Block(new Vector3(0.1f, 0.024f, 0.022f), new Vector3(0.09f, 0.235f, -0.014f)));
            Part(root, "Dissipateurs", Blocks(root.name + "_Dissipateurs", 0.002f, sinks.ToArray()), Vector3.zero, accent);
            var chips = new List<Block>();
            for (int i = 0; i < 10; i++) chips.Add(new Block(new Vector3(0.005f, 0.005f, 0.006f), new Vector3(0.04f + i * 0.011f, 0.188f, -0.006f)));
            Part(root, "Condensateurs", Blocks(root.name + "_Condensateurs", 0.001f, chips.ToArray()), Vector3.zero, _steel);
            Collider(root, new Vector3(0.205f, height, 0.01f), new Vector3(0.1025f, height / 2f, -0.005f));
        }

        private void BuildCooler(GameObject root, float width, float height, Material accent)
        {
            var fins = new List<Block> { new Block(new Vector3(0.036f, 0.036f, 0.01f), new Vector3(0f, 0f, -0.005f)) };
            for (float z = 0.01f; z < height - 0.014f; z += 0.0045f) fins.Add(new Block(new Vector3(width * 0.94f, width * 0.94f, 0.0012f), new Vector3(0f, 0f, -z)));
            Part(root, "Ailettes", Blocks(root.name + "_Ailettes", 0f, fins.ToArray()), Vector3.zero, _steel);
            Fan(root, new Vector3(0f, 0f, -height + 0.006f), Quaternion.identity, width, accent);
            Collider(root, new Vector3(width, width, height), new Vector3(0f, 0f, -height / 2f));
        }

        /// <summary>Ventilateur carré tourné vers -Z.</summary>
        private void Fan(GameObject parent, Vector3 position, Quaternion rotation, float width, Material accent)
        {
            GameObject fan = Group(parent, "Ventilateur", position);
            fan.transform.localRotation = rotation;
            float r = width / 2f, rim = width * 0.06f;
            Part(fan, "Cadre", Blocks($"Ventilateur_{width}_Cadre", 0.002f,
                new Block(new Vector3(width, rim, 0.012f), new Vector3(0f, r - rim / 2f, 0f)), new Block(new Vector3(width, rim, 0.012f), new Vector3(0f, -r + rim / 2f, 0f)),
                new Block(new Vector3(rim, width, 0.012f), new Vector3(r - rim / 2f, 0f, 0f)), new Block(new Vector3(rim, width, 0.012f), new Vector3(-r + rim / 2f, 0f, 0f)),
                new Block(new Vector3(width - rim, width - rim, 0.001f), new Vector3(0f, 0f, 0.005f))), Vector3.zero, _black);
            Mesh blade = Blocks($"Ventilateur_{width}_Pale", 0.0004f, new Block(new Vector3(width * 0.15f, width * 0.33f, 0.001f), new Vector3(0f, width * 0.25f, 0f)));
            for (int i = 0; i < 7; i++) Part(fan, "Pale", blade, Vector3.zero, _plastic).transform.localRotation = Quaternion.Euler(0f, 0f, i * 360f / 7f) * Quaternion.Euler(0f, 24f, 0f);
            Part(fan, "Moyeu", Lathe($"Ventilateur_{width}_Moyeu", 20, new Vector2(0f, 0.006f), new Vector2(width * 0.12f, 0.005f), new Vector2(width * 0.13f, 0f)), Vector3.zero, accent)
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        private void BuildMemory(GameObject root, int sticks, float height, Material accent)
        {
            for (int i = 0; i < sticks; i++)
            {
                float x = i * 0.013f;
                Box(root, "Barrette_" + (i + 1), new Vector3(0.0016f, 0.124f, height), new Vector3(x, 0f, -height / 2f), _green, 0f);
                Box(root, "Radiateur_" + (i + 1), new Vector3(0.0056f, 0.122f, height - 0.008f), new Vector3(x, 0f, -height / 2f - 0.004f), accent, 0.001f);
            }
            Collider(root, new Vector3(0.012f + (sticks - 1) * 0.013f, 0.126f, height + 0.002f), new Vector3((sticks - 1) * 0.0065f, 0f, -height / 2f));
        }

        private void BuildGraphicsCard(GameObject root, float length, int fans, Material accent)
        {
            const float depth = 0.1f;
            Box(root, "Circuit", new Vector3(length, 0.002f, depth), new Vector3(length / 2f, 0.012f, -depth / 2f - 0.006f), _green, 0f);
            Box(root, "Contacts", new Vector3(0.085f, 0.0018f, 0.008f), new Vector3(0.063f, 0.012f, -0.003f), _gold, 0f);
            Box(root, "Capot", new Vector3(length - 0.004f, 0.022f, depth - 0.004f), new Vector3(length / 2f, -0.001f, -depth / 2f - 0.007f), _black, 0.004f);
            Box(root, "Liseré", new Vector3(length - 0.03f, 0.006f, 0.0015f), new Vector3(length / 2f, 0f, -depth - 0.0055f), accent, 0f);
            Box(root, "Equerre", new Vector3(0.0015f, 0.034f, depth + 0.004f), new Vector3(-0.001f, 0f, -depth / 2f - 0.006f), _steel, 0f);
            float width = Mathf.Min(0.088f, (length - 0.012f) / fans);
            for (int i = 0; i < fans; i++)
                Fan(root, new Vector3(length * (i + 0.5f) / fans, -0.014f, -depth / 2f - 0.007f), Quaternion.Euler(-90f, 0f, 0f), width, accent);
            Collider(root, new Vector3(length, 0.036f, depth), new Vector3(length / 2f, -0.002f, -depth / 2f - 0.006f));
        }

        // ---------- Établi ----------

        public void BuildWorkbench(GameObject bench)
        {
            const float width = 1.2f, depth = 0.52f;
            GameObject top = Box(bench, "Plateau", new Vector3(width, 0.036f, depth), new Vector3(0f, BenchTop - 0.018f, 0f), _darkWood, 0.005f, true);
            var legs = new List<Block>
            {
                new Block(new Vector3(width - 0.1f, 0.03f, 0.03f), new Vector3(0f, 0.2f, depth / 2f - 0.05f)),
                new Block(new Vector3(width - 0.1f, 0.05f, 0.02f), new Vector3(0f, 0.74f, -depth / 2f + 0.04f))
            };
            foreach (float x in new[] { -width / 2f + 0.05f, width / 2f - 0.05f })
                foreach (float z in new[] { -depth / 2f + 0.05f, depth / 2f - 0.05f })
                    legs.Add(new Block(new Vector3(0.045f, BenchTop - 0.036f, 0.045f), new Vector3(x, (BenchTop - 0.036f) / 2f, z)));
            Collider(Part(bench, "Pietement", Blocks("Etabli_Pietement", 0.004f, legs.ToArray()), Vector3.zero, _metal), new Vector3(width - 0.04f, 0.76f, depth - 0.04f), new Vector3(0f, 0.38f, 0f));
            GameObject mat = Box(bench, "Tapis_Travail", new Vector3(0.62f, 0.003f, 0.49f), new Vector3(-0.27f, BenchTop + 0.0015f, 0f), _art.Lit("Tapis_Travail", new Color32(56, 92, 102, 255), 0.15f), 0.001f);

            GameObject driver = Group(bench, "Tournevis", new Vector3(0.16f, BenchTop + 0.012f, -0.14f), 24f);
            Part(driver, "Manche", Lathe("Tournevis_Manche", 16, new Vector2(0f, 0.09f), new Vector2(0.008f, 0.09f), new Vector2(0.012f, 0.07f), new Vector2(0.01f, 0.02f), new Vector2(0.012f, 0f), new Vector2(0f, 0f)), Vector3.zero, _orange).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(driver, "Tige", Cable("Tournevis_Tige", 0.0028f, new Vector3(0f, 0f, 0.09f), new Vector3(0f, 0f, 0.19f)), Vector3.zero, _steel);

            // Écran de contrôle
            GameObject monitor = Group(bench, "Ecran_Controle", new Vector3(0.4f, BenchTop, 0.1f), 24f);
            Part(monitor, "Coque", Blocks("Controle_Coque", 0.005f,
                new Block(new Vector3(0.2f, 0.01f, 0.13f), new Vector3(0f, 0.005f, 0.02f)),
                new Block(new Vector3(0.04f, 0.12f, 0.02f), new Vector3(0f, 0.06f, 0.04f)),
                new Block(new Vector3(0.36f, 0.225f, 0.024f), new Vector3(0f, 0.2f, 0.016f))), Vector3.zero, _black);
            Collider(monitor, new Vector3(0.36f, 0.31f, 0.04f), new Vector3(0f, 0.155f, 0.02f));
            Material off = _art.Lit("Ecran_Eteint", new Color32(12, 13, 16, 255), 0.82f);
            Renderer screen = Part(monitor, "Dalle", Picture("Controle_Dalle", 0.336f, 0.189f), new Vector3(0f, 0.202f, 0.0034f), off).GetComponent<Renderer>();
            Light glow = PointLight(monitor, "Lueur", new Vector3(0f, 0.2f, -0.18f), new Color(0.8f, 0.95f, 0.88f), 0.03f, 1f, false);

            // Machine couchée : son dos repose sur le tapis
            GameObject machine = Group(bench, "Machine", new Vector3(-0.55f, BenchTop + 0.004f + CaseBack, -0.225f));
            machine.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            WorkbenchSlotView caseSlot = null;
            foreach (KeyValuePair<ComponentCategory, Vector3> mount in Mounts)
            {
                WorkbenchSlotView slot = Group(machine, "Place_" + mount.Key, mount.Value).AddComponent<WorkbenchSlotView>()
                    .Set("displayName", HardwareTexts.Name(mount.Key)).Set("models", _models).Set("category", mount.Key);
                if (mount.Key == ComponentCategory.Case) caseSlot = slot;
            }

            Vector3 outlet = new Vector3(0.162f, 0.071f, -0.015f);
            GameObject[] cables =
            {
                Wire(machine, "Cable_Carte_Mere", 0.0055f, outlet, new Vector3(0.2f, 0.075f, -0.02f), new Vector3(0.232f, 0.13f, 0.03f), new Vector3(0.236f, 0.22f, 0.05f), new Vector3(0.212f, 0.255f, 0.065f)),
                Wire(machine, "Cable_Processeur", 0.004f, outlet, new Vector3(0.21f, 0.09f, 0.05f), new Vector3(0.25f, 0.18f, 0.085f), new Vector3(0.245f, 0.335f, 0.085f), new Vector3(0.1f, 0.345f, 0.082f), new Vector3(0.05f, 0.338f, 0.07f), new Vector3(0.05f, 0.318f, 0.078f)),
                Wire(machine, "Cable_Carte_Graphique", 0.004f, outlet, new Vector3(0.19f, 0.1f, -0.05f), new Vector3(0.18f, 0.145f, -0.075f), new Vector3(0.15f, 0.17f, -0.06f), new Vector3(0.14f, 0.17f, -0.028f))
            };
            foreach (GameObject cable in cables) cable.SetActive(false);

            GameObject loose = Group(machine, "Cable_A_Brancher", new Vector3(0.205f, 0.05f, 0.02f));
            GameObject coil = Group(loose, "Couronne");
            var turns = new List<Vector3> { new Vector3(-0.043f, 0.02f, -0.035f) };
            for (int i = 0; i <= 26; i++)
            {
                float angle = 2.6f - i * 0.5f;
                turns.Add(new Vector3(Mathf.Cos(angle) * 0.024f, Mathf.Sin(angle) * 0.024f, -0.035f - i * 0.0009f));
            }
            Part(coil, "Fil", Cable("Cable_Libre", 0.0035f, turns.ToArray()), Vector3.zero, _orange);
            Box(coil, "Fiche", new Vector3(0.018f, 0.014f, 0.02f), new Vector3(0.02f, 0.012f, -0.07f), _plastic, 0.002f);
            Collider(coil, new Vector3(0.07f, 0.07f, 0.07f), new Vector3(0f, 0f, -0.045f));
            loose.AddComponent<LooseCableView>().Set("displayName", "Câble").Set("coil", coil);

            GameObject power = Group(machine, "Bouton");
            GameObject button = Group(power, "Bouton_Marche");
            Part(button, "Touche", Lathe("Etabli_Bouton", 24, new Vector2(0f, 0.004f), new Vector2(0.008f, 0.004f), new Vector2(0.009f, 0f)), Vector3.zero, _steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Material ringOff = _art.Lit("Anneau_Eteint", new Color32(110, 112, 116, 255), 0.4f);
            GameObject ring = Part(button, "Anneau", Lathe("Etabli_Anneau", 28, new Vector2(0.0095f, 0.0015f), new Vector2(0.0135f, 0.0015f), new Vector2(0.0135f, 0f)), Vector3.zero, ringOff);
            ring.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Collider(button, new Vector3(0.05f, 0.06f, 0.02f), Vector3.zero);
            power.AddComponent<PowerButtonView>().Set("displayName", "la machine").Set("caseSlot", caseSlot).Set("button", button)
                .Set("ring", ring.GetComponent<Renderer>()).Set("runningMaterial", _art.Emissive("Anneau_Allume", new Color32(120, 255, 170, 255), 3f)).Set("stoppedMaterial", ringOff);

            bench.AddComponent<WorkbenchView>().Set("displayName", "l'établi")
                .Set("highlightRenderers", new Object[] { top.GetComponent<Renderer>(), mat.GetComponent<Renderer>() })
                .Set("cables", cables).Set("screen", screen).Set("screenOff", off).Set("screenGlow", glow).Set("fan", Loop(machine, "Souffle", "BoucleVentilateur", 0.3f, 2.5f, 0.5f, 0.6f, 9f))
                .Set("screenOn", _art.Emissive("Ecran_Demarrage", Color.white, 1.1f, "Ecran_Demarrage"));
        }

        private GameObject Wire(GameObject parent, string name, float radius, params Vector3[] points) =>
            Part(parent, name, Cable(name, radius, points), Vector3.zero, _black);
    }
}
