using System.Linq;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Chariot élévateur : modèles de Blender (voir Outils/blender/chariot.py), collisionneur, son et cadre au sol.</summary>
    internal sealed class ForkliftBuilder : SceneBuilder
    {
        private readonly ProductBuilder _products;

        public ForkliftBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public ForkliftView Build(GameObject parent, Vector3 position, float yaw)
        {
            GameObject root = Group(parent, "Chariot_Elevateur", position, yaw);
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.9f, 2.06f, 1.38f);
            box.center = new Vector3(0f, 1.1f, 0.28f);
            var solid = root.AddComponent<Rigidbody>();
            solid.isKinematic = true;
            solid.useGravity = false;

            Transform body = Model("chariot", root), forks = Model("chariot-fourches", root);
            forks.localPosition = body.Cast<Transform>().First(part => part.name == "Point_Tablier").localPosition;
            GameObject load = Group(forks.gameObject, "Charge", new Vector3(0f, -0.025f, 0.61f));
            GameObject seat = Group(root, "Conducteur", new Vector3(0f, ForkliftView.PlatformHeight, -0.04f));

            var engine = Group(root, "Moteur").AddComponent<AudioSource>();
            engine.clip = ArtLibrary.Sound("BoucleClimatiseur"); // un moteur électrique, plus aigu que l'original
            engine.loop = true;
            engine.playOnAwake = false;
            engine.spatialBlend = 1f;
            engine.dopplerLevel = 0f;
            engine.rolloffMode = AudioRolloffMode.Linear;
            engine.minDistance = 5f;
            engine.maxDistance = 18f;

            const float line = 0.03f;
            GameObject marker = Part(root, "Cadre", Blocks("Chariot_Cadre", 0f,
                new Block(new Vector3(1f, 0.004f, 1f), Vector3.zero),
                new Block(new Vector3(1f, 0.006f, line), new Vector3(0f, 0.002f, 0.5f)), new Block(new Vector3(1f, 0.006f, line), new Vector3(0f, 0.002f, -0.5f)),
                new Block(new Vector3(line, 0.006f, 1f), new Vector3(0.5f, 0.002f, 0f)), new Block(new Vector3(line, 0.006f, 1f), new Vector3(-0.5f, 0.002f, 0f))), Vector3.zero, _black);
            Renderer frame = marker.GetComponent<Renderer>();
            frame.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            frame.enabled = false;

            return root.AddComponent<ForkliftView>().Set("displayName", "le chariot élévateur").Set("seat", seat.transform).Set("isOpen", true).Set("cameraDistance", 3.9f)
                .Set("wheels", body.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).Cast<Object>().ToArray()).Set("carriage", forks).Set("load", load.transform).Set("engine", engine).Set("marker", frame)
                .Set("free", _art.Transparent("Pose_Libre", new Color(0.36f, 0.94f, 0.62f, 0.34f), 0f, false)).Set("blocked", _art.Transparent("Pose_Bloquee", new Color(1f, 0.36f, 0.28f, 0.34f), 0f, false));
        }

        private Transform Model(string id, GameObject parent)
        {
            Transform model = _products.Place(id, parent).transform;
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Object.DestroyImmediate(model.GetComponent<ProductModel>()); // ses roues ne sont pas des ventilateurs
            return model;
        }
    }
}
