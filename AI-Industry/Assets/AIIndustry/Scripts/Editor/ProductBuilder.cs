using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Transforme les modèles faits dans Blender (Art/Composants, voir Outils/blender/composants.py) en prefabs de produits :
    /// matériaux du jeu, points de fixation, hélices et panneau prêts à l'emploi.
    /// </summary>
    internal sealed class ProductBuilder
    {
        private const string Models = ArtLibrary.Root + "/Art/Composants", Prefabs = ArtLibrary.Root + "/Prefabs/Produits";
        /// <summary>Part de surface que chaque matière doit garder dans une version allégée.</summary>
        private const float KeptSurface = 0.85f;

        [Serializable] private sealed class Palette { public Entry[] materiaux; }
        [Serializable] private sealed class Entry { public string nom, image; public byte r, v, b; public float metal, lisse, emission, pas; }

        /// <summary>Matériaux qui s'éclairent la nuit.</summary>
        public static readonly string[] NightNames = { "VitreSoir", "Lanterne", "PhareFourgon" };

        private readonly Dictionary<string, ProductModel> _built = new Dictionary<string, ProductModel>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private readonly Material[] _lights;

        public ProductBuilder(ArtLibrary art)
        {
            var palette = JsonUtility.FromJson<Palette>(File.ReadAllText(Models + "/materiaux.json"));
            foreach (Entry entry in palette.materiaux)
            {
                string name = "Comp_" + entry.nom;
                var color = new Color32(entry.r, entry.v, entry.b, 255);
                string image = Path.GetFileNameWithoutExtension(entry.image);
                _materials[entry.nom] =
                    image.StartsWith("Plante_") ? art.Foliage(name, image, color, image == "Plante_Haie" ? 0.35f : 0.6f)
                    : image != "" ? art.Lit(name, color, entry.lisse, entry.metal, image, image + "_Normales", 1f, entry.pas / 10f)
                    : Array.IndexOf(NightNames, entry.nom) >= 0 ? art.NightGlow(name, color, entry.lisse)
                    : entry.nom.StartsWith("Voyants") ? art.Activity(name, color, new Color32(255, 170, 70, 255), entry.emission * 0.5f, false)
                    : entry.nom.StartsWith("Ecran") && entry.nom.EndsWith("Serveur") ? art.Activity(name, color, Color.Lerp(color, Color.white, 0.7f), entry.emission * 0.4f, true)
                    : entry.emission > 0f ? art.Emissive(name, color, entry.emission * 0.45f)
                    : entry.nom == "MasqueEau" ? art.WaterMask(name)
                    : entry.nom == "Vitrine_Verre" ? art.Transparent(name, new Color32(196, 216, 228, 16), 0.97f, true)
                    : entry.nom == "EauPiscine" ? art.Transparent(name, new Color32(64, 206, 214, 118), 0.97f, true)
                    : entry.nom == "Verre" ? art.Transparent(name, new Color32(120, 140, 156, 46), 0.94f, true)
                    : entry.nom == "VerreAuto" ? art.Transparent(name, new Color32(20, 28, 36, 150), 0.96f, true)
                    : entry.nom == "VerrePhare" ? art.Transparent(name, new Color32(206, 220, 232, 34), 0.95f, true)
                    : entry.nom == "VerreRouge" ? art.Transparent(name, new Color32(170, 12, 14, 150), 0.95f, true)
                    // Dans les modèles, une texture se répète tous les 10 cm : on l'étire à sa vraie taille.
                    : entry.nom.StartsWith("Toile") || entry.nom == "Tissu" ? art.Lit(name, color, 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 0.4f)
                    : entry.nom == "Chene" || entry.nom.StartsWith("Bois") ? art.Lit(name, Color.Lerp(color, Color.white, 0.35f), entry.lisse, texture: "Bois", tiling: 0.16f)
                    : entry.nom.StartsWith("Feuille") ? art.Lit(name, color, entry.lisse, doubleSided: true)
                    : entry.nom == "AluBrosse" ? art.Lit(name, color, entry.lisse, entry.metal, entry.nom)
                    : entry.nom.StartsWith("Circuit") ? art.Lit(name, Color.white, entry.lisse, texture: entry.nom)
                    : art.Lit(name, color, entry.lisse, entry.metal);
            }
            _lights = palette.materiaux.Where(entry => entry.emission > 0f).Select(entry => _materials[entry.nom]).ToArray();
        }

        public Material Material(string name) => _materials[name];

        public ProductModelLibrary Build(ProductModelLibrary library)
        {
            AssetDatabase.DeleteAsset(Prefabs);
            AssetDatabase.CreateFolder(ArtLibrary.Root + "/Prefabs", "Produits");
            library.Set("photos", AssetDatabase.FindAssets("t:Texture2D", new[] { ArtLibrary.Root + "/UI/Images/Produits" }).Select(guid => (Object)AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))).ToArray());
            return library.Set("models", ProductCatalog.Everything.Select(product => (Object)Build(product.Id, product.Category == ComponentCategory.Case)).ToArray());
        }

        /// <summary>Modèle placé directement dans le décor : ventilateur, climatiseur, tableau électrique, fiches des câbles.</summary>
        public ProductModel Place(string id, GameObject parent)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Build(id, false).gameObject, parent.transform);
            return model.GetComponent<ProductModel>();
        }

        /// <summary>Prefab d'un modèle qui n'est pas en vente à la boutique : vêtement, véhicule.</summary>
        public ProductModel Prefab(string id) => Build(id, false);

        private ProductModel Build(string id, bool isCase)
        {
            if (_built.TryGetValue(id, out ProductModel known)) return known;
            GameObject source = Import($"{Models}/{id}.fbx");
            GameObject imported = Object.Instantiate(source);
            var root = new GameObject(id);
            var points = new List<Object>();
            var rotors = new List<Object>();
            ProductModel model = root.AddComponent<ProductModel>().Set("productId", id);

            foreach (Transform piece in imported.transform.Cast<Transform>().ToArray())
            {
                // Chaque élément reçoit un support sans rotation : le code du jeu n'a pas à connaître les axes de Blender.
                Transform holder = new GameObject(piece.name).transform;
                holder.SetParent(root.transform, false);
                holder.localPosition = piece.position;
                if (piece.name.StartsWith("Point_")) points.Add(holder);
                else
                {
                    piece.SetParent(holder, true);
                    piece.name = "Maillage";
                    if (holder.name.StartsWith("Rotor_")) rotors.Add(holder);
                    if (holder.name == "Panneau") model.Set("panel", holder);
                    if (holder.name == "Panneau" && id.StartsWith("serveur-")) model.Set("isHinged", true).Set("hinge", new Vector3(0.012f, 0f, -0.48f));
                    var renderer = piece.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(material => _materials[material.name]).ToArray();
                }
            }
            model.Set("points", points.ToArray()).Set("rotors", rotors.ToArray()).Set("lightMaterials", _lights);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer item in renderers) bounds.Encapsulate(item.bounds);
            model.Set("boundsCenter", bounds.center).Set("boundsSize", bounds.size);
            if (isCase)
            {
                var collider = root.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{id}.prefab");
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(imported);
            return _built[id] = prefab.GetComponent<ProductModel>();
        }

        /// <summary>Les carrosseries se déforment en jeu : il faut pouvoir relire leurs points.</summary>
        private static bool IsDented(string path) => path.Contains("/vehicule-") || new[] { "voiture", "deneigeuse", "pickup", "quad", "camion-caisse", "camion-benne", "camion-bache" }.Any(name => path.EndsWith($"/rue-{name}.fbx"));

        private static GameObject Import(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) throw new FileNotFoundException(path);
            // Les pièces sont très détaillées : de loin, Unity en dessine une version allégée. Le décor de rue est regroupé, il a ses propres distances.
            bool lods = !path.Contains("/rue-") && !path.Contains("/magasin-");
            if (!importer.preserveHierarchy || importer.generateMeshLods != lods || importer.isReadable != IsDented(path))
            {
                importer.preserveHierarchy = true; // sinon un modèle d'une seule pièce perd son étage « Corps »
                importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importTangents = path.Contains("/rue-") || path.Contains("/magasin-") ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None; // le relief des murs en a besoin
                importer.meshCompression = ModelImporterMeshCompression.Low;
                importer.generateMeshLods = lods;
                importer.isReadable = IsDented(path);
                importer.SaveAndReimport();
            }
            if (lods) LimitMeshLods(importer, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>
        /// En allégeant un modèle, Unity peut effacer des morceaux entiers (tôle d'un serveur, plateau d'une table) : l'objet devient transparent de loin.
        /// On ne garde que les niveaux où chaque matière conserve sa surface. Le résultat est noté avec l'empreinte du fichier, pour ne mesurer qu'une fois.
        /// </summary>
        private static void LimitMeshLods(ModelImporter importer, string path)
        {
            string mark = "lod " + Hash128.Compute(File.ReadAllBytes(path));
            if (importer.userData == mark) return;
            if (importer.maximumMeshLod != -1)
            {
                importer.maximumMeshLod = -1;
                importer.SaveAndReimport();
            }
            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
            int level = 0;
            while (level + 1 < meshes.Max(mesh => mesh.lodCount) && meshes.All(mesh => KeepsSurface(mesh, level + 1))) level++;
            importer.maximumMeshLod = level;
            importer.userData = mark;
            importer.SaveAndReimport();
        }

        private static bool KeepsSurface(Mesh mesh, int level)
        {
            if (level >= mesh.lodCount) return true;
            Vector3[] vertices = mesh.vertices;
            for (int part = 0; part < mesh.subMeshCount; part++)
                if (Surface(vertices, mesh.GetIndices(part, level, true)) < Surface(vertices, mesh.GetIndices(part, 0, true)) * KeptSurface) return false;
            return true;
        }

        private static float Surface(Vector3[] vertices, int[] indices)
        {
            float total = 0f;
            for (int i = 0; i + 2 < indices.Length; i += 3)
                total += Vector3.Cross(vertices[indices[i + 1]] - vertices[indices[i]], vertices[indices[i + 2]] - vertices[indices[i]]).magnitude;
            return total;
        }
    }
}
