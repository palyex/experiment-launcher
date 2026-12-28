using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AIIndustry.Editor
{
    /// <summary>Ce que tous les magasins de l'avenue ont en commun : bâtiment à vitrine, éclairage, reflets, caméra du podium.</summary>
    internal abstract class ShopBuilder : SceneBuilder
    {
        protected readonly ProductBuilder _products;
        private readonly string _prefix;

        /// <param name="prefix">Début du nom des modèles de mobilier.</param>
        protected ShopBuilder(ArtLibrary art, ProductBuilder products, string prefix) : base(art)
        {
            _products = products;
            _prefix = prefix;
        }

        /// <summary>Dimensions d'un magasin.</summary>
        public const float ShopWidth = 13f, ShopDepth = 9f, ShopHeight = 3.6f;

        protected Transform Furniture(GameObject parent, string id, Vector3 position, float yaw, Vector3 size, string label = null, string action = null, GameScreen screen = GameScreen.Wardrobe)
        {
            ProductModel model = _products.Place(_prefix + "-" + id, parent);
            Transform item = model.transform;
            Object.DestroyImmediate(model);
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (size != Vector3.zero) Collider(item.gameObject, size, new Vector3(0f, size.y / 2f, 0f));
            if (label != null) item.gameObject.AddComponent<ScreenInteractable>().Set("displayName", label).Set("actionText", action).Set("screen", screen);
            return item;
        }

        /// <summary>Murs, vitrine, toit et sol. La vitrine est en z = 0, l'entrée au milieu.</summary>
        protected GameObject BuildShell(GameObject root, Material plaster, Material accent, Material dark, Material floor, SoundId steps)
        {
            const float half = ShopWidth / 2f, wall = 0.18f, door = 2.4f;
            Material glass = _products.Material("Verre");
            GameObject shell = Group(root, "Murs");
            Surface(Box(shell, "Sol", new Vector3(ShopWidth, 0.12f, ShopDepth), new Vector3(0f, 0.02f - 0.06f, ShopDepth / 2f), floor, 0f, true), steps);
            Box(shell, "Plafond", new Vector3(ShopWidth + 0.5f, 0.24f, ShopDepth + 0.5f), new Vector3(0f, ShopHeight + 0.12f, ShopDepth / 2f), plaster, 0f, true);
            Box(shell, "Toit", new Vector3(ShopWidth + 0.7f, 0.5f, ShopDepth + 0.7f), new Vector3(0f, ShopHeight + 0.45f, ShopDepth / 2f), dark, 0.02f);
            Box(shell, "Fond", new Vector3(ShopWidth, ShopHeight, wall), new Vector3(0f, ShopHeight / 2f, ShopDepth), accent, 0f, true, true);
            foreach (float side in new[] { -1f, 1f })
            {
                string name = side < 0f ? "Ouest" : "Est";
                Box(shell, "Mur_" + name, new Vector3(wall, ShopHeight, ShopDepth), new Vector3(side * half, ShopHeight / 2f, ShopDepth / 2f), plaster, 0f, true, true);
                Box(shell, "Bardage_" + name, new Vector3(0.05f, ShopHeight, ShopDepth + 0.3f), new Vector3(side * (half + wall / 2f + 0.03f), ShopHeight / 2f, ShopDepth / 2f), dark, 0f);
                // Vitrine : grande vitre, montants fins
                float width = half - door / 2f, middle = side * (door / 2f + width / 2f);
                Box(shell, "Vitre_" + name, new Vector3(width, 2.7f, 0.03f), new Vector3(middle, 0.2f + 1.35f, 0f), glass, 0f, true);
                Box(shell, "Socle_" + name, new Vector3(width, 0.22f, 0.24f), new Vector3(middle, 0.11f, 0f), dark, 0.01f, true);
                for (int i = 0; i < 3; i++) Box(shell, $"Montant_{name}_{i}", new Vector3(0.07f, 2.9f, 0.1f), new Vector3(side * (door / 2f + i * (width - 0.04f) / 2f), 1.45f, 0f), dark, 0.008f, true);
            }
            Box(shell, "Bandeau", new Vector3(ShopWidth + 0.4f, 1.2f, 0.32f), new Vector3(0f, 2.9f + 0.6f, -0.02f), dark, 0.01f, true);
            Furniture(root, "enseigne", new Vector3(0f, 3.48f, -0.25f), 0f, Vector3.zero);
            Box(root, "Auvent", new Vector3(3.4f, 0.08f, 1.1f), new Vector3(0f, 2.86f, -0.6f), dark, 0.01f);
            Box(root, "Paillasson", new Vector3(1.9f, 0.015f, 0.9f), new Vector3(0f, 0.022f, 0.7f), _art.Lit("Magasin_Paillasson", new Color32(52, 50, 50, 255), 0.03f), 0.004f);
            return shell;
        }

        /// <summary>Dalles du plafond, projecteur du podium et sonde de reflets.</summary>
        protected ReflectionProbe BuildLight(GameObject room, Vector3 stage, float aim, Vector2[] panels)
        {
            Material tube = _art.Emissive("Magasin_Spot", new Color32(255, 240, 218, 255), 3.2f);
            foreach (Vector2 place in panels)
            {
                Box(room, $"Dalle_{place.x}_{place.y}", new Vector3(1.3f, 0.03f, 0.3f), new Vector3(place.x, ShopHeight - 0.02f, place.y), tube, 0f);
                PointLight(room, "Lumiere", new Vector3(place.x, ShopHeight - 1.35f, place.y), new Color(1f, 0.92f, 0.82f), 4.2f, 7f, false);
            }
            Light key = Group(room, "Projecteur", stage + new Vector3(-1.4f, 3.1f, -2.6f)).AddComponent<Light>();
            key.transform.LookAt(room.transform.TransformPoint(stage + Vector3.up * aim));
            key.type = LightType.Spot;
            key.spotAngle = 52f;
            key.innerSpotAngle = 24f;
            key.range = 8f;
            key.intensity = 46f;
            key.color = new Color(1f, 0.96f, 0.9f);
            key.shadows = LightShadows.Soft;

            var probe = Group(room, "Reflets", new Vector3(0f, 1.7f, ShopDepth / 2f)).AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(ShopWidth, ShopHeight + 0.6f, ShopDepth);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.importance = 2;
            return probe;
        }

        protected Transform Eye(GameObject root, string name, Vector3 from, Vector3 to)
        {
            Transform eye = Group(root, name, from).transform;
            eye.LookAt(root.transform.TransformPoint(to));
            return eye;
        }

        /// <summary>Caméra qui montre le podium dans l'interface, éteinte au départ.</summary>
        protected Camera StageCamera(GameObject root)
        {
            var camera = Group(root, "Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 36f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        /// <summary>Volume intérieur, dans la scène.</summary>
        protected static Bounds Inside(Vector3 front) => new Bounds(front + new Vector3(0f, ShopHeight / 2f, ShopDepth / 2f), new Vector3(ShopWidth, ShopHeight + 1f, ShopDepth));
    }
}
