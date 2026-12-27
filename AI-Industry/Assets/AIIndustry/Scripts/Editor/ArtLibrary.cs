using System.Collections.Generic;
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
        private const string MeshPath = Root + "/Art/Maillages/Chambre.asset";

        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private bool _hasMeshAsset;

        public ArtLibrary()
        {
            AssetDatabase.DeleteAsset(MeshPath);
            ConfigureTextures();
        }

        public Mesh Save(Mesh mesh)
        {
            if (_hasMeshAsset) AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            else AssetDatabase.CreateAsset(mesh, MeshPath);
            _hasMeshAsset = true;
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

        public Material Sky()
        {
            Material material = LoadOrCreate("Ciel", "Skybox/Procedural");
            material.SetFloat("_SunSize", 0.03f);
            material.SetFloat("_AtmosphereThickness", 0.85f);
            material.SetColor("_SkyTint", new Color(0.55f, 0.55f, 0.52f));
            material.SetColor("_GroundColor", new Color(0.55f, 0.52f, 0.48f));
            material.SetFloat("_Exposure", 1.35f);
            return material;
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

        private static Texture2D Texture(string name)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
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
                TextureImporterType type = path.EndsWith("_Normales.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType == type && importer.anisoLevel == 8) continue;
                importer.textureType = type;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
        }
    }
}
