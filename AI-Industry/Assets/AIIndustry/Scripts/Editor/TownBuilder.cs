using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>Voitures des habitants et passants : ce que TownLife fait bouger.</summary>
    internal sealed class TownBuilder : SceneBuilder
    {
        private const int People = 20, Villagers = 18;
        private static readonly string[] s_paints = { "AutoBleue", "AutoRouge", "AutoBlanche", "AutoGrise", "AutoOrange", "AutoJaune", "AutoBleue", "AutoBlanche", "AutoGrise", "AutoRouge", "AutoBleue", "AutoOrange" };

        private readonly ProductBuilder _products;

        public TownBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public TownLife Build(AvatarView avatar, IEnumerable<Object> gates)
        {
            var root = new GameObject("Vie_Du_Quartier");
            GameObject street = Group(root, "Voitures"), walkers = Group(root, "Passants");
            Object[] cars = s_paints.Select((paint, i) => (Object)BuildCar(street, i, paint)).ToArray();
            Object[] people = Enumerable.Range(0, People).Select(i => (Object)BuildPasserby(walkers, i, avatar)).ToArray();
            return root.AddComponent<TownLife>().Set("cars", cars).Set("people", people).Set("gates", gates.ToArray()).Set("accident", new AccidentBuilder(_art, _products).Build(root, avatar));
        }

        /// <summary>À la montagne : voitures du village et déneigeuses.</summary>
        public TownLife BuildMountain(Vector3[] road, SnowyRoads snow, AvatarView avatar)
        {
            var root = new GameObject("Vie_Du_Village");
            GameObject street = Group(root, "Voitures"), ploughs = Group(root, "Deneigeuses"), walkers = Group(root, "Passants");
            Object[] people = Enumerable.Range(0, Villagers).Select(i => (Object)BuildPasserby(walkers, i, avatar)).ToArray();
            Object[] cars = s_paints.Take(9).Select((paint, i) => (Object)BuildCar(street, i, paint)).ToArray();
            int[][] rounds = { new[] { 0, 1 }, new[] { 2 }, new[] { 3, 1, 0 } };
            return root.AddComponent<TownLife>().Set("accident", new AccidentBuilder(_art, _products).Build(root, avatar)).Set("cars", cars).Set("people", people).Set("road", road).Set("snow", snow).Set("ploughs", rounds.Select((round, i) => (Object)BuildPlough(ploughs, i, round)).ToArray());
        }

        /// <summary>Aux îles : quelques voitures sur la rue du port et des promeneurs jusque sur la plage.</summary>
        public TownLife BuildIslands(AvatarView avatar)
        {
            var root = new GameObject("Vie_Des_Iles");
            GameObject street = Group(root, "Voitures"), walkers = Group(root, "Passants");
            Object[] people = Enumerable.Range(0, Villagers).Select(i => (Object)BuildPasserby(walkers, i, avatar)).ToArray();
            Object[] cars = s_paints.Take(5).Select((paint, i) => (Object)BuildCar(street, i, paint)).ToArray();
            return root.AddComponent<TownLife>().Set("region", Core.Region.Islands).Set("cars", cars).Set("people", people).Set("accident", new AccidentBuilder(_art, _products).Build(root, avatar));
        }

        private SnowPlough BuildPlough(GameObject street, int index, int[] rounds)
        {
            TrafficCar car = BuildCar(street, index, "AutoOrange", "rue-deneigeuse", "Deneigeuse_");
            car.Set("halfLength", 3.4f);
            Object.DestroyImmediate(car.GetComponent<BoxCollider>());
            Collider(car.gameObject, new Vector3(2.2f, 2.5f, 5.6f), new Vector3(0f, 1.6f, -0.3f));
            Collider(car.gameObject, new Vector3(3.6f, 1f, 0.5f), new Vector3(0f, 0.6f, 3.15f)); // la lame
            GameObject body = car.transform.Find("Carrosserie").gameObject;
            Object[] beacons = new[] { -0.62f, 0.62f }.Select((x, i) =>
            {
                Light beacon = Group(body, "Gyrophare_" + (i + 1), new Vector3(x, 2.6f, 1.5f)).AddComponent<Light>();
                beacon.type = LightType.Spot;
                beacon.spotAngle = 74f;
                beacon.innerSpotAngle = 30f;
                beacon.range = 17f;
                beacon.intensity = 130f;
                beacon.color = new Color(1f, 0.52f, 0.08f);
                return (Object)beacon;
            }).ToArray();
            return car.gameObject.AddComponent<SnowPlough>().Set("spray", BuildSpray(car.gameObject)).Set("beacons", beacons).Set("rounds", rounds);
        }

        /// <summary>Neige que la lame rejette sur le côté droit de la route.</summary>
        private ParticleSystem BuildSpray(GameObject plough)
        {
            GameObject holder = Group(plough, "Neige_Projetee", new Vector3(1.5f, 0.35f, 3.3f));
            holder.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, 0.55f, 0.35f));
            var spray = holder.AddComponent<ParticleSystem>();
            spray.Stop();
            ParticleSystem.MainModule main = spray.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.94f, 1f, 0.75f), new Color(1f, 1f, 1f, 0.5f));
            main.gravityModifier = 0.75f;
            main.maxParticles = 420;
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.3f;
            ParticleSystem.SizeOverLifetimeModule size = spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.7f));
            ParticleSystem.ColorOverLifetimeModule fade = spray.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
            gradient.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) };
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _art.SnowDust("Neige_Poudre");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return spray;
        }

        private TrafficCar BuildCar(GameObject street, int index, string paint, string shape = "rue-voiture", string name = "Voiture_")
        {
            GameObject car = Group(street, name + (index + 1), new Vector3(0f, TownLife.RoadY, 0f)), body = Group(car, "Carrosserie");
            Transform model = _products.Place(shape, body).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>());
            Material from = _products.Material("AutoBleue"), to = _products.Material(paint);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>()) part.sharedMaterials = part.sharedMaterials.Select(material => material == from ? to : material).ToArray();
            Transform[] wheels = model.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).ToArray();
            foreach (Transform wheel in wheels) wheel.SetParent(car.transform, true);

            var solid = car.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            Collider(car, new Vector3(1.8f, 1.14f, 4.1f), new Vector3(0f, 0.32f + 0.57f, 0f));

            Light beam = Group(body, "Phares", new Vector3(0f, 0.7f, 2.1f)).AddComponent<Light>();
            beam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            beam.type = LightType.Spot;
            beam.spotAngle = 66f;
            beam.innerSpotAngle = 24f;
            beam.range = 20f;
            beam.intensity = 90f;
            beam.color = new Color(1f, 0.94f, 0.82f);
            beam.enabled = false;

            var engine = Group(car, "Moteur").AddComponent<AudioSource>();
            engine.clip = ArtLibrary.Sound("BoucleMoteur");
            engine.loop = true;
            engine.playOnAwake = true;
            engine.volume = 0.2f;
            engine.spatialBlend = 1f;
            engine.dopplerLevel = 0f;
            engine.rolloffMode = AudioRolloffMode.Linear;
            engine.minDistance = 3f;
            engine.maxDistance = 24f;
            var sheets = car.AddComponent<DentedBody>().Set("sheets", model.GetComponentsInChildren<MeshFilter>().Cast<Object>().ToArray());
            return car.AddComponent<TrafficCar>().Set("sheets", sheets).Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("beam", beam).Set("engine", engine);
        }

        private static Passerby BuildPasserby(GameObject parent, int index, AvatarView avatar)
        {
            GameObject person = Group(parent, "Passant_" + (index + 1), new Vector3(0f, TownLife.WalkY, 0f));
            var look = (AvatarView)PrefabUtility.InstantiatePrefab(avatar, person.transform);
            var solid = person.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;
            CapsuleCollider body = person.AddComponent<CapsuleCollider>();
            body.radius = 0.27f;
            body.height = 1.62f;
            body.center = new Vector3(0f, 0.82f, 0f);
            return person.AddComponent<Passerby>().Set("displayName", "Passant").Set("avatar", look);
        }
    }
}
