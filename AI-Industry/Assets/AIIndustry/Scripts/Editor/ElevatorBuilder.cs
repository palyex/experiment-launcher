using System.Collections.Generic;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Ascenseur vitré : gaine, portes palières, cabine et boutons. Repère : la porte regarde -Z, l'arrière est contre le mur.
    /// </summary>
    internal sealed class ElevatorBuilder : SceneBuilder
    {
        /// <summary>Demi-largeur de la gaine, et donc du trou à laisser dans les planchers.</summary>
        public const float Half = 0.8f;

        private const float Room = 1.4f, Leaf = 0.4f, DoorHeight = 2.1f, CabinHeight = 2.3f;

        public ElevatorBuilder(ArtLibrary art) : base(art) { }

        private Material Steel => _art.Lit("Ascenseur_Inox", new Color32(186, 192, 200, 255), 0.62f, 0.85f);
        private Material Glass => _art.Transparent("Garde_Corps_Verre", new Color(0.62f, 0.82f, 1f, 0.14f), 0.95f, true);
        private Material Lit => _art.Emissive("Ascenseur_Voyant", new Color32(255, 170, 70, 255), 3f);
        private Material Unlit => _art.Lit("Voyant_Eteint", new Color32(40, 45, 54, 255), 0.4f);

        /// <param name="ceiling">Hauteur du plafond du local.</param>
        /// <param name="floors">Hauteur du sol de chaque palier, du bas vers le haut.</param>
        public ElevatorView Build(GameObject parent, Vector3 position, float yaw, float ceiling, params float[] floors)
        {
            GameObject root = Group(parent, "Ascenseur", position, yaw);
            var elevator = root.AddComponent<ElevatorView>();
            BuildShaft(Group(root, "Gaine"), ceiling, floors);
            var landingDoors = new List<Object>();
            var lamps = new List<Object>();
            for (int i = 0; i < floors.Length; i++) BuildLanding(Group(root, "Palier_" + i, new Vector3(0f, floors[i], 0f)), elevator, i, floors.Length, landingDoors, lamps);
            GameObject cabin = Group(root, "Cabine", new Vector3(0f, floors[0], 0f));
            Object[] cabinDoors = BuildCabin(cabin, elevator, floors.Length, lamps);
            LoopFader motor = Loop(cabin, "Moteur", "BoucleVentilateur", 0.22f, 0.5f, 0.6f, 0.8f, 9f);
            return elevator.Set("floors", floors).Set("cabin", cabin.transform).Set("cabinDoors", cabinDoors).Set("landingDoors", landingDoors.ToArray()).Set("lamps", lamps.ToArray())
                .Set("lampOn", Lit).Set("lampOff", Unlit).Set("slide", Leaf - 0.02f).Set("room", new Vector3(Room, CabinHeight, Room)).Set("motor", motor);
        }

        /// <summary>Montants, traverses et verre sur les côtés. La façade est fermée palier par palier.</summary>
        private void BuildShaft(GameObject shaft, float ceiling, float[] floors)
        {
            var steel = new List<Block>();
            var glass = new List<Block>();
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -Half + 0.03f, Half - 0.03f }) steel.Add(new Block(new Vector3(0.06f, ceiling, 0.06f), new Vector3(side * (Half - 0.03f), ceiling / 2f, z)));
                steel.Add(new Block(new Vector3(0.02f, ceiling, 0.05f), new Vector3(side * (Half - 0.055f), ceiling / 2f, 0f))); // rail de guidage
                foreach (float y in floors.SelectMany(floor => new[] { floor - 0.1f, floor + 2.4f })) if (y > 0f) steel.Add(new Block(new Vector3(0.05f, 0.08f, Half * 2f), new Vector3(side * (Half - 0.025f), y, 0f)));
                glass.Add(new Block(new Vector3(0.012f, ceiling, Half * 2f - 0.12f), new Vector3(side * (Half - 0.02f), ceiling / 2f, 0f)));
                Collider(shaft, new Vector3(0.05f, ceiling, Half * 2f), new Vector3(side * (Half - 0.025f), ceiling / 2f, 0f));
            }
            Part(shaft, "Montants", Blocks("Ascenseur_Montants", 0.004f, steel.ToArray()), Vector3.zero, Steel);
            Part(shaft, "Verre", Blocks("Ascenseur_Verre", 0f, glass.ToArray()), Vector3.zero, Glass).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < floors.Length; i++)
            {
                float from = floors[i] + DoorHeight, to = i + 1 < floors.Length ? floors[i + 1] - 0.0f : ceiling;
                Box(shaft, "Fronton_" + i, new Vector3(Half * 2f, to - from, 0.05f), new Vector3(0f, (from + to) / 2f, -Half + 0.025f), Steel, 0.003f, true);
            }
        }

        private void BuildLanding(GameObject landing, ElevatorView elevator, int floor, int count, List<Object> doors, List<Object> lamps)
        {
            float jamb = Half - Leaf;
            foreach (float side in new[] { -1f, 1f }) Box(landing, side < 0f ? "Montant_Gauche" : "Montant_Droit", new Vector3(jamb, DoorHeight, 0.05f), new Vector3(side * (Leaf + jamb / 2f), DoorHeight / 2f, -Half + 0.025f), Steel, 0.003f, true);
            Box(landing, "Seuil", new Vector3(Leaf * 2f, 0.03f, 0.12f), new Vector3(0f, -0.012f, -Half + 0.05f), Steel, 0.002f, true);
            foreach (float side in new[] { -1f, 1f }) doors.Add(Door(landing, side, -Half + 0.066f));
            // Rangée de voyants au-dessus de la porte
            for (int i = 0; i < count; i++) lamps.Add(Lamp(landing, "Voyant_" + i, new Vector3((i - (count - 1) / 2f) * 0.16f, DoorHeight + 0.14f, -Half - 0.004f), i));
            Button(landing, elevator, floor, true, new Vector3(Leaf + jamb / 2f, 1.08f, -Half), 0f);
        }

        private Transform Door(GameObject parent, float side, float z)
        {
            GameObject leaf = Group(parent, side < 0f ? "Battant_Gauche" : "Battant_Droit", new Vector3(side * Leaf / 2f, 0f, z));
            Part(leaf, "Cadre", Blocks("Ascenseur_Battant", 0.002f,
                new Block(new Vector3(Leaf, 0.3f, 0.024f), new Vector3(0f, 0.15f, 0f)), new Block(new Vector3(Leaf, 0.08f, 0.024f), new Vector3(0f, DoorHeight - 0.04f, 0f)),
                new Block(new Vector3(0.05f, DoorHeight, 0.024f), new Vector3(-Leaf / 2f + 0.025f, DoorHeight / 2f, 0f)), new Block(new Vector3(0.05f, DoorHeight, 0.024f), new Vector3(Leaf / 2f - 0.025f, DoorHeight / 2f, 0f))), Vector3.zero, Steel);
            Part(leaf, "Vitre", Blocks("Ascenseur_Battant_Vitre", 0f, new Block(new Vector3(Leaf - 0.08f, DoorHeight - 0.36f, 0.008f), new Vector3(0f, DoorHeight / 2f + 0.11f, 0f))), Vector3.zero, Glass).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Collider(leaf, new Vector3(Leaf, DoorHeight, 0.03f), new Vector3(0f, DoorHeight / 2f, 0f));
            return leaf.transform;
        }

        private Object[] BuildCabin(GameObject cabin, ElevatorView elevator, int count, List<Object> lamps)
        {
            const float half = Room / 2f;
            Surface(Box(cabin, "Plancher", new Vector3(Room, 0.1f, Room), new Vector3(0f, -0.046f, 0f), _art.Lit("Ascenseur_Sol", new Color32(46, 50, 58, 255), 0.55f), 0.003f, true), SoundId.PasDur);
            Box(cabin, "Toit", new Vector3(Room, 0.08f, Room), new Vector3(0f, CabinHeight + 0.04f, 0f), Steel, 0.004f, true);
            Box(cabin, "Dalle_Lumineuse", new Vector3(Room - 0.3f, 0.01f, Room - 0.3f), new Vector3(0f, CabinHeight - 0.006f, 0f), _art.Emissive("Tube_Allume", new Color32(244, 249, 255, 255), 2.6f), 0f);
            Box(cabin, "Fond", new Vector3(Room, CabinHeight, 0.03f), new Vector3(0f, CabinHeight / 2f, half - 0.015f), _art.Lit("Ascenseur_Bois", new Color32(150, 104, 72, 255), 0.4f, texture: "Bois", tiling: 0.8f), 0.003f, true);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(cabin, side < 0f ? "Soubassement_Gauche" : "Soubassement_Droit", new Vector3(0.025f, 0.9f, Room - 0.03f), new Vector3(side * (half - 0.0125f), 0.45f, -0.015f), Steel, 0.003f);
                Box(cabin, side < 0f ? "Vitre_Gauche" : "Vitre_Droite", new Vector3(0.012f, CabinHeight - 0.9f, Room - 0.03f), new Vector3(side * (half - 0.0125f), (CabinHeight + 0.9f) / 2f, -0.015f), Glass, 0f).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Collider(cabin, new Vector3(0.03f, CabinHeight, Room), new Vector3(side * (half - 0.015f), CabinHeight / 2f, 0f));
                CablePart(cabin, "Ascenseur_Main_Courante_" + (side < 0f ? "G" : "D"), 0.016f, Steel, new Vector3(side * (half - 0.07f), 0.98f, -half + 0.25f), new Vector3(side * (half - 0.07f), 0.98f, 0f), new Vector3(side * (half - 0.07f), 0.98f, half - 0.12f));
            }
            Object[] doors = new[] { -1f, 1f }.Select(side => (Object)Door(cabin, side, -half + 0.014f)).ToArray();
            Box(cabin, "Linteau", new Vector3(Room, CabinHeight - DoorHeight, 0.024f), new Vector3(0f, (CabinHeight + DoorHeight) / 2f, -half + 0.014f), Steel, 0.002f);
            foreach (float side in new[] { -1f, 1f }) Box(cabin, side < 0f ? "Retour_Gauche" : "Retour_Droit", new Vector3(half - Leaf, DoorHeight, 0.02f), new Vector3(side * (half + Leaf) / 2f, DoorHeight / 2f, -half + 0.042f), Steel, 0.002f, true);
            // Tableau de commande à droite de la porte, tourné vers l'intérieur
            GameObject board = Group(cabin, "Commandes", new Vector3((half + Leaf) / 2f, 1.2f, -half + 0.052f), 180f);
            Box(board, "Plaque", new Vector3(0.2f, 0.62f, 0.012f), new Vector3(0f, 0f, -0.006f), _black, 0.004f);
            for (int i = 0; i < count; i++)
            {
                Button(board, elevator, i, false, new Vector3(0f, (i - (count - 1) / 2f) * 0.16f - 0.04f, -0.012f), 0f);
                lamps.Add(Lamp(board, "Voyant_" + i, new Vector3((i - (count - 1) / 2f) * 0.055f, 0.26f, -0.014f), i, 0.34f));
            }
            PointLight(cabin, "Lumiere", new Vector3(0f, CabinHeight - 0.35f, 0f), new Color(1f, 0.95f, 0.88f), 1.4f, 3f, false);
            return doors;
        }

        private Object Lamp(GameObject parent, string name, Vector3 position, int digit, float scale = 1f)
        {
            GameObject lamp = Part(parent, name, Number(digit), position, Unlit);
            lamp.transform.localScale = new Vector3(scale, scale, 1f);
            return lamp.GetComponent<Renderer>();
        }

        /// <summary>Bouton rond : appel sur un palier, numéro d'étage dans la cabine.</summary>
        private void Button(GameObject parent, ElevatorView elevator, int floor, bool isCall, Vector3 position, float yaw)
        {
            GameObject button = Group(parent, isCall ? "Appel" : "Etage_" + floor, position, yaw);
            if (isCall) Box(button, "Plaque", new Vector3(0.1f, 0.2f, 0.012f), new Vector3(0f, 0f, -0.006f), _black, 0.004f);
            GameObject travel = Group(button, "Course");
            GameObject cap = Part(travel, "Bouton", Lathe("Ascenseur_Bouton", 28, new Vector2(0f, 0.012f), new Vector2(0.026f, 0.011f), new Vector2(0.03f, 0.007f), new Vector2(0.03f, 0f)), new Vector3(0f, 0f, -0.01f), Steel);
            cap.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Mesh sign = isCall ? Blocks("Ascenseur_Appel", 0f, new Block(new Vector3(0.022f, 0.004f, 0.001f), Vector3.zero), new Block(new Vector3(0.004f, 0.022f, 0.001f), Vector3.zero)) : Number(floor);
            GameObject mark = Part(travel, "Signe", sign, new Vector3(0f, 0f, -0.0226f), Lit);
            if (!isCall) mark.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            Collider(button, new Vector3(0.11f, isCall ? 0.2f : 0.13f, 0.05f), new Vector3(0f, 0f, -0.012f));
            var control = button.AddComponent<ElevatorButton>();
            control.Set("displayName", isCall ? "Ascenseur" : floor == 0 ? "Rez-de-chaussée" : floor == 1 ? "Premier étage" : "Second étage").Set("elevator", elevator).Set("floor", floor).Set("isCall", isCall).Set("cap", travel.transform);
            control.Set("highlightRenderers", new Object[] { cap.GetComponent<Renderer>() });
        }

        /// <summary>Chiffre 0, 1 ou 2 en segments, haut de 9 cm.</summary>
        private static Mesh Number(int value)
        {
            const float w = 0.045f, h = 0.09f, t = 0.011f, d = 0.002f;
            var flat = new Vector3(w, t, d);
            var tall = new Vector3(t, h / 2f, d);
            Block Row(float y) => new Block(flat, new Vector3(0f, y, 0f));
            Block Column(float x, float y) => new Block(tall, new Vector3(x * (w - t) / 2f, y * h / 4f, 0f));
            Block[] blocks = value == 0 ? new[] { Row(h / 2f), Row(-h / 2f), Column(-1f, 1f), Column(-1f, -1f), Column(1f, 1f), Column(1f, -1f) }
                : value == 1 ? new[] { Column(0f, 1f), Column(0f, -1f) }
                : new[] { Row(h / 2f), Row(0f), Row(-h / 2f), Column(1f, 1f), Column(-1f, -1f) };
            return Blocks("Ascenseur_Chiffre_" + value, 0f, blocks);
        }
    }
}
