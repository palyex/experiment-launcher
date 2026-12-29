using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>Crée ou met à jour les matériaux et enregistre les maillages dans le projet.</summary>
    internal sealed class ArtLibrary
    {
        public const string Root = "Assets/AIIndustry";
        private const string MeshFolder = Root + "/Art/Maillages";

        /// <summary>Sommets par fichier de maillages : GitHub refuse les fichiers de plus de 100 Mo.</summary>
        private const int VerticesPerFile = 160000;

        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private string _meshPath;
        private int _meshFiles, _vertices;

        public ArtLibrary()
        {
            if (AssetDatabase.IsValidFolder(MeshFolder))
                foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder }).Distinct()) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            ConfigureTextures();
        }

        public Mesh Save(Mesh mesh)
        {
            if (_meshPath == null || _vertices > VerticesPerFile)
            {
                _meshPath = $"{MeshFolder}/Decor_{++_meshFiles}.asset";
                _vertices = 0;
                AssetDatabase.CreateAsset(mesh, _meshPath);
            }
            else AssetDatabase.AddObjectToAsset(mesh, _meshPath);
            _vertices += mesh.vertexCount;
            return mesh;
        }

        /// <summary>Matériau simple. « tiling » : nombre de répétitions de la texture par mètre.</summary>
        public Material Lit(string name, Color32 color, float smoothness = 0.25f, float metallic = 0f, string texture = null,
            string normalMap = null, float normalScale = 1f, float tiling = 1f, bool doubleSided = false)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;

            Material material = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetTexture("_BaseMap", texture != null ? Texture(texture) : null);
            material.SetTextureScale("_BaseMap", Vector2.one * tiling);
            material.SetTexture("_BumpMap", normalMap != null ? Texture(normalMap) : null);
            material.SetFloat("_BumpScale", normalScale);
            CoreUtils.SetKeyword(material, "_NORMALMAP", normalMap != null);
            if (doubleSided)
            {
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.doubleSidedGI = true;
            }
            return material;
        }

        public Material Emissive(string name, Color32 color, float intensity, string texture = null)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;

            Material material = Lit(name, texture != null ? new Color32(0, 0, 0, 255) : color, 0.4f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", ((Color)color).linear * intensity);
            material.SetTexture("_EmissionMap", texture != null ? Texture(texture) : null);
            return material;
        }

        /// <summary>Lumières des serveurs : voyants qui clignotent, ou écran de contrôle.</summary>
        public Material Activity(string name, Color32 color, Color32 second, float intensity, bool isScreen)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;

            Material material = LoadOrCreate(name, "AI Industry/Activite");
            material.SetColor("_EmissionColor", ((Color)color).linear * intensity);
            material.SetColor("_Second", ((Color)second).linear * intensity);
            material.SetFloat("_Screen", isScreen ? 1f : 0f);
            return material;
        }

        public Material Transparent(string name, Color color, float smoothness, bool lit)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;

            Material material = LoadOrCreate(name, "Universal Render Pipeline/" + (lit ? "Lit" : "Unlit"));
            material.SetColor("_BaseColor", color);
            if (lit)
            {
                // Le soleil ferait un point blanc éblouissant sur une vitre ; elle garde les reflets de la pièce.
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_SpecularHighlights", 0f);
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        /// <summary>Surface qui brille d'elle-même, sans ombre : un écran.</summary>
        public Material Unlit(string name, Color color)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;
            Material material = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            return material;
        }

        /// <summary>Papier vu des deux côtés, teinté par chaque particule.</summary>
        public Material Paper(string name)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;

            Material material = LoadOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", (float)CullMode.Off);
            return material;
        }

        /// <summary>Matériau éteint, que SkyView éclaire à la tombée de la nuit.</summary>
        public Material NightGlow(string name, Color32 color, float smoothness)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;
            Material material = Lit(name, color, smoothness);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", Color.black);
            return material;
        }

        /// <summary>Feuilles découpées dans une image, qui bougent avec le vent.</summary>
        public Material Foliage(string name, string texture, Color32 tint, float translucency)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;
            Material material = LoadOrCreate(name, "AI Industry/Feuillage");
            material.SetTexture("_BaseMap", Texture(texture));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Translucency", translucency);
            return material;
        }

        /// <summary>Collines et montagnes : herbe, sous-bois, roche et neige selon la pente et l'altitude.</summary>
        public Material Relief(string name, string grass, string soil, string rock)
        {
            Material material = LoadOrCreate(name, "AI Industry/Relief");
            material.SetTexture("_Grass", Texture(grass));
            material.SetTexture("_Soil", Texture(soil));
            material.SetTexture("_Rock", Texture(rock));
            return material;
        }

        /// <summary>Mer des îles. Les rides et l'écume viennent d'images qui se répètent sans couture.</summary>
        public Material Sea(string name)
        {
            Material material = LoadOrCreate(name, "AI Industry/Mer");
            material.SetTexture("_Ripples", Texture("Mer_Normales"));
            material.SetTexture("_Foam", Texture("Mer_Ecume"));
            return material;
        }

        /// <summary>Surface invisible qui empêche la mer de se dessiner dans la coque des bateaux.</summary>
        public Material WaterMask(string name) => LoadOrCreate(name, "AI Industry/Masque Eau");

        public Material Rain(string name, Color color, bool splash, Vector4 road)
        {
            Material material = LoadOrCreate(name, "AI Industry/Pluie");
            material.SetColor("_Color", color);
            material.SetFloat("_Splash", splash ? 1f : 0f);
            material.SetVector("_Road", road);
            return material;
        }

        /// <summary>Neige qui recouvre les routes pendant une tempête.</summary>
        public Material RoadSnow(string name, string snow)
        {
            Material material = LoadOrCreate(name, "AI Industry/NeigeRoute");
            material.SetTexture("_Snow", Texture(snow));
            return material;
        }

        /// <summary>Poudre de neige soulevée, éclairée et translucide.</summary>
        public Material SnowDust(string name)
        {
            Material material = LoadOrCreate(name, "Universal Render Pipeline/Particles/Lit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetTexture("_BaseMap", Texture("Poudre"));
            return material;
        }

        /// <summary>Flammes animées.</summary>
        public Material Fire(string name, float strength)
        {
            Material material = LoadOrCreate(name, "AI Industry/Feu");
            material.SetFloat("_Strength", strength);
            return material;
        }

        /// <summary>Trombe d'eau : une paroi d'embruns qui tourne sur elle-même.</summary>
        public Material Spout(string name, float density, float spin)
        {
            Material material = LoadOrCreate(name, "AI Industry/Trombe");
            material.SetFloat("_Densite", density);
            material.SetFloat("_Tour", spin);
            return material;
        }

        /// <summary>Faisceau qui signale un lieu.</summary>
        public Material Beacon(string name, Color color)
        {
            Material material = LoadOrCreate(name, "AI Industry/Signal");
            material.SetColor("_Color", color);
            return material;
        }

        /// <summary>Ciel et ses photos (Outils/ciels.py).</summary>
        public Material Sky()
        {
            Material sky = LoadOrCreate("Ciel", "AI Industry/Ciel");
            foreach (string name in new[] { "Jour", "Couchant", "Couvert" })
            {
                string path = $"{Root}/Art/Ciels/Ciel_{name}.hdr";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.mipmapEnabled || importer.maxTextureSize != 4096 || importer.wrapModeV != TextureWrapMode.Clamp)
                {
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = 4096;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.wrapModeU = TextureWrapMode.Repeat;
                    importer.wrapModeV = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
                sky.SetTexture("_" + name, AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }
            return sky;
        }

        private Material LoadOrCreate(string name, string shaderName)
        {
            string path = $"{Root}/Art/Materiaux/{name}.mat";
            var shader = Shader.Find(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            _materials[name] = material;
            return material;
        }

        public static Texture2D Texture(string name)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
            if (!File.Exists(path)) path = Path.ChangeExtension(path, ".jpg");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new FileNotFoundException(path);
        }

        public static AudioClip Sound(string name)
        {
            string path = $"{Root}/Audio/{name}.ogg";
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new FileNotFoundException(path);
        }

        private static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                TextureImporterType type = path.Contains("_Normales.") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool isPlant = path.Contains("/Plante_");
                if (importer.textureType == type && importer.anisoLevel == 8 && importer.mipMapsPreserveCoverage == isPlant) continue;
                importer.textureType = type;
                importer.anisoLevel = 8;
                if (isPlant)
                {
                    // Sans cela les feuilles s'effacent quand on s'éloigne.
                    importer.alphaIsTransparency = importer.mipMapsPreserveCoverage = true;
                    importer.alphaTestReferenceValue = 0.4f;
                    importer.wrapMode = TextureWrapMode.Clamp;
                }
                importer.SaveAndReimport();
            }
        }
    }
}
