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
    internal sealed partial class VehicleBuilder : SceneBuilder
    {
        /// <summary>Coffre d'un véhicule. Les battants sont les pièces « Piece_ » du modèle.</summary>
        private readonly struct Trunk
        {
            public Trunk(Vector3 floor, Vector3 size, bool isOpenAir, params (string Name, Vector3 Angles)[] lids) => (Floor, Size, IsOpenAir, Lids) = (floor, size, isOpenAir, lids);
            public Vector3 Floor { get; }
            public Vector3 Size { get; }
            public bool IsOpenAir { get; }
            public (string Name, Vector3 Angles)[] Lids { get; }
        }

        private static readonly (string, Vector3)[] s_doors = { ("PorteG", new Vector3(0f, 118f, 0f)), ("PorteD", new Vector3(0f, -118f, 0f)) };
        private static readonly Dictionary<string, Trunk> s_trunks = new Dictionary<string, Trunk>
        {
            ["quad"] = new Trunk(new Vector3(0f, 0.845f, -0.8f), new Vector3(0.62f, 1f, 0.46f), true),
            ["voiture"] = new Trunk(new Vector3(0f, 0.518f, -1.4f), new Vector3(1.1f, 0.62f, 0.78f), false, ("Hayon", new Vector3(78f, 0f, 0f))),
            ["camion"] = new Trunk(new Vector3(0f, 0.795f, -1.6f), new Vector3(1.86f, 1.85f, 1.9f), false, s_doors),
            ["montagne"] = new Trunk(new Vector3(0f, 0.778f, -1.46f), new Vector3(1.36f, 1.1f, 1.34f), true, ("Hayon", new Vector3(-88f, 0f, 0f))),
            ["chenillette"] = new Trunk(new Vector3(0f, 0.905f, -1.45f), new Vector3(1.84f, 1.5f, 1.84f), false, s_doors),
            ["barque"] = new Trunk(new Vector3(0f, 0.17f, -1.5f), new Vector3(1.06f, 1f, 1.06f), true),
            ["horsbord"] = new Trunk(new Vector3(0f, 0.24f, -2.28f), new Vector3(1.64f, 1f, 1.3f), true),
            ["caboteur"] = new Trunk(new Vector3(0f, 0.45f, -2.3f), new Vector3(2.7f, 1.4f, 4.6f), true)
        };

        /// <summary>Hauteur du coussin et place du siège, tours de volant, rapports et souplesse de la caisse.</summary>
        private static readonly Dictionary<string, (float Cushion, float Seat, float Wheel, float Ratio, int Gears, float Softness)> s_cabins = new Dictionary<string, (float, float, float, float, int, float)>
        {
            ["quad"] = (0f, 0f, 0f, 1f, 1, -0.5f), // un quad penche vers l'intérieur, avec son pilote
            ["voiture"] = (0.58f, -0.24f, 0.18f, 6f, 5, 0.4f),
            ["camion"] = (1.2f, 1.36f, 0.21f, 8f, 6, 0.62f),
            ["montagne"] = (0.93f, 0f, 0.19f, 6.5f, 6, 0.55f),
            ["chenillette"] = (1.2f, 1f, 0.19f, 7f, 1, 0.3f),
            ["barque"] = (0.5f, -0.7f, 0.155f, 2f, 1, 0.3f),
            ["horsbord"] = (0.7f, -0.31f, 0.175f, 2.5f, 1, 0.3f),
            ["caboteur"] = (1.2f, 1.72f, 0.21f, 3f, 1, 0.25f)
        };

        private readonly ProductBuilder _products;

        private readonly ProductModelLibrary _models;
        private readonly CartonView _carton;

        public VehicleBuilder(ArtLibrary art, ProductBuilder products, ProductModelLibrary models, CartonView carton) : base(art) => (_products, _models, _carton) = (products, models, carton);

        public VehicleLibrary Build(VehicleLibrary library)
        {
            library.Set("vehicles", new Object[]
            {
                BuildVehicle("quad", "Votre quad", 0.29f, new Vector3(1.2f, 0.72f, 2.05f), 0.32f, new Vector3(0f, 0.36f, -0.22f), true, 4.6f, 1.45f),
                BuildVehicle("voiture", "Votre citadine", 0.325f, new Vector3(1.8f, 1.14f, 4.1f), 0.32f, new Vector3(0f, 0.1f, 0f), false, 6.2f, 1.08f),
                BuildVehicle("camion", "Votre camion", 0.38f, new Vector3(2.12f, 2.44f, 5.36f), 0.38f, new Vector3(0f, 0.3f, 1.5f), false, 8.8f, 0.78f),
                BuildVehicle("montagne", "Votre tout-terrain", 0.42f, new Vector3(1.96f, 1.48f, 4.86f), 0.42f, new Vector3(0f, 0.3f, 0.1f), false, 7.2f, 0.92f),
                BuildVehicle("chenillette", "Votre chenillette", 0.27f, new Vector3(2.44f, 2.1f, 5.6f), 0.42f, new Vector3(0f, 0.6f, 1.1f), false, 9.4f, 0.62f, 0.25f),
                BuildVehicle("barque", "Votre barque", 0.3f, new Vector3(1.9f, 0.95f, 4.8f), -0.25f, Vector3.zero, false, 6.8f, 1.2f),
                BuildVehicle("horsbord", "Votre hors-bord", 0.3f, new Vector3(2.45f, 1.5f, 6.9f), -0.3f, Vector3.zero, false, 9.6f, 1.05f),
                BuildVehicle("caboteur", "Votre caboteur", 0.3f, new Vector3(3.6f, 3.4f, 10.4f), -0.4f, Vector3.zero, false, 15f, 0.62f)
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
        private VehicleView BuildVehicle(string id, string label, float wheelRadius, Vector3 size, float clearance, Vector3 seat, bool isOpen, float cameraDistance, float pitch, float forward = 0f)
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
            Transform Point(string name) => model.Find("Point_" + name);
            var cabin = s_cabins[id];
            Transform eye = Group(body, "Oeil", Point("Oeil").localPosition).transform;
            // Le bonhomme a une grosse tête : dans une cabine il est réduit, assis sur le coussin, les yeux à hauteur de la vue.
            float driver = 1f;
            if (!isOpen)
            {
                const float hips = 0.42f, eyes = 1.347f;
                driver = (eye.localPosition.y - cabin.Cushion) / (eyes - hips);
                seat = new Vector3(eye.localPosition.x, cabin.Cushion - hips * driver, cabin.Seat);
            }
            Transform place = Group(body, "Siege", seat).transform;
            place.localScale = Vector3.one * driver;

            // Le passager est assis à côté ; sur un quad, derrière le pilote.
            Transform beside = Group(body, "Siege_Passager", isOpen ? seat + new Vector3(0f, 0.04f, -0.46f) : new Vector3(-seat.x, seat.y, seat.z)).transform;
            beside.localScale = place.localScale;
            Vector3 view = eye.localPosition;
            Transform besideEye = Group(body, "Oeil_Passager", isOpen ? view + new Vector3(0f, 0.12f, -0.46f) : new Vector3(-view.x, view.y, view.z)).transform;

            // Le volant tourne autour de sa colonne, les mains le suivent.
            Vector3 hub = Point("Volant").localPosition, column = Point("VolantAxe").localPosition - hub;
            Transform wheelPivot = Group(body, "Volant", hub).transform;
            wheelPivot.localRotation = Quaternion.LookRotation(-column, isOpen ? Vector3.forward : Vector3.up);
            model.Find("Piece_Volant").SetParent(wheelPivot, true);
            Object[] grips = new[] { -1f, 1f }.Select(side =>
            {
                Transform grip = Group(wheelPivot.gameObject, side < 0f ? "Main_Gauche" : "Main_Droite").transform;
                if (isOpen) grip.position = body.transform.TransformPoint(new Vector3(side * 0.37f, 1.045f, 0.225f));
                else grip.localPosition = new Vector3(side * cabin.Wheel * 0.97f, 0.035f, -0.02f);
                return (Object)grip;
            }).ToArray();
            Dashboard dashboard = BuildDashboard(model, Point);

            Trunk load = s_trunks[id];
            VehicleTrunk trunk = body.AddComponent<VehicleTrunk>().Set("displayName", "le coffre").Set("floor", load.Floor).Set("size", load.Size).Set("isOpenAir", load.IsOpenAir)
                .Set("lids", load.Lids.Select(lid => (Object)model.Find("Piece_" + lid.Name)).ToArray()).Set("models", _models).Set("carton", _carton)
                .Set("ghost", _art.Transparent("Pose_Libre", new Color(0.36f, 0.94f, 0.62f, 0.34f), 0f, false)).Set("openAngles", load.Lids.Select(lid => lid.Angles).ToArray());

            Light Lamp(string name, LightType type, Vector3 position, float range, float intensity)
            {
                Light light = Group(body, name, position).AddComponent<Light>();
                light.type = type;
                light.range = range;
                light.intensity = intensity;
                light.enabled = false;
                return light;
            }
            Light beam = Lamp("Phares", LightType.Spot, new Vector3(0f, Mathf.Max(0.75f, clearance + size.y * 0.6f), size.z / 2f + forward + 0.05f), 30f, 260f);
            beam.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            beam.spotAngle = 70f;
            beam.innerSpotAngle = 26f;
            beam.color = new Color(1f, 0.94f, 0.82f);
            Light glow = Lamp("Neon", LightType.Point, new Vector3(0f, 0.14f, 0f), 3.6f, 14f);

            var engine = Group(root, "Moteur").AddComponent<AudioSource>();
            engine.clip = ArtLibrary.Sound(VehicleCatalog.Find(id).IsBoat ? "BoucleBateau" : "BoucleMoteur");
            engine.loop = true;
            engine.playOnAwake = false;
            engine.spatialBlend = 1f;
            engine.dopplerLevel = 0f;
            engine.rolloffMode = AudioRolloffMode.Linear;
            engine.minDistance = 7f;
            engine.maxDistance = 45f;

            bool hasTyres = tracks.Length == 0 && !VehicleCatalog.Find(id).IsBoat;
            AudioSource tyres = null;
            var marks = new List<Object>();
            if (hasTyres)
            {
                tyres = Group(root, "Pneus").AddComponent<AudioSource>();
                tyres.clip = ArtLibrary.Sound("BouclePneus");
                tyres.loop = true;
                tyres.playOnAwake = false;
                tyres.spatialBlend = 1f;
                tyres.dopplerLevel = 0f;
                tyres.rolloffMode = AudioRolloffMode.Linear;
                tyres.minDistance = 7f;
                tyres.maxDistance = 55f;
                Material rubber = _art.Transparent("Trace_Pneu", new Color(0.02f, 0.02f, 0.022f, 0.42f), 0f, false);
                foreach (Transform wheel in wheels.Where(wheel => wheel.localPosition.z < 0f))
                {
                    GameObject mark = Group(root, "Trace_Pneu", new Vector3(wheel.localPosition.x, 0.012f, wheel.localPosition.z));
                    mark.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // la trace est à plat sur la route
                    var trail = mark.AddComponent<TrailRenderer>();
                    trail.alignment = LineAlignment.TransformZ;
                    trail.sharedMaterial = rubber;
                    trail.time = 14f;
                    trail.widthMultiplier = Mathf.Clamp(size.x * 0.1f, 0.12f, 0.24f);
                    trail.minVertexDistance = 0.18f;
                    trail.emitting = false;
                    trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    marks.Add(trail);
                }
            }

            // Toute la carrosserie se froisse, sauf les compteurs.
            var sheets = root.AddComponent<DentedBody>().Set("sheets", model.GetComponentsInChildren<MeshFilter>().Where(part => part.GetComponentInParent<Dashboard>() == null).Cast<Object>().ToArray());
            var vehicle = root.AddComponent<VehicleView>();
            if (hasTyres) vehicle.Set("tyres", tyres); // ni bateau, ni chenilles
            vehicle.Set("marks", marks.ToArray()).Set("sheets", sheets).Set("passengerSeats", new Object[] { beside }).Set("passengerEyes", new Object[] { besideEye }).Set("displayName", label).Set("vehicleId", id).Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("wheelRadius", wheelRadius).Set("tracks", tracks.Cast<Object>().ToArray()).Set("trunk", trunk).Set("dashboard", dashboard)
                .Set("eye", eye).Set("steeringWheel", wheelPivot).Set("steeringRatio", cabin.Ratio).Set("grips", grips).Set("gears", cabin.Gears).Set("softness", cabin.Softness)
                .Set("glassOutside", _products.Material("VerreAuto")).Set("glassInside", _art.Transparent("Vitre_Habitacle", new Color32(196, 214, 222, 12), 0.9f, true))
                .Set("seat", place).Set("isOpen", isOpen).Set("cameraDistance", cameraDistance).Set("beam", beam).Set("underGlow", glow).Set("engine", engine).Set("enginePitch", pitch)
                .Set("paint", _products.Material("PeintureVehicule")).Set("rims", _products.Material("JanteVehicule")).Set("glow", _products.Material("NeonVehicule"));
            if (VehicleCatalog.Find(id).IsBoat) MakeFloat(root, root.GetComponent<VehicleView>(), size, id);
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

        private Mesh _dashboardGlass;

        /// <summary>Carré d'un écran de bord, le même pour tous. Il est enregistré : un prefab ne garde pas une forme sans fichier.</summary>
        private Mesh DashboardGlass => _dashboardGlass != null ? _dashboardGlass : _dashboardGlass = _art.Save(MeshFactory.Picture("Ecran_Tableau", 1f, 1f));

        /// <summary>Compteurs et écran central : deux surfaces posées sur les dalles noires du modèle, et le panneau qui les dessine.</summary>
        private Dashboard BuildDashboard(Transform model, System.Func<string, Transform> point)
        {
            GameObject root = Group(model.gameObject, "Tableau");
            MeshRenderer Glass(string name, out float shape)
            {
                shape = 1f;
                if (point(name) == null) return null;
                Vector3 middle = point(name).localPosition, corner = point(name + "Coin").localPosition - middle;
                float width = 2f * Mathf.Abs(corner.x), height = 2f * new Vector2(corner.y, corner.z).magnitude;
                shape = width / height;
                GameObject glass = Group(root, name, middle);
                glass.transform.localRotation = Quaternion.LookRotation(middle - point(name + "Axe").localPosition);
                glass.transform.localScale = new Vector3(width, height, 1f);
                glass.AddComponent<MeshFilter>().sharedMesh = DashboardGlass;
                var renderer = glass.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _art.Unlit("Ecran_Pompe", Color.black);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return renderer;
            }
            MeshRenderer cluster = Glass("Compteur", out float wide), centre = Glass("Ecran", out float tall);
            GameObject panel = Group(root, "Affichage");
            panel.SetActive(false);
            Dashboard board = root.AddComponent<Dashboard>().Set("document", panel.AddComponent<UnityEngine.UIElements.UIDocument>()).Set("settings", ProjectBuilder.BuildPanelSettings())
                .Set("font", AssetDatabase.LoadAssetAtPath<Font>(ArtLibrary.Root + "/UI/Polices/Manrope_700Bold.ttf")).Set("cluster", cluster).Set("shapes", new Vector2(wide, tall));
            if (centre != null) board.Set("centre", centre);
            return board;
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
