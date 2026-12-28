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
                BuildVehicle("quad", "Votre quad", 0.29f, new Vector3(1.2f, 0.72f, 2.05f), 0.32f, new Vector3(0f, 0.36f, -0.22f), true, 4.6f, 1.45f, cargo: (new Vector3(0f, 0.93f, -0.72f), new Vector2Int(2, 1))),
                BuildVehicle("voiture", "Votre citadine", 0.325f, new Vector3(1.8f, 1.14f, 4.1f), 0.32f, new Vector3(0f, 0.1f, 0f), false, 6.2f, 1.08f),
                BuildVehicle("camion", "Votre camion", 0.38f, new Vector3(2.12f, 2.44f, 5.36f), 0.38f, new Vector3(0f, 0.3f, 1.5f), false, 8.8f, 0.78f),
                BuildVehicle("montagne", "Votre tout-terrain", 0.42f, new Vector3(1.96f, 1.48f, 4.86f), 0.42f, new Vector3(0f, 0.3f, 0.1f), false, 7.2f, 0.92f, cargo: (new Vector3(0f, 0.775f, -1.46f), new Vector2Int(2, 3))),
                BuildVehicle("chenillette", "Votre chenillette", 0.27f, new Vector3(2.44f, 2.1f, 5.6f), 0.42f, new Vector3(0f, 0.6f, 1.1f), false, 9.4f, 0.62f, 0.25f)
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
        private VehicleView BuildVehicle(string id, string label, float wheelRadius, Vector3 size, float clearance, Vector3 seat, bool isOpen, float cameraDistance, float pitch, float forward = 0f, (Vector3 Floor, Vector2Int Grid)? cargo = null)
        {
            var root = new GameObject("Vehicule_" + id);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = new Vector3(0f, clearance + size.y / 2f, forward);
            var solid = root.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;

            GameObject chassis = Group(root, "Chassis"), body = Group(chassis, "Carrosserie");
            Transform model = _products.Place("vehicule-" + id, body).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>());
            Transform[] wheels = model.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).OrderByDescending(part => part.localPosition.z).ToArray();
            foreach (Transform wheel in wheels) wheel.SetParent(chassis.transform, true);

            TrackView[] tracks = id == "chenillette" ? new[] { BuildTrack(chassis, wheels, -1f), BuildTrack(chassis, wheels, 1f) } : new TrackView[0];
            GameObject[] boxes = cargo.HasValue ? BuildCargo(body, cargo.Value.Floor, cargo.Value.Grid) : new GameObject[0];

            Light Lamp(string name, LightType type, Vector3 position, float range, float intensity)
            {
                Light light = Group(body, name, position).AddComponent<Light>();
                light.type = type;
                light.range = range;
                light.intensity = intensity;
                light.enabled = false;
                return light;
            }
            Light beam = Lamp("Phares", LightType.Spot, new Vector3(0f, 0.75f, size.z / 2f + forward + 0.05f), 30f, 260f);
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

            root.AddComponent<VehicleView>().Set("displayName", label).Set("vehicleId", id).Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("wheelRadius", wheelRadius).Set("tracks", tracks.Cast<Object>().ToArray()).Set("cargo", boxes.Cast<Object>().ToArray())
                .Set("seat", Group(body, "Siege", seat).transform).Set("isOpen", isOpen).Set("cameraDistance", cameraDistance).Set("beam", beam).Set("underGlow", glow).Set("engine", engine).Set("enginePitch", pitch)
                .Set("paint", _products.Material("PeintureVehicule")).Set("rims", _products.Material("JanteVehicule")).Set("glow", _products.Material("NeonVehicule"));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ArtLibrary.Root}/Prefabs/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<VehicleView>();
        }

        private TrackView BuildTrack(GameObject chassis, Transform[] wheels, float side)
        {
            Transform[] rollers = wheels.Where(wheel => wheel.localPosition.x * side > 0f).ToArray();
            GameObject track = Group(chassis, side > 0f ? "Chenille_Droite" : "Chenille_Gauche", new Vector3(rollers[0].localPosition.x, 0f, 0f));
            GameObject link = _products.Place("vehicule-patin", track).gameObject;
            PrefabUtility.UnpackPrefabInstance(link, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(link.GetComponent<ProductModel>());
            return track.AddComponent<TrackView>().Set("link", link.transform).Set("wheels", rollers.Select(wheel => new Vector2(wheel.localPosition.z, wheel.localPosition.y)).ToArray());
        }

        /// <summary>Cartons empilés sur deux rangs. Le joueur les voit apparaître quand il charge.</summary>
        private GameObject[] BuildCargo(GameObject body, Vector3 floor, Vector2Int grid)
        {
            Material card = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f), tape = _art.Lit("Ruban_Adhesif", new Color32(208, 180, 134, 255), 0.55f);
            GameObject load = Group(body, "Chargement", floor);
            var boxes = new List<GameObject>();
            float width = grid.y > 1 ? 0.52f : 0.34f, depth = grid.y > 1 ? 0.42f : 0.36f, height = grid.y > 1 ? 0.34f : 0.26f;
            for (int layer = 0; layer < 2; layer++)
                for (int row = 0; row < grid.y; row++)
                    for (int column = 0; column < grid.x; column++)
                    {
                        int number = boxes.Count;
                        GameObject box = Group(load, $"Carton_{number + 1}", new Vector3((column - (grid.x - 1) / 2f) * (width + 0.04f), layer * (height + 0.004f), ((grid.y - 1) / 2f - row) * (depth + 0.04f)));
                        box.transform.localRotation = Quaternion.Euler(0f, (number * 37 % 9) - 4f, 0f);
                        Box(box, "Boite", new Vector3(width, height, depth), new Vector3(0f, height / 2f, 0f), card, 0.006f);
                        Box(box, "Ruban", new Vector3(0.05f, height + 0.004f, depth + 0.004f), new Vector3(0f, height / 2f, 0f), tape, 0f);
                        box.SetActive(false);
                        boxes.Add(box);
                    }
            return boxes.ToArray();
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
