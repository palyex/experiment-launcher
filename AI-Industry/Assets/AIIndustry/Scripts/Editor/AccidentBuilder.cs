using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>Tout ce qu'il faut pour un accident : le camion et ses deux pompiers, le feu, l'eau et le tuyau. Caché tant qu'il ne se passe rien.</summary>
    internal sealed class AccidentBuilder : SceneBuilder
    {
        private const int HosePoints = 28;

        private readonly ProductBuilder _products;

        public AccidentBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public RoadAccident Build(GameObject parent, AvatarView avatar)
        {
            GameObject root = Group(parent, "Accident");
            FireEngine engine = BuildEngine(root);
            Object[] crew = { BuildFirefighter(root, "Pompier_Lance", avatar, "peau-jaune", true), BuildFirefighter(root, "Pompier_Equipier", avatar, "peau-chocolat", false) };

            LineRenderer hose = Group(root, "Tuyau").AddComponent<LineRenderer>();
            hose.positionCount = HosePoints;
            hose.widthMultiplier = 0.075f;
            hose.numCapVertices = 2;
            hose.numCornerVertices = 3;
            hose.sharedMaterial = _art.Lit("Tuyau_Pompiers", new Color32(186, 44, 34, 255), 0.25f);
            hose.shadowCastingMode = ShadowCastingMode.Off;
            hose.enabled = false;
            // Rangés jusqu'au premier accident : sinon ils attendraient au milieu du logement.
            engine.gameObject.SetActive(false);
            foreach (Component man in crew) man.gameObject.SetActive(false);
            return root.AddComponent<RoadAccident>().Set("engine", engine).Set("crew", crew).Set("fire", BuildFire(root)).Set("hose", hose);
        }

        private FireEngine BuildEngine(GameObject root)
        {
            GameObject truck = Group(root, "Camion_Pompiers"), body = Group(truck, "Carrosserie");
            Transform model = _products.Place("rue-camion-pompiers", body).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>());
            Transform[] wheels = model.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).ToArray();
            foreach (Transform wheel in wheels) wheel.SetParent(truck.transform, true);

            var solid = truck.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            Collider(truck, new Vector3(2.1f, 2.2f, 5.3f), new Vector3(0f, 1.4f, 0f));

            // Éclats bleus : à gauche, puis à droite.
            Material blue = _art.Emissive("Gyrophare_Bleu", new Color32(56, 120, 255, 255), 9f);
            Object[] flashes = new[] { -1f, 1f }.Select((side, i) =>
            {
                GameObject flash = Group(body, "Eclat_" + (i + 1));
                foreach ((string name, Vector3 size, Vector3 at) in new[]
                {
                    ("Dome", new Vector3(0.48f, 0.09f, 0.22f), new Vector3(side * 0.53f, 2.488f, 1.66f)), ("Calandre", new Vector3(0.11f, 0.045f, 0.012f), new Vector3(side * 0.26f, 1.02f, 2.675f)),
                    ("Arriere", new Vector3(0.075f, 0.11f, 0.012f), new Vector3(side * 0.93f, 2.3f, -2.63f))
                }) Box(flash, "Bleu_" + name, size, at, blue, 0f).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                PointLight(flash, "Lueur_Bleue", new Vector3(side * 1.1f, 2.95f, 1.2f), new Color(0.2f, 0.42f, 1f), 26f, 17f, false);
                return (Object)flash;
            }).ToArray();

            Light beam = Group(body, "Phares", new Vector3(0f, 0.95f, 2.75f)).AddComponent<Light>();
            beam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            beam.type = LightType.Spot;
            beam.spotAngle = 68f;
            beam.innerSpotAngle = 26f;
            beam.range = 26f;
            beam.intensity = 130f;
            beam.color = new Color(1f, 0.95f, 0.85f);

            LoopFader siren = Loop(truck, "Sirene", "BoucleSirene", 0.62f, 0.5f, 1f, 7f, 170f), engine = Loop(truck, "Moteur", "BoucleMoteur", 0.42f, 0.8f, 0.7f, 4f, 40f);
            Object[] doors = { Group(truck, "Porte_1", new Vector3(1.75f, 0f, 1.5f)).transform, Group(truck, "Porte_2", new Vector3(1.75f, 0f, 0.3f)).transform };
            return truck.AddComponent<FireEngine>().Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("flashes", flashes).Set("beam", beam).Set("siren", siren).Set("engine", engine)
                .Set("doors", doors).Set("outlet", Group(truck, "Prise_Tuyau", new Vector3(0.52f, 0.9f, -2.76f)).transform);
        }

        private Firefighter BuildFirefighter(GameObject root, string name, AvatarView avatar, string skin, bool hasNozzle)
        {
            GameObject man = Group(root, name);
            var look = (AvatarView)PrefabUtility.InstantiatePrefab(avatar, man.transform);
            var solid = man.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            CapsuleCollider body = man.AddComponent<CapsuleCollider>();
            body.radius = 0.27f;
            body.height = 1.62f;
            body.center = new Vector3(0f, 0.82f, 0f);
            var fighter = man.AddComponent<Firefighter>().Set("avatar", look).Set("coat", _products.Prefab("pompier-veste")).Set("helmet", _products.Prefab("pompier-casque")).Set("skin", skin);
            if (!hasNozzle) return fighter;

            GameObject nozzle = Group(man, "Lance", new Vector3(0f, 0.86f, 0.42f));
            _products.Place("pompier-lance", nozzle);
            // Le jet : serré à la sortie, il s'ouvre et se brise en arrivant.
            ParticleSystem jet = CrashBuilder.System(nozzle, "Jet", 420, 0.4f, 0.46f, 13f, 13f, 0.05f, 0.09f, 1.6f, 1f);
            jet.transform.localPosition = new Vector3(0f, 0f, 0.26f);
            ParticleSystem.MainModule main = jet.main;
            main.loop = true;
            main.startSpeed = 13f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.SetStartColor(new Color(0.86f, 0.93f, 1f, 0.62f));
            ParticleSystem.EmissionModule emission = jet.emission;
            emission.rateOverTime = 420f;
            ParticleSystem.ShapeModule shape = jet.shape;
            shape.radius = 0.02f;
            ParticleSystem.SizeOverLifetimeModule size = jet.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 2.4f), new Keyframe(1f, 6f)));
            ParticleSystem.ColorOverLifetimeModule fade = jet.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
            gradient.alphaKeys = new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) };
            fade.color = gradient;
            ParticleSystemRenderer water = CrashBuilder.Look(jet, _art.SnowDust("Neige_Poudre"), null);
            water.renderMode = ParticleSystemRenderMode.Stretch;
            water.velocityScale = 0.035f;
            water.lengthScale = 1.2f;
            return fighter.Set("nozzle", nozzle.transform).Set("jet", jet).Set("hiss", Loop(nozzle, "Bruit_Eau", "BoucleLance", 0.5f, 0.5f, 0.9f, 4f, 45f));
        }

        private CarFire BuildFire(GameObject root)
        {
            GameObject fire = Group(root, "Feu");
            Material material = _art.Fire("Flammes_Voiture", 3.6f);
            Mesh flame = MeshFactory.Picture("Flamme_Voiture", 1f, 1f);
            // Cinq rideaux de flammes croisés sur le capot.
            Object[] flames = Enumerable.Range(0, 5).Select(i =>
            {
                float turn = i * 36f, size = new[] { 1.25f, 1.5f, 1.1f, 1.35f, 0.95f }[i];
                GameObject holder = Group(fire, "Flamme_" + (i + 1), new Vector3(Mathf.Sin(turn * 0.12f) * 0.16f, -0.12f, Mathf.Cos(turn * 0.12f) * 0.12f), turn);
                holder.transform.localScale = new Vector3(size, size * 1.15f, 1f);
                Part(holder, "Rideau_" + (i + 1), flame, new Vector3(0f, 0.5f, 0f), material).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return (Object)holder.transform;
            }).ToArray();

            Material puff = _art.SnowDust("Neige_Poudre");
            ParticleSystem smoke = Column(fire, "Fumee_Noire", 260, 4.5f, 7f, 1.4f, 2.5f, 0.5f, 0.9f, 9f, -0.06f, new Color(0.055f, 0.052f, 0.05f, 0.62f), puff, 5.5f);
            ParticleSystem.ForceOverLifetimeModule wind = smoke.forceOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = 0.28f;
            wind.z = 0.1f;
            ParticleSystem steam = Column(fire, "Vapeur", 200, 1.1f, 2.2f, 1.2f, 3f, 0.25f, 0.5f, 38f, -0.08f, new Color(0.93f, 0.95f, 0.98f, 0.42f), puff, 5f);
            ParticleSystem embers = Column(fire, "Flammeches", 80, 0.8f, 2f, 1.4f, 3.4f, 0.012f, 0.03f, 24f, -0.16f, Color.white, _art.Emissive("Etincelle_Choc", new Color32(255, 188, 96, 255), 7f), 1f);

            Light glow = PointLight(fire, "Lueur", new Vector3(0f, 0.8f, 0f), new Color(1f, 0.5f, 0.18f), 0f, 13f, false);
            return fire.AddComponent<CarFire>().Set("flames", flames).Set("smoke", smoke).Set("steam", steam).Set("embers", embers).Set("glow", glow).Set("crackle", Loop(fire, "Crepitement", "BoucleIncendie", 0.75f, 1f, 0.9f, 4f, 55f));
        }

        /// <summary>Colonne qui monte en continu ; CarFire règle son débit.</summary>
        internal static ParticleSystem Column(GameObject parent, string name, int most, float shortest, float longest, float slow, float fast, float small, float large, float angle, float gravity, Color color, Material material, float growth)
        {
            ParticleSystem system = CrashBuilder.System(parent, name, most, shortest, longest, slow, fast, small, large, angle, gravity);
            system.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            system.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.SetStartColor(color);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            CrashBuilder.Look(system, material, null).maxParticleSize = 2f;
            CrashBuilder.Fade(system, growth);
            return system;
        }
    }
}
