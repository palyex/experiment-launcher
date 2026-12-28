using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Voitures des habitants et passants : ce que TownLife fait bouger.</summary>
    internal sealed class TownBuilder : SceneBuilder
    {
        private const int People = 20;
        private static readonly string[] s_paints = { "AutoBleue", "AutoRouge", "AutoBlanche", "AutoGrise", "AutoOrange", "AutoJaune", "AutoBleue", "AutoBlanche", "AutoGrise", "AutoRouge", "AutoBleue", "AutoOrange" };

        private readonly ProductBuilder _products;

        public TownBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public TownLife Build(AvatarView avatar, IEnumerable<Object> gates)
        {
            var root = new GameObject("Vie_Du_Quartier");
            GameObject street = Group(root, "Voitures"), walkers = Group(root, "Passants");
            Object[] cars = s_paints.Select((paint, i) => (Object)BuildCar(street, i, paint)).ToArray();
            Object[] people = Enumerable.Range(0, People).Select(i => (Object)BuildPasserby(walkers, i, avatar)).ToArray();
            return root.AddComponent<TownLife>().Set("cars", cars).Set("people", people).Set("gates", gates.ToArray());
        }

        private TrafficCar BuildCar(GameObject street, int index, string paint)
        {
            GameObject car = Group(street, "Voiture_" + (index + 1), new Vector3(0f, TownLife.RoadY, 0f)), body = Group(car, "Carrosserie");
            Transform model = _products.Place("rue-voiture", body).transform;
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
            return car.AddComponent<TrafficCar>().Set("body", body.transform).Set("wheels", wheels.Cast<Object>().ToArray()).Set("beam", beam).Set("engine", engine);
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
