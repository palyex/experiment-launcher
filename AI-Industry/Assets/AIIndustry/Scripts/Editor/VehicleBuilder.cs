using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AIIndustry.Editor
{
    /// <summary>Prefabs des véhicules (Outils/blender/vehicules.py), leurs couleurs, et le studio qui les filme.</summary>
    internal sealed class VehicleBuilder : SceneBuilder
    {
        private readonly ProductBuilder _products;

        public VehicleBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public VehicleLibrary Build(VehicleLibrary library)
        {
            library.Set("vehicles", new Object[]
            {
                BuildVehicle("quad", "Votre quad", 0.29f, new Vector3(1.2f, 0.72f, 2.05f), 0.32f, new Vector3(0f, 0.36f, -0.22f), true, 4.6f, 1.45f),
                BuildVehicle("voiture", "Votre citadine", 0.325f, new Vector3(1.8f, 1.14f, 4.1f), 0.32f, new Vector3(0f, 0.1f, 0f), false, 6.2f, 1.08f),
                BuildVehicle("camion", "Votre camion", 0.38f, new Vector3(2.12f, 2.44f, 5.36f), 0.38f, new Vector3(0f, 0.3f, 1.5f), false, 8.8f, 0.78f)
            });
            library.Define(Colours().ToArray());
            EditorUtility.SetDirty(library);
            return library;
        }

        private static IEnumerable<VehicleLibrary.Entry> Colours()
        {
            VehicleLibrary.Entry Entry(string id, byte r, byte g, byte b, float metallic, float smoothness) => new VehicleLibrary.Entry { id = id, color = new Color32(r, g, b, 255), metallic = metallic, smoothness = smoothness };
            yield return Entry("peinture-bleue", 36, 84, 188, 0.3f, 0.84f);
            yield return Entry("peinture-rouge", 184, 28, 30, 0.2f, 0.84f);
            yield return Entry("peinture-orange", 240, 112, 34, 0.1f, 0.84f);
            yield return Entry("peinture-jaune", 250, 202, 44, 0.05f, 0.84f);
            yield return Entry("peinture-verte", 18, 84, 58, 0.3f, 0.86f);
            yield return Entry("peinture-rose", 244, 122, 172, 0.1f, 0.84f);
            yield return Entry("peinture-blanche", 238, 240, 242, 0f, 0.84f);
            yield return Entry("peinture-grise", 126, 134, 142, 0.75f, 0.78f);
            yield return Entry("peinture-noire", 14, 15, 18, 0.2f, 0.92f);
            yield return Entry("peinture-or", 232, 180, 76, 1f, 0.82f);
            yield return Entry("jantes-alu", 186, 192, 199, 1f, 0.7f);
            yield return Entry("jantes-noires", 24, 25, 28, 0.6f, 0.7f);
            yield return Entry("jantes-blanches", 236, 238, 240, 0f, 0.7f);
            yield return Entry("jantes-cuivre", 206, 122, 78, 1f, 0.74f);
            yield return Entry("jantes-or", 236, 190, 92, 1f, 0.8f);
            yield return Entry("neon-bleu", 60, 140, 255, 0f, 0.4f);
            yield return Entry("neon-violet", 168, 84, 255, 0f, 0.4f);
            yield return Entry("neon-vert", 72, 255, 132, 0f, 0.4f);
            yield return Entry("neon-rouge", 255, 58, 50, 0f, 0.4f);
        }

        /// <param name="clearance">Hauteur du bas de la carrosserie : ce qui est plus bas (bordure, trottoir) se franchit.</param>
        private VehicleView BuildVehicle(string id, string label, float wheelRadius, Vector3 size, float clearance, Vector3 seat, bool isOpen, float cameraDistance, float pitch)
        {
            var root = new GameObject("Vehicule_" + id);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = new Vector3(0f, clearance + size.y / 2f, 0f);
            var solid = root.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;

            GameObject chassis = Group(root, "Chassis"), body = Group(chassis, "Carrosserie");
            Transform model = _products.Place("vehicule-" + id, body).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>());
            Transform[] wheels = model.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).OrderByDescending(part => part.localPosition.z).ToArray();
            foreach (Transform wheel in wheels) wheel.SetParent(chassis.transform, true);

            Light Lamp(string name, LightType type, Vector3 position, float range, float intensity)
            {
                Light light = Group(body, name, position).AddComponent<Light>();
                light.type = type;
                light.range = range;
                light.intensity = intensity;
                light.enabled = false;
                return light;
            }
            Light beam = Lamp("Phares", LightType.Spot, new Vector3(0f, 0.75f, size.z / 2f + 0.05f), 30f, 260f);
            beam.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            beam.spotAngle = 70f;
            beam.innerSpotAngle = 26f;
            beam.color = new Color(1f, 0.94f, 0.82f);
            Light glow = Lamp("Neon", LightType.Point, new Vector3(0f, 0.14f, 0f), 3.6f, 14f);

            var engine = Group(root, "Moteur").AddComponent<AudioSource>();
            engine.clip = ArtLibrary.Sound("BoucleMoteur");
            engine.loop = true;
            engine.playOnAwake = false;
            engine.spatialBlend = 1f;
            engine.dopplerLevel = 0f;
            engine.rolloffMode = AudioRolloffMode.Linear;
            engine.minDistance = 7f;
            engine.maxDistance = 45f;

            root.AddComponent<VehicleView>().Set("displayName", label).Set("vehicleId", id).Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("wheelRadius", wheelRadius)
                .Set("seat", Group(body, "Siege", seat).transform).Set("isOpen", isOpen).Set("cameraDistance", cameraDistance).Set("beam", beam).Set("underGlow", glow).Set("engine", engine).Set("enginePitch", pitch)
                .Set("paint", _products.Material("PeintureVehicule")).Set("rims", _products.Material("JanteVehicule")).Set("glow", _products.Material("NeonVehicule"));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ArtLibrary.Root}/Prefabs/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<VehicleView>();
        }

        /// <summary>Pièce fermée, loin sous la rue : personne n'y va, seule sa caméra la voit.</summary>
        public VehicleStudio BuildStudio(VehicleLibrary library)
        {
            var root = new GameObject("Studio_Vehicules");
            root.transform.position = new Vector3(0f, -60f, 0f);
            Material floor = _art.Lit("Studio_Sol", new Color32(20, 24, 38, 255), 0.5f), wall = _art.Lit("Studio_Mur", new Color32(24, 29, 46, 255), 0.05f), plate = _art.Lit("Studio_Plateau", new Color32(16, 19, 30, 255), 0.6f);
            const float half = 11f, height = 7f;
            Box(root, "Sol", new Vector3(half * 2f, 0.1f, half * 2f), new Vector3(0f, -0.09f, 0f), floor, 0f);
            Box(root, "Plafond", new Vector3(half * 2f, 0.1f, half * 2f), new Vector3(0f, height, 0f), wall, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(root, "Mur_X_" + side, new Vector3(0.1f, height, half * 2f), new Vector3(side * half, height / 2f, 0f), wall, 0f);
                Box(root, "Mur_Z_" + side, new Vector3(half * 2f, height, 0.1f), new Vector3(0f, height / 2f, side * half), wall, 0f);
            }
            GameObject table = Part(root, "Plateau", MeshFactory.Lathe("Studio_Plateau", 72, new Vector2(0f, 0f), new Vector2(3.1f, 0f), new Vector2(3.14f, -0.012f), new Vector2(3.14f, -0.05f)), Vector3.zero, plate);
            Part(root, "Lueur", MeshFactory.Lathe("Studio_Lueur", 72, new Vector2(3.14f, -0.02f), new Vector2(3.18f, -0.02f), new Vector2(3.18f, -0.05f)), Vector3.zero, _art.Emissive("Studio_Lueur", new Color32(255, 96, 84, 255), 1.1f));
            foreach ((Vector3 from, Color color, float power) in new[] { (new Vector3(-5f, 5.6f, -5f), new Color(1f, 0.95f, 0.88f), 420f), (new Vector3(6f, 4.6f, -3f), new Color(0.78f, 0.87f, 1f), 260f), (new Vector3(0f, 6f, 6.5f), new Color(0.7f, 0.82f, 1f), 300f) })
            {
                Light light = Group(root, "Projecteur", from).AddComponent<Light>();
                light.transform.LookAt(root.transform.position + Vector3.up * 0.7f);
                light.type = LightType.Spot;
                light.spotAngle = 76f;
                light.innerSpotAngle = 36f;
                light.range = 18f;
                light.intensity = power;
                light.color = color;
                light.shadows = LightShadows.Soft;
            }
            var camera = Group(root, "Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 30f;
            camera.farClipPlane = 40f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return root.AddComponent<VehicleStudio>().Set("library", library).Set("view", camera).Set("turntable", table.transform);
        }
    }
}
