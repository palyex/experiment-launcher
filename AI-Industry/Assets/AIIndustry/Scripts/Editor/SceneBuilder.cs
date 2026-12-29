using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Outils et matériaux communs à tout ce que l'éditeur construit : meubles, appareils, matériel.</summary>
    internal abstract class SceneBuilder
    {
        protected readonly ArtLibrary _art;
        protected readonly Material _wall, _accentWall, _white, _wood, _darkWood, _metal, _black, _plastic, _sheet, _duvet, _shade;

        protected SceneBuilder(ArtLibrary art)
        {
            _art = art;
            _wall = art.Lit("Mur", new Color32(222, 214, 200, 255), 0.12f, normalMap: "Enduit_Normales", normalScale: 0.12f, tiling: 1.8f);
            _accentWall = art.Lit("Mur_Bleu", new Color32(84, 110, 124, 255), 0.12f, normalMap: "Enduit_Normales", normalScale: 0.12f, tiling: 1.8f);
            _white = art.Lit("Peinture_Blanche", new Color32(232, 229, 222, 255), 0.35f);
            _wood = art.Lit("Bois_Clair", new Color32(236, 214, 184, 255), 0.32f, texture: "Bois", tiling: 1.6f);
            _darkWood = art.Lit("Bois_Fonce", new Color32(128, 88, 62, 255), 0.32f, texture: "Bois", tiling: 1.6f);
            _metal = art.Lit("Metal_Fonce", new Color32(58, 60, 64, 255), 0.5f, 0.7f);
            _black = art.Lit("Plastique_Noir", new Color32(30, 31, 34, 255), 0.42f);
            _plastic = art.Lit("Plastique_Clair", new Color32(206, 201, 188, 255), 0.38f);
            _sheet = art.Lit("Tissu_Blanc", new Color32(236, 232, 224, 255), 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.5f, tiling: 4f);
            _duvet = art.Lit("Tissu_Couette", new Color32(196, 132, 84, 255), 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 4f);
            _shade = art.Lit("Abat_Jour", new Color32(238, 226, 204, 255), 0.1f, doubleSided: true);
        }

        // ---------- Outils ----------

        protected static GameObject Group(GameObject parent, string name, Vector3 position = default, float yaw = 0f)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent.transform, false);
            group.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return group;
        }

        /// <summary>Décor qui cède quand on fonce dedans.</summary>
        /// <param name="strength">Vitesse à partir de laquelle il cède, en mètres par seconde.</param>
        /// <param name="cost">Part de sa vitesse que perd le véhicule.</param>
        protected static void Fragile(GameObject item, float strength, float cost, float mass) => item.AddComponent<Breakable>().Set("strength", strength).Set("cost", cost).Set("mass", mass);

        /// <summary>Tout ce qui ne bouge pas est regroupé par Unity pour alléger l'affichage.</summary>
        protected static void Finish(GameObject root)
        {
            foreach (Renderer item in root.GetComponentsInChildren<Renderer>())
                if (item.GetComponentInParent<Interactable>() == null && item.GetComponentInParent<ElevatorView>() == null && item.GetComponentInParent<Breakable>() == null && item.GetComponentInParent<FerryView>() == null && item.GetComponentInParent<CustomerRoom>() == null)
                    GameObjectUtility.SetStaticEditorFlags(item.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Donne à un sol son bruit de pas.</summary>
        protected static void Surface(GameObject ground, SoundId footstep) => ground.AddComponent<GroundSurface>().Set("footstep", footstep);

        /// <summary>Son continu placé dans le décor, entendu de « near » à « far » mètres.</summary>
        protected static LoopFader Loop(GameObject parent, string name, string clip, float volume, float seconds, float startPitch, float near, float far)
        {
            var source = Group(parent, name).AddComponent<AudioSource>();
            source.clip = ArtLibrary.Sound(clip);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            return source.gameObject.AddComponent<LoopFader>().Set("volume", volume).Set("seconds", seconds).Set("startPitch", startPitch);
        }

        private readonly Dictionary<Mesh, Mesh> _saved = new Dictionary<Mesh, Mesh>();

        protected GameObject Part(GameObject parent, string name, Mesh mesh, Vector3 position, Material material)
        {
            if (!_saved.ContainsKey(mesh)) _saved[mesh] = _art.Save(mesh);
            GameObject part = Group(parent, name, position);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        protected GameObject Box(GameObject parent, string name, Vector3 size, Vector3 center, Material material, float bevel, bool solid = false, bool isWall = false)
        {
            GameObject box = Part(parent, name, Blocks(parent.name + "_" + name, bevel, new Block(size, Vector3.zero, isWall ? center : (Vector3?)null)), center, material);
            if (solid) Collider(box, size, Vector3.zero);
            return box;
        }

        /// <summary>La même chose sur plusieurs niveaux : une fenêtre de l'étage peut être au-dessus d'une porte.</summary>
        protected void PiercedWall(GameObject parent, string name, float z, float thickness, float halfLength, float bottom, float top, float[] storeys, Material material, IReadOnlyList<Opening> openings)
        {
            for (int i = 0; i <= storeys.Length; i++)
            {
                float from = i == 0 ? bottom : storeys[i - 1], to = i == storeys.Length ? top : storeys[i];
                PiercedWall(parent, i == 0 ? name : i == 1 ? name + "_Etage" : name + "_Etage_" + i, z, thickness, halfLength, from, to, material, openings.Where(item => (i == 0 || item.Bottom >= from) && (i == storeys.Length || item.Bottom < to)));
            }
        }

        /// <summary>Mur est-ouest percé d'ouvertures. Le même découpage sert au mur intérieur et à la façade.</summary>
        protected void PiercedWall(GameObject parent, string name, float z, float thickness, float halfLength, float bottom, float top, Material material, IEnumerable<Opening> openings)
        {
            float x = -halfLength;
            int index = 1;
            foreach (Opening opening in openings.OrderBy(item => item.Center))
            {
                if (opening.Left - x > 0.001f) Box(parent, $"{name}_Plein_{index}", new Vector3(opening.Left - x, top - bottom, thickness), new Vector3((opening.Left + x) / 2f, (top + bottom) / 2f, z), material, 0f, true, true);
                Box(parent, $"{name}_Haut_{index}", new Vector3(opening.Width, top - opening.Top, thickness), new Vector3(opening.Center, (top + opening.Top) / 2f, z), material, 0f, true, true);
                if (opening.Bottom - bottom > 0.001f) Box(parent, $"{name}_Bas_{index}", new Vector3(opening.Width, opening.Bottom - bottom, thickness), new Vector3(opening.Center, (opening.Bottom + bottom) / 2f, z), material, 0f, true, true);
                x = opening.Right;
                index++;
            }
            Box(parent, $"{name}_Plein_{index}", new Vector3(halfLength - x, top - bottom, thickness), new Vector3((halfLength + x) / 2f, (top + bottom) / 2f, z), material, 0f, true, true);
        }

        protected void CablePart(GameObject parent, string name, float radius, Material material, params Vector3[] points) =>
            Part(parent, name, Cable(name, radius, points), Vector3.zero, material);

        protected static void Collider(GameObject target, Vector3 size, Vector3 center)
        {
            var collider = target.AddComponent<BoxCollider>();
            collider.size = size;
            collider.center = center;
        }

        protected static Light PointLight(GameObject parent, string name, Vector3 position, Color color, float intensity, float range, bool shadows)
        {
            var light = Group(parent, name, position).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        protected static DeviceView Device(GameObject target, string id, string label, DeviceView source, bool startsOn, bool restarts, int watts = 0)
        {
            DeviceView device = target.AddComponent<DeviceView>().Set("displayName", label).Set("deviceId", id)
                .Set("startsOn", startsOn).Set("restartsWithPower", restarts).Set("watts", watts);
            return source != null ? device.Set("powerSource", source) : device;
        }

        protected void Glow(GameObject target, DeviceView device, string material, Color32 color, float intensity, Material stopped) =>
            target.AddComponent<MaterialDeviceVisual>().Set("device", device).Set("target", target.GetComponent<Renderer>())
                .Set("runningMaterial", _art.Emissive(material, color, intensity)).Set("stoppedMaterial", stopped);
    }
}
