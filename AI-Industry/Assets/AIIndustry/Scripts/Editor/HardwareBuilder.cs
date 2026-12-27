using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit l'établi. Repère d'une machine : X de l'arrière vers la façade, Y vers le haut, côté ouvert vers -Z ;
    /// origine en bas à l'arrière. Sur l'établi elle est couchée, côté ouvert vers le plafond.
    /// </summary>
    internal sealed class HardwareBuilder : SceneBuilder
    {
        private const float CaseBack = 0.1f, BenchTop = 0.8f;

        /// <summary>Pièce qui porte chaque catégorie. Dans l'ordre : une pièce qui en porte d'autres vient avant elles.</summary>
        private static readonly (ComponentCategory Part, ComponentCategory? Support)[] Mounts =
        {
            (ComponentCategory.Case, null),
            (ComponentCategory.PowerSupply, ComponentCategory.Case),
            (ComponentCategory.Motherboard, ComponentCategory.Case),
            (ComponentCategory.Processor, ComponentCategory.Motherboard),
            (ComponentCategory.Cooler, ComponentCategory.Motherboard),
            (ComponentCategory.Memory, ComponentCategory.Motherboard),
            (ComponentCategory.Storage, ComponentCategory.Motherboard),
            (ComponentCategory.GraphicsCard, ComponentCategory.Motherboard)
        };

        private readonly ProductBuilder _products;
        private readonly ProductModelLibrary _models;
        private readonly Material _steel, _orange;

        public HardwareBuilder(ArtLibrary art, ProductBuilder products, ProductModelLibrary models) : base(art)
        {
            _products = products;
            _models = models;
            _steel = products.Material("Acier");
            _orange = products.Material("Corail");
        }

        public void BuildWorkbench(GameObject bench)
        {
            const float width = 1.2f, depth = 0.52f;
            Box(bench, "Plateau", new Vector3(width, 0.036f, depth), new Vector3(0f, BenchTop - 0.018f, 0f), _darkWood, 0.005f, true);
            var legs = new List<Block>
            {
                new Block(new Vector3(width - 0.1f, 0.03f, 0.03f), new Vector3(0f, 0.2f, depth / 2f - 0.05f)),
                new Block(new Vector3(width - 0.1f, 0.05f, 0.02f), new Vector3(0f, 0.74f, -depth / 2f + 0.04f))
            };
            foreach (float x in new[] { -width / 2f + 0.05f, width / 2f - 0.05f })
                foreach (float z in new[] { -depth / 2f + 0.05f, depth / 2f - 0.05f })
                    legs.Add(new Block(new Vector3(0.045f, BenchTop - 0.036f, 0.045f), new Vector3(x, (BenchTop - 0.036f) / 2f, z)));
            Collider(Part(bench, "Pietement", Blocks("Etabli_Pietement", 0.004f, legs.ToArray()), Vector3.zero, _metal), new Vector3(width - 0.04f, 0.76f, depth - 0.04f), new Vector3(0f, 0.38f, 0f));
            GameObject mat = Box(bench, "Tapis_Travail", new Vector3(0.7f, 0.003f, 0.49f), new Vector3(-0.23f, BenchTop + 0.0015f, 0f), _art.Lit("Tapis_Travail", new Color32(44, 70, 84, 255), 0.15f), 0.001f);

            GameObject driver = Group(bench, "Tournevis", new Vector3(0.18f, BenchTop + 0.012f, -0.16f), 24f);
            Part(driver, "Manche", Lathe("Tournevis_Manche", 16, new Vector2(0f, 0.09f), new Vector2(0.008f, 0.09f), new Vector2(0.012f, 0.07f), new Vector2(0.01f, 0.02f), new Vector2(0.012f, 0f), new Vector2(0f, 0f)), Vector3.zero, _orange).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(driver, "Tige", Cable("Tournevis_Tige", 0.0028f, new Vector3(0f, 0f, 0.09f), new Vector3(0f, 0f, 0.19f)), Vector3.zero, _steel);

            Renderer screen = BuildMonitor(bench, out Material off, out Light glow);

            // Machine couchée : son dos repose sur le tapis.
            GameObject machine = Group(bench, "Machine", new Vector3(-0.55f, BenchTop + 0.004f + CaseBack, -0.225f));
            machine.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject screw = BuildScrew(machine);
            var slots = new Dictionary<ComponentCategory, PartSlot>();
            foreach ((ComponentCategory part, ComponentCategory? support) in Mounts)
            {
                PartSlot slot = Group(machine, "Place_" + part).AddComponent<PartSlot>().Set("models", _models).Set("category", part).Set("screw", screw);
                if (support != null) slot.Set("support", slots[support.Value]);
                slots.Add(part, slot);
            }

            PowerCable[] cables =
            {
                PowerCable(machine, "Cable_Carte_Mere", 12, Vector3.up, new Vector3(0.012f, 0.054f, 0.014f)),
                PowerCable(machine, "Cable_Processeur", 4, Vector3.right, new Vector3(0.02f, 0.011f, 0.014f)),
                PowerCable(machine, "Cable_Carte_Graphique", 8, Vector3.right, new Vector3(0.038f, 0.011f, 0.014f))
            };

            WorkbenchView view = bench.AddComponent<WorkbenchView>().Set("displayName", "l'établi")
                .Set("highlightRenderers", new Object[] { mat.GetComponent<Renderer>() })
                .Set("slots", slots.Values.ToArray()).Set("cables", cables).Set("assemblyCamera", BuildCamera(bench))
                .Set("screen", screen).Set("screenOff", off).Set("screenGlow", glow)
                .Set("fan", Loop(machine, "Souffle", "BoucleVentilateur", 0.3f, 2.5f, 0.5f, 0.6f, 9f))
                .Set("screenOn", _art.Emissive("Ecran_Allume", Color.white, 1.15f, "Ecran"));
            SetSleeves(view, ("", "Noir"), ("cables-blancs", "Blanc"), ("cables-corail", "Corail"), ("cables-bleus", "Bleu"), ("cables-or", "Or"));
        }

        private Renderer BuildMonitor(GameObject bench, out Material off, out Light glow)
        {
            GameObject monitor = Group(bench, "Ecran_Controle", new Vector3(0.4f, BenchTop, 0.1f), 24f);
            Part(monitor, "Coque", Blocks("Controle_Coque", 0.005f,
                new Block(new Vector3(0.2f, 0.01f, 0.13f), new Vector3(0f, 0.005f, 0.02f)),
                new Block(new Vector3(0.04f, 0.12f, 0.02f), new Vector3(0f, 0.06f, 0.04f)),
                new Block(new Vector3(0.36f, 0.225f, 0.024f), new Vector3(0f, 0.2f, 0.016f))), Vector3.zero, _black);
            Collider(monitor, new Vector3(0.36f, 0.31f, 0.04f), new Vector3(0f, 0.155f, 0.02f));
            off = _art.Lit("Ecran_Eteint", new Color32(12, 13, 16, 255), 0.82f);
            Renderer screen = Part(monitor, "Dalle", Picture("Controle_Dalle", 0.336f, 0.189f), new Vector3(0f, 0.202f, 0.0034f), off).GetComponent<Renderer>();
            glow = PointLight(monitor, "Lueur", new Vector3(0f, 0.2f, -0.18f), new Color(0.8f, 0.86f, 1f), 0.03f, 1f, false);
            monitor.AddComponent<ComputerScreenView>().Set("displayName", "Écran du PC");
            return screen;
        }

        /// <summary>Vis cruciforme, tête vers -Z. Copiée sur chaque trou de la carte mère.</summary>
        private GameObject BuildScrew(GameObject machine)
        {
            GameObject screw = Group(machine, "Vis_Modele");
            Part(screw, "Tete", Lathe("Vis_Tete", 18, new Vector2(0f, 0.0018f), new Vector2(0.0022f, 0.0016f), new Vector2(0.0034f, 0.0006f), new Vector2(0.0034f, 0f)), Vector3.zero, _steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Part(screw, "Croix", Blocks("Vis_Croix", 0f,
                new Block(new Vector3(0.0034f, 0.0007f, 0.0004f), new Vector3(0f, 0f, -0.0018f)), new Block(new Vector3(0.0007f, 0.0034f, 0.0004f), new Vector3(0f, 0f, -0.0018f))), Vector3.zero, _black);
            screw.SetActive(false);
            return screw;
        }

        private PowerCable PowerCable(GameObject machine, string name, int strands, Vector3 spread, Vector3 plug)
        {
            GameObject cable = Group(machine, name);
            cable.AddComponent<MeshFilter>();
            cable.AddComponent<MeshRenderer>().sharedMaterials = new[] { _products.Material("Noir"), _products.Material("Puce") };
            cable.SetActive(false);
            return cable.AddComponent<PowerCable>().Set("strands", strands).Set("strandRadius", 0.002f).Set("spread", spread).Set("plugSize", plug);
        }

        private static AssemblyCamera BuildCamera(GameObject bench)
        {
            // La machine est décalée en haut à gauche : l'interface occupe la droite et le bas de l'écran.
            GameObject viewPoint = Group(bench, "Vue_Montage", new Vector3(-0.17f, 2.02f, -0.3f));
            viewPoint.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.17f, 0.9f, -0.085f) - viewPoint.transform.localPosition, Vector3.up);
            GameObject holder = Group(bench, "Camera_Montage");
            var camera = holder.AddComponent<Camera>();
            camera.nearClipPlane = 0.04f;
            camera.farClipPlane = 60f;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // Lampe d'atelier, allumée pendant le montage seulement.
            GameObject lampHolder = Group(holder, "Lampe");
            lampHolder.transform.localPosition = new Vector3(-0.35f, 0.25f, 0.05f);
            lampHolder.transform.localRotation = Quaternion.LookRotation(new Vector3(0.2f, -0.08f, 1f));
            var lamp = lampHolder.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 80f;
            lamp.innerSpotAngle = 30f;
            lamp.range = 3f;
            lamp.color = new Color(1f, 0.97f, 0.92f);
            lamp.intensity = 1.35f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowNearPlane = 0.1f;
            holder.SetActive(false);
            return holder.AddComponent<AssemblyCamera>().Set("viewPoint", viewPoint.transform).Set("lamp", lamp);
        }

        private void SetSleeves(WorkbenchView view, params (string Product, string Material)[] sleeves)
        {
            var serialized = new SerializedObject(view);
            SerializedProperty list = serialized.FindProperty("sleeves");
            list.arraySize = sleeves.Length;
            for (int i = 0; i < sleeves.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("productId").stringValue = sleeves[i].Product;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue = _products.Material(sleeves[i].Material);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
