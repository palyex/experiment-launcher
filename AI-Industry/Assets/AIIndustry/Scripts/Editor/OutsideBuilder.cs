using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Construit l'extérieur. Chaque local a son terrain (murs, parking, livraisons), qui fait partie de son espace ;
    /// la route et les autres terrains forment le quartier, commun à tous. Une route est-ouest passe devant
    /// les terrains : trois au nord, trois au sud, qui se font face.
    /// </summary>
    internal sealed class OutsideBuilder : SceneBuilder
    {
        private const float Ground = -0.06f, PlotWidth = 14f, PlotFront = -8.6f, RoadNear = -10.4f, RoadFar = -16.4f, RoadCenter = -13.4f;
        private const float Limit = 23f;

        private readonly Material _asphalt, _grass, _concrete, _facade, _trim, _roof, _hedge, _paint, _orange, _glass, _leaves, _bark;

        private readonly HardwareBuilder _hardware;

        public OutsideBuilder(ArtLibrary art, HardwareBuilder hardware) : base(art)
        {
            _hardware = hardware;
            _asphalt = art.Lit("Bitume", new Color32(104, 106, 110, 255), 0.12f, texture: "Bitume", tiling: 0.5f);
            _grass = art.Lit("Herbe", new Color32(120, 146, 82, 255), 0.03f, texture: "Herbe", tiling: 0.35f);
            _concrete = art.Lit("Beton", new Color32(196, 192, 184, 255), 0.1f, texture: "Beton", tiling: 0.4f);
            _facade = art.Lit("Facade", new Color32(222, 212, 194, 255), 0.06f, normalMap: "Enduit_Normales", normalScale: 0.5f, tiling: 0.8f);
            _trim = art.Lit("Facade_Bandeau", new Color32(62, 72, 80, 255), 0.35f);
            _roof = art.Lit("Toiture", new Color32(92, 92, 96, 255), 0.1f);
            _hedge = art.Lit("Haie", new Color32(70, 98, 58, 255), 0.03f, texture: "Herbe", tiling: 1.6f);
            _paint = art.Lit("Peinture_Sol", new Color32(232, 230, 222, 255), 0.15f);
            _orange = art.Lit("Peinture_Sol_Orange", new Color32(232, 148, 56, 255), 0.15f);
            _glass = art.Lit("Vitrage_Exterieur", new Color32(58, 72, 84, 255), 0.85f);
            _leaves = art.Lit("Feuillage", new Color32(98, 128, 70, 255), 0.03f);
            _bark = art.Lit("Ecorce", new Color32(104, 82, 64, 255), 0.05f);
        }

        // ---------- Terrain d'un local ----------

        /// <summary>
        /// Coque du bâtiment et parking, toujours visibles. Selon que le joueur y habite ou non s'ajoutent
        /// les livraisons et les camionnettes, ou des ouvertures fermées et une pancarte.
        /// </summary>
        public void BuildPlot(GameObject space, GameObject occupied, GameObject vacant, BuildingPlan plan)
        {
            var toFront = new Vector3(0f, 0f, -BuildingPlan.FrontWall - plan.HalfZ);
            BuildShell(Group(space, "Batiment", toFront), plan);
            BuildYard(Group(space, "Parking", toFront), plan);
            BuildClosedOpenings(Group(vacant, "Ouvertures", toFront), plan);

            GameObject services = Group(occupied, "Services", toFront);
            BuildDeliveryZone(Group(services, "Livraisons", new Vector3(1.05f + plan.Shift, Ground + 0.005f, -3.9f)));
            BuildTrash(Group(services, "Bac_A_Cartons", new Vector3(0.62f + plan.Shift, Ground + 0.005f, -2.52f)));
            BuildVan<DeliveryVan>(Group(services, "Camionnette"), "Camionnette de livraison", "Camionnette", new Color32(236, 234, 228, 255), new Color32(232, 148, 56, 255), 1.2f + plan.Shift);
            BuildVan<ElectricianVan>(Group(services, "Camionnette_Electricien"), "Camionnette de l'électricien", "Electricien", new Color32(38, 74, 128, 255), new Color32(250, 214, 74, 255), 6.6f + plan.Shift);
        }

        private Material FacadeOf(BuildingPlan plan)
        {
            switch (plan.Style)
            {
                case FacadeStyle.Brick: return _art.Lit("Facade_Brique", new Color32(172, 104, 80, 255), 0.06f, normalMap: "Enduit_Normales", normalScale: 0.9f, tiling: 1.2f);
                case FacadeStyle.Steel: return _art.Lit("Facade_Bardage", new Color32(108, 128, 142, 255), 0.4f, 0.35f);
                case FacadeStyle.Glass: return _art.Lit("Facade_Sombre", new Color32(44, 50, 60, 255), 0.45f, 0.3f);
                default: return _facade;
            }
        }

        private void BuildShell(GameObject house, BuildingPlan plan)
        {
            const float skin = 0.05f, bottom = Ground - 0.04f, front = BuildingPlan.FrontWall - BuildingPlan.Wall;
            float halfX = plan.HalfX + BuildingPlan.Wall, back = BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall, top = plan.Height + 0.28f;
            float depth = back - front, middle = (back + front) / 2f, height = top - bottom, midY = (top + bottom) / 2f;
            Material facade = FacadeOf(plan);
            foreach (float side in new[] { 1f, -1f })
                Box(house, side > 0f ? "Facade_Est" : "Facade_Ouest", new Vector3(skin, height, depth + skin * 2f), new Vector3(side * (halfX + skin / 2f), midY, middle), facade, 0f, true);
            PiercedWall(house, "Facade_Nord", back + skin / 2f, skin, halfX, bottom, top, facade, plan.Back);
            PiercedWall(house, "Facade_Sud", front - skin / 2f, skin, halfX, bottom, top, facade, plan.Front);
            Box(house, "Toit", new Vector3(halfX * 2f + 0.58f, 0.16f, depth + 0.58f), new Vector3(0f, top + 0.08f, middle), _roof, 0.01f, true);
            Box(house, "Bandeau", new Vector3(halfX * 2f + 0.64f, 0.1f, depth + 0.64f), new Vector3(0f, top + 0.03f, middle), _trim, 0.008f);

            if (plan.Style == FacadeStyle.Steel || plan.Style == FacadeStyle.Glass)
            {
                // Nervures du bardage, sur les côtés et au-dessus des ouvertures
                var ribs = new List<Block>();
                float pitch = plan.Style == FacadeStyle.Steel ? 0.3f : 1.2f, relief = plan.Style == FacadeStyle.Steel ? 0.05f : 0.02f;
                for (float z = front + pitch / 2f; z < back; z += pitch)
                    foreach (float side in new[] { 1f, -1f }) ribs.Add(new Block(new Vector3(relief, height, relief), new Vector3(side * (halfX + skin + relief / 2f), midY, z)));
                for (float x = -halfX + pitch / 2f; x < halfX; x += pitch)
                {
                    float from = bottom;
                    foreach (Opening opening in plan.Front) if (x > opening.Left - 0.12f && x < opening.Right + 0.12f) from = Mathf.Max(from, opening.Top + 0.12f);
                    if (top - from > 0.1f) ribs.Add(new Block(new Vector3(relief, top - from, relief), new Vector3(x, (top + from) / 2f, front - skin - relief / 2f)));
                }
                Part(house, "Nervures", Blocks(plan.FileName + "_Nervures", 0f, ribs.ToArray()), Vector3.zero, facade);
                for (int i = 0; i < 3; i++)
                {
                    GameObject unit = Group(house, "Groupe_Froid_" + (i + 1), new Vector3((i - 1) * halfX * 0.55f, top + 0.16f, middle + 0.6f));
                    Box(unit, "Bloc", new Vector3(1.3f, 0.75f, 0.9f), new Vector3(0f, 0.42f, 0f), _white, 0.02f);
                    Part(unit, "Grille", Lathe("Groupe_Froid_Grille", 40, new Vector2(0f, 0.012f), new Vector2(0.34f, 0.012f), new Vector2(0.36f, 0f)), new Vector3(0f, 0.795f, 0f), _black);
                }
            }

            float door = plan.Door.Center, outside = front - skin;
            Part(house, "Tour_Porte", Blocks("Maison_Tour_Porte", 0.004f,
                new Block(new Vector3(0.09f, 2.16f, 0.03f), new Vector3(-0.475f, 1.05f, 0f)), new Block(new Vector3(0.09f, 2.16f, 0.03f), new Vector3(0.475f, 1.05f, 0f)),
                new Block(new Vector3(1.04f, 0.09f, 0.03f), new Vector3(0f, 2.105f, 0f))), new Vector3(door, 0f, outside - 0.01f), _trim);
            Box(house, "Auvent", new Vector3(1.5f, 0.06f, 0.7f), new Vector3(door, 2.3f, outside - 0.33f), _trim, 0.006f);
            Surface(Box(house, "Seuil", new Vector3(1.2f, 0.06f, 0.5f), new Vector3(door, -0.03f, front - 0.06f), _concrete, 0.004f, true), SoundId.PasDur);
            Box(house, "Applique", new Vector3(0.09f, 0.18f, 0.08f), new Vector3(door + 0.72f, 1.95f, outside - 0.04f), _black, 0.01f);
            if (!(plan.Gate is Opening gate)) return;
            Part(house, "Tour_Portail", Blocks(plan.FileName + "_Tour_Portail", 0.004f,
                new Block(new Vector3(0.1f, gate.Top + 0.1f, 0.03f), new Vector3(gate.Left - 0.05f, gate.Top / 2f, 0f)), new Block(new Vector3(0.1f, gate.Top + 0.1f, 0.03f), new Vector3(gate.Right + 0.05f, gate.Top / 2f, 0f)),
                new Block(new Vector3(gate.Width + 0.2f, 0.12f, 0.03f), new Vector3(gate.Center, gate.Top + 0.06f, 0f))), new Vector3(0f, 0f, outside - 0.01f), _trim);
            Surface(Box(house, "Seuil_Portail", new Vector3(gate.Width, 0.05f, 0.34f), new Vector3(gate.Center, -0.026f, front + 0.06f), _concrete, 0f, true), SoundId.PasDur);
        }

        private void BuildYard(GameObject yard, BuildingPlan plan)
        {
            const float front = BuildingPlan.FrontWall - BuildingPlan.Wall, depth = front - PlotFront;
            float left = Mathf.Min(plan.Shift - 2f, plan.Gate is Opening gate ? gate.Left - 0.4f : 10f, plan.FrontWindows.Length > 0 ? -2f : 10f), right = Mathf.Min(6.55f, plan.Shift + 5.2f), width = right - left;
            Surface(Box(yard, "Sol", new Vector3(width, 0.1f, depth), new Vector3((left + right) / 2f, Ground - 0.045f, PlotFront + depth / 2f), _concrete, 0f, true), SoundId.PasDur);
            var joints = new List<Block>();
            for (int i = 1; i < 4; i++) joints.Add(new Block(new Vector3(width, 0.002f, 0.015f), new Vector3((left + right) / 2f, Ground + 0.0055f, front - i * depth / 4f)));
            Part(yard, "Joints", Blocks(plan.FileName + "_Parking_Joints", 0f, joints.ToArray()), Vector3.zero, _roof);
            // Place de stationnement libre, là où elle ne gêne pas les livraisons
            float place = plan.Shift + 3.9f;
            if (place + 1.2f < right)
                Part(yard, "Place", Blocks("Parking_Place", 0f,
                    new Block(new Vector3(0.1f, 0.004f, 4.6f), new Vector3(-1.3f, 0f, 0f)), new Block(new Vector3(0.1f, 0.004f, 4.6f), new Vector3(1.15f, 0f, 0f))), new Vector3(place, Ground + 0.007f, -6.1f), _paint);
        }

        /// <summary>Local inoccupé : porte close, rideau baissé et vitres sombres.</summary>
        private void BuildClosedOpenings(GameObject parent, BuildingPlan plan)
        {
            const float z = BuildingPlan.FrontWall - BuildingPlan.Wall / 2f;
            GameObject door = Box(parent, "Porte", new Vector3(plan.Door.Width, plan.Door.Top, 0.06f), new Vector3(plan.Door.Center, plan.Door.Top / 2f, z), _wood, 0.004f, true);
            string where = plan.Premises == Core.Premises.Bedroom ? "Votre ancienne chambre. Vous n'y habitez plus." : "Ce local s'achète dans l'application Immobilier, sur votre ordinateur ou votre tablette.";
            door.AddComponent<InfoInteractable>().Set("displayName", plan.Name).Set("actionText", "Regarder").Set("message", where);
            Part(door, "Poignee", Lathe("Poignee_Rosace", 24, new Vector2(0f, 0.014f), new Vector2(0.024f, 0.014f), new Vector2(0.026f, 0.01f), new Vector2(0.026f, 0f)), new Vector3(0.33f, 0f, -0.03f), _metal).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (plan.Gate is Opening gate)
            {
                var slats = new List<Block>();
                for (float y = 0.0575f; y < gate.Top; y += 0.115f) slats.Add(new Block(new Vector3(gate.Width, 0.1f, 0.02f), new Vector3(0f, y, 0f)));
                slats.Add(new Block(new Vector3(gate.Width, gate.Top, 0.008f), new Vector3(0f, gate.Top / 2f, 0.008f)));
                GameObject curtain = Part(parent, "Portail", Blocks(plan.FileName + "_Portail_Ferme", 0.003f, slats.ToArray()), new Vector3(gate.Center, 0f, z), _art.Lit("Portail_Acier", new Color32(196, 200, 204, 255), 0.45f, 0.5f));
                Collider(curtain, new Vector3(gate.Width, gate.Top, 0.05f), new Vector3(0f, gate.Top / 2f, 0f));
                curtain.AddComponent<InfoInteractable>().Set("displayName", plan.Name).Set("actionText", "Regarder").Set("message", where);
            }
            int index = 1;
            foreach (Opening window in plan.FrontWindows) Pane(parent, index++, window, z);
            foreach (Opening window in plan.Back) Pane(parent, index++, window, BuildingPlan.FrontWall + plan.HalfZ * 2f + BuildingPlan.Wall / 2f);
        }

        private void Pane(GameObject parent, int index, Opening window, float z) =>
            Box(parent, "Vitre_" + index, new Vector3(window.Width, window.Top - window.Bottom, 0.04f), new Vector3(window.Center, (window.Top + window.Bottom) / 2f, z), _glass, 0f, true);

        private void BuildDeliveryZone(GameObject zone)
        {
            const float width = 2.4f, depth = 1.8f, line = 0.07f;
            Part(zone, "Marquage", Blocks("Livraisons_Marquage", 0f,
                new Block(new Vector3(width, 0.004f, line), new Vector3(0f, 0.002f, depth / 2f)), new Block(new Vector3(width, 0.004f, line), new Vector3(0f, 0.002f, -depth / 2f)),
                new Block(new Vector3(line, 0.004f, depth), new Vector3(width / 2f, 0.002f, 0f)), new Block(new Vector3(line, 0.004f, depth), new Vector3(-width / 2f, 0.002f, 0f))), Vector3.zero, _orange);

            for (int slot = 0; slot < Core.PlayerHardware.ParcelSlots; slot++)
            {
                // Rangée la plus proche de la porte d'abord ; du côté de la porte vers l'autre.
                int row = slot / 4, column = slot % 4;
                GameObject place = Group(zone, "Emplacement_" + (slot + 1), new Vector3((column - 1.5f) * 0.56f, 0f, (1 - row) * 0.52f), 180f + (slot * 5 % 7 - 3) * 3f);
                CartonView box = _hardware.PlaceCarton(place);
                place.AddComponent<ParcelView>().Set("displayName", "Colis").Set("slot", slot).Set("box", box).Set("body", box.gameObject.AddComponent<BoxCollider>());
            }
        }

        /// <summary>Bac de recyclage à roulettes. Son couvercle s'ouvre vers la maison.</summary>
        private void BuildTrash(GameObject trash)
        {
            const float width = 0.62f, depth = 0.52f, height = 0.86f, wall = 0.022f;
            Material body = _art.Lit("Bac_Corps", new Color32(52, 66, 74, 255), 0.42f), lidPaint = _art.Lit("Bac_Couvercle", new Color32(240, 190, 62, 255), 0.42f), dark = _art.Lit("Bac_Interieur", new Color32(18, 22, 26, 255), 0.1f);
            Part(trash, "Cuve", Blocks("Bac_Cuve", 0.012f,
                new Block(new Vector3(width, height, wall), new Vector3(0f, 0.08f + height / 2f, -depth / 2f)), new Block(new Vector3(width, height, wall), new Vector3(0f, 0.08f + height / 2f, depth / 2f)),
                new Block(new Vector3(wall, height, depth), new Vector3(-width / 2f, 0.08f + height / 2f, 0f)), new Block(new Vector3(wall, height, depth), new Vector3(width / 2f, 0.08f + height / 2f, 0f)),
                new Block(new Vector3(width, 0.03f, depth), new Vector3(0f, 0.095f, 0f)),
                new Block(new Vector3(width + 0.05f, 0.05f, 0.035f), new Vector3(0f, 0.08f + height - 0.03f, -depth / 2f - 0.012f)),
                new Block(new Vector3(0.035f, 0.05f, depth + 0.03f), new Vector3(-width / 2f - 0.012f, 0.08f + height - 0.03f, 0f)), new Block(new Vector3(0.035f, 0.05f, depth + 0.03f), new Vector3(width / 2f + 0.012f, 0.08f + height - 0.03f, 0f)),
                new Block(new Vector3(0.05f, 0.62f, 0.016f), new Vector3(-width / 2f + 0.08f, 0.46f, -depth / 2f - 0.014f)), new Block(new Vector3(0.05f, 0.62f, 0.016f), new Vector3(width / 2f - 0.08f, 0.46f, -depth / 2f - 0.014f))), Vector3.zero, body);
            Box(trash, "Fond", new Vector3(width - 0.03f, 0.01f, depth - 0.03f), new Vector3(0f, 0.36f, 0f), dark, 0f);
            GameObject hinge = Group(trash, "Charniere", new Vector3(0f, 0.08f + height + 0.012f, depth / 2f + 0.01f));
            Part(hinge, "Couvercle", Blocks("Bac_Couvercle", 0.014f,
                new Block(new Vector3(width + 0.06f, 0.03f, depth + 0.06f), new Vector3(0f, 0.012f, -depth / 2f - 0.012f)), new Block(new Vector3(width - 0.08f, 0.02f, depth - 0.1f), new Vector3(0f, 0.034f, -depth / 2f)),
                new Block(new Vector3(0.24f, 0.026f, 0.045f), new Vector3(0f, 0.012f, -depth - 0.055f))), Vector3.zero, lidPaint);
            Part(trash, "Axe", Cable("Bac_Axe", 0.012f, new Vector3(-width / 2f - 0.02f, 0.09f, depth / 2f), new Vector3(width / 2f + 0.02f, 0.09f, depth / 2f)), Vector3.zero, _metal);
            Mesh tyre = Lathe("Bac_Roue", 28, new Vector2(0f, 0.024f), new Vector2(0.06f, 0.024f), new Vector2(0.088f, 0.02f), new Vector2(0.092f, 0f), new Vector2(0.088f, -0.02f), new Vector2(0.06f, -0.024f), new Vector2(0f, -0.024f));
            foreach (float side in new[] { -1f, 1f }) Part(trash, side < 0f ? "Roue_Gauche" : "Roue_Droite", tyre, new Vector3(side * (width / 2f + 0.03f), 0.092f, depth / 2f + 0.01f), _black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Carton plié dessiné sur l'avant : on comprend ce qu'il faut y mettre.
            Material sticker = _art.Lit("Bac_Etiquette", new Color32(238, 240, 240, 255), 0.4f), print = _art.Lit("Carton", new Color32(184, 142, 98, 255), 0.08f, normalMap: "Enduit_Normales", normalScale: 0.2f, tiling: 3f);
            Box(trash, "Etiquette", new Vector3(0.26f, 0.2f, 0.004f), new Vector3(0f, 0.56f, -depth / 2f - 0.0125f), sticker, 0.001f);
            Part(trash, "Dessin", Blocks("Bac_Dessin", 0f,
                new Block(new Vector3(0.12f, 0.08f, 0.002f), new Vector3(0f, -0.018f, 0f)), new Block(new Vector3(0.055f, 0.02f, 0.002f), new Vector3(-0.045f, 0.04f, 0f)), new Block(new Vector3(0.055f, 0.02f, 0.002f), new Vector3(0.045f, 0.04f, 0f))),
                new Vector3(0f, 0.55f, -depth / 2f - 0.0155f), print);
            Collider(trash, new Vector3(width + 0.06f, 1f, depth + 0.08f), new Vector3(0f, 0.5f, 0f));
            GameObject mouth = Group(trash, "Ouverture", new Vector3(0f, 0.42f, 0f));
            trash.AddComponent<TrashView>().Set("displayName", "Bac à cartons").Set("lid", hinge.transform).Set("mouth", mouth.transform).Set("carton", _hardware.Carton);
        }

        /// <summary>Camionnette tournée vers +Z local, qui roule vers l'ouest sur la voie proche des terrains nord.</summary>
        private void BuildVan<T>(GameObject van, string label, string paintName, Color32 bodyColor, Color32 stripeColor, float stop) where T : ServiceVan
        {
            van.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            GameObject body = Group(van, "Vehicule");
            Material paint = _art.Lit(paintName, bodyColor, 0.6f), stripe = _art.Lit(paintName + "_Bande", stripeColor, 0.5f);
            Part(body, "Carrosserie", Blocks("Camionnette_Carrosserie", 0.06f,
                new Block(new Vector3(1.9f, 1.75f, 3.1f), new Vector3(0f, 1.26f, -0.75f)),
                new Block(new Vector3(1.84f, 1.5f, 1.1f), new Vector3(0f, 1.13f, 1.2f)),
                new Block(new Vector3(1.8f, 0.72f, 0.95f), new Vector3(0f, 0.74f, 1.95f))), Vector3.zero, paint);
            Part(body, "Bande", Blocks("Camionnette_Bande", 0.004f, new Block(new Vector3(1.915f, 0.22f, 2.95f), new Vector3(0f, 1.05f, -0.75f))), Vector3.zero, stripe);
            Part(body, "Vitres", Blocks("Camionnette_Vitres", 0.01f,
                new Block(new Vector3(1.6f, 0.58f, 0.03f), new Vector3(0f, 1.46f, 1.745f)), new Block(new Vector3(1.86f, 0.5f, 0.72f), new Vector3(0f, 1.48f, 1.26f))), Vector3.zero, _glass);
            Part(body, "Bas_De_Caisse", Blocks("Camionnette_Bas", 0.02f,
                new Block(new Vector3(1.86f, 0.18f, 4.6f), new Vector3(0f, 0.4f, 0f)), new Block(new Vector3(1.86f, 0.16f, 0.1f), new Vector3(0f, 0.46f, 2.44f)),
                new Block(new Vector3(0.012f, 1.5f, 0.02f), new Vector3(0f, 1.25f, -2.305f))), Vector3.zero, _black);
            Part(body, "Phares", Blocks("Camionnette_Phares", 0.01f,
                new Block(new Vector3(0.3f, 0.16f, 0.03f), new Vector3(-0.68f, 0.82f, 2.42f)), new Block(new Vector3(0.3f, 0.16f, 0.03f), new Vector3(0.68f, 0.82f, 2.42f))), Vector3.zero,
                _art.Emissive("Phares", new Color32(255, 244, 220, 255), 1.6f));
            Part(body, "Feux", Blocks("Camionnette_Feux", 0.008f,
                new Block(new Vector3(0.12f, 0.3f, 0.03f), new Vector3(-0.86f, 0.9f, -2.3f)), new Block(new Vector3(0.12f, 0.3f, 0.03f), new Vector3(0.86f, 0.9f, -2.3f))), Vector3.zero,
                _art.Lit("Feux_Arriere", new Color32(170, 34, 28, 255), 0.6f));
            Collider(body, new Vector3(1.9f, 1.85f, 4.75f), new Vector3(0f, 1.2f, 0.05f));

            Mesh tyre = Lathe("Camionnette_Pneu", 28, new Vector2(0.2f, 0.12f), new Vector2(0.31f, 0.12f), new Vector2(0.33f, 0.09f), new Vector2(0.33f, -0.09f), new Vector2(0.31f, -0.12f), new Vector2(0.2f, -0.12f));
            Mesh rim = Blocks("Camionnette_Jante", 0.01f, new Block(new Vector3(0.12f, 0.17f, 0.36f), Vector3.zero), new Block(new Vector3(0.12f, 0.36f, 0.17f), Vector3.zero), new Block(new Vector3(0.1f, 0.3f, 0.3f), Vector3.zero));
            var wheels = new List<Object>();
            foreach (float z in new[] { 1.55f, -1.45f })
                foreach (float x in new[] { -0.86f, 0.86f })
                {
                    GameObject wheel = Group(body, "Roue_" + (wheels.Count + 1), new Vector3(x, 0.33f, z));
                    Part(wheel, "Pneu", tyre, Vector3.zero, _black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Part(wheel, "Jante", rim, new Vector3(Mathf.Sign(x) * 0.055f, 0f, 0f), _metal);
                    wheels.Add(wheel.transform);
                }

            LoopFader engine = Loop(van, "Moteur", "BoucleMoteur", 0.55f, 1.2f, 0.85f, 3f, 45f);
            var road = new Vector3(0f, Ground - 0.02f, -11.95f);
            van.AddComponent<T>().Set("displayName", label).Set("body", body).Set("engine", engine).Set("wheels", wheels.ToArray())
                .Set("enter", road + Vector3.right * 48f).Set("stop", road + Vector3.right * stop).Set("leave", road + Vector3.left * 48f);
        }

        // ---------- Quartier ----------

        public void BuildNeighbourhood()
        {
            var root = new GameObject("Quartier");
            BuildSun(root);
            GameObject ground = Group(root, "Sols");
            const float length = 130f;
            Surface(Box(ground, "Herbe_Nord", new Vector3(length, 0.1f, 60f), new Vector3(0f, Ground - 0.06f, PlotFront + 30f), _grass, 0f, true), SoundId.PasHerbe);
            Surface(Box(ground, "Herbe_Sud", new Vector3(length, 0.1f, 60f), new Vector3(0f, Ground - 0.06f, 2f * RoadCenter - PlotFront - 30f), _grass, 0f, true), SoundId.PasHerbe);
            foreach (float side in new[] { 1f, -1f })
            {
                float z = RoadCenter + side * (RoadNear - RoadCenter + 0.9f);
                Surface(Box(ground, side > 0f ? "Trottoir_Nord" : "Trottoir_Sud", new Vector3(length, 0.14f, 1.8f), new Vector3(0f, Ground - 0.07f, z), _concrete, 0.01f, true), SoundId.PasDur);
                Box(ground, side > 0f ? "Bordure_Nord" : "Bordure_Sud", new Vector3(length, 0.15f, 0.14f), new Vector3(0f, Ground - 0.065f, RoadCenter + side * (RoadNear - RoadCenter + 0.07f)), _white, 0.01f);
            }
            Surface(Box(ground, "Route", new Vector3(length, 0.1f, RoadNear - RoadFar), new Vector3(0f, Ground - 0.07f, RoadCenter), _asphalt, 0f, true), SoundId.PasDur);
            var dashes = new List<Block>();
            for (float x = -length / 2f + 2f; x < length / 2f; x += 4.5f) dashes.Add(new Block(new Vector3(2.2f, 0.004f, 0.12f), new Vector3(x, Ground - 0.018f, RoadCenter)));
            Part(ground, "Ligne_Centrale", Blocks("Route_Ligne", 0f, dashes.ToArray()), Vector3.zero, _paint);

            // Terrains du sud qui restent libres : les emplacements des futurs joueurs
            Color32[] colors = { new Color32(168, 150, 128, 255), new Color32(128, 146, 150, 255) };
            for (int i = 0; i < 2; i++)
                BuildFreePlot(Group(root, "Terrain_Libre_" + (i + 1), new Vector3((i * 2 - 1) * PlotWidth, 0f, 2f * RoadCenter), 180f),
                    _art.Lit("Atelier_" + (i + 1), colors[i], 0.08f, normalMap: "Enduit_Normales", normalScale: 0.4f, tiling: 0.8f));

            BuildGreenery(Group(root, "Vegetation"));
            BuildStreetLights(Group(root, "Eclairage_Public"));
            BuildHorizon(Group(root, "Lointain"));

            // Limites du quartier
            GameObject limits = Group(root, "Limites");
            Collider(limits, new Vector3(1f, 8f, 70f), new Vector3(Limit, 4f, RoadCenter));
            Collider(limits, new Vector3(1f, 8f, 70f), new Vector3(-Limit, 4f, RoadCenter));

            Finish(root);
        }

        private static void BuildSun(GameObject parent)
        {
            GameObject holder = Group(parent, "Soleil");
            holder.transform.rotation = Quaternion.Euler(31f, 206f, 0f);
            var sun = holder.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 3f;
            sun.shadows = LightShadows.Soft;
        }

        /// <summary>Atelier vide avec porte de garage, sur un terrain identique à celui du joueur.</summary>
        private void BuildFreePlot(GameObject plot, Material walls)
        {
            const float width = 8.4f, height = 3.3f, front = -2.1f, depth = 6f;
            Box(plot, "Murs", new Vector3(width, height, depth), new Vector3(0f, Ground + height / 2f, front + depth / 2f), walls, 0f, true);
            Box(plot, "Toit", new Vector3(width + 0.3f, 0.2f, depth + 0.3f), new Vector3(0f, Ground + height + 0.08f, front + depth / 2f), _roof, 0.01f);
            Box(plot, "Bandeau", new Vector3(width + 0.36f, 0.12f, depth + 0.36f), new Vector3(0f, Ground + height, front + depth / 2f), _trim, 0.008f);
            Surface(Box(plot, "Parking", new Vector3(7.2f, 0.1f, front - PlotFront), new Vector3(0.6f, Ground - 0.045f, (front + PlotFront) / 2f), _concrete, 0f, true), SoundId.PasDur);

            var slats = new List<Block>();
            for (int i = 0; i < 9; i++) slats.Add(new Block(new Vector3(3.2f, 0.262f, 0.05f), new Vector3(0f, 0.14f + i * 0.272f, 0f)));
            GameObject gate = Part(plot, "Porte_Garage", Blocks("Atelier_Porte_Garage", 0.012f, slats.ToArray()), new Vector3(1.5f, Ground, front - 0.02f), _white);
            Collider(gate, new Vector3(3.2f, 2.46f, 0.08f), new Vector3(0f, 1.23f, 0f));
            gate.AddComponent<InfoInteractable>().Set("displayName", "Atelier libre").Set("actionText", "Regarder")
                .Set("message", "Cet atelier est libre. Un autre joueur pourra s'y installer quand le multijoueur arrivera.");
            Box(plot, "Cadre_Garage", new Vector3(3.44f, 2.6f, 0.03f), new Vector3(1.5f, Ground + 1.3f, front - 0.012f), _trim, 0.004f);
            Box(plot, "Porte", new Vector3(0.92f, 2.1f, 0.05f), new Vector3(-1.4f, Ground + 1.05f, front - 0.02f), _wood, 0.006f, true);
            Box(plot, "Fenetre", new Vector3(1.2f, 0.9f, 0.04f), new Vector3(-3f, 1.45f, front - 0.01f), _glass, 0.004f);
            Part(plot, "Fenetre_Cadre", Blocks("Atelier_Fenetre_Cadre", 0.004f,
                new Block(new Vector3(1.32f, 0.07f, 0.07f), new Vector3(0f, 0.46f, 0f)), new Block(new Vector3(1.32f, 0.07f, 0.07f), new Vector3(0f, -0.46f, 0f)),
                new Block(new Vector3(0.07f, 0.98f, 0.07f), new Vector3(-0.63f, 0f, 0f)), new Block(new Vector3(0.07f, 0.98f, 0.07f), new Vector3(0.63f, 0f, 0f)),
                new Block(new Vector3(0.05f, 0.9f, 0.06f), Vector3.zero)), new Vector3(-3f, 1.45f, front - 0.02f), _white);
        }

        private void BuildGreenery(GameObject parent)
        {
            // Haies : séparations entre terrains, et fond de chaque rangée
            foreach (float side in new[] { 1f, -1f })
            {
                float Z(float z) => side > 0f ? z : 2f * RoadCenter - z;
                string end = side > 0f ? "Nord" : "Sud";
                for (int i = 0; i < 4; i++)
                    Hedge(parent, $"Haie_{end}_{i + 1}", new Vector3(0.6f, 1.15f, 17f), new Vector3((i - 1.5f) * PlotWidth, 0f, Z(PlotFront + 9f)));
                Hedge(parent, $"Haie_Fond_{end}", new Vector3(46f, 1.7f, 0.8f), new Vector3(0f, 0f, Z(9f)));
            }

            var spots = new[]
            {
                new Vector3(-5.2f, 0f, -5.4f), new Vector3(5.7f, 0f, 5.6f), new Vector3(-3.6f, 0f, 6.4f), new Vector3(9.2f, 0f, -6.6f), new Vector3(-19.4f, 0f, -5.6f),
                new Vector3(19.7f, 0f, 6.2f), new Vector3(-6.1f, 0f, -21.2f), new Vector3(8.4f, 0f, -20.6f), new Vector3(19.6f, 0f, -21.4f), new Vector3(-12f, 0f, 11.5f), new Vector3(12.6f, 0f, 12.5f), new Vector3(2.4f, 0f, 13f)
            };
            Mesh trunk = Cable("Arbre_Tronc", 0.09f, new Vector3(0f, -0.2f, 0f), new Vector3(0.03f, 0.9f, 0f), new Vector3(-0.02f, 2f, 0.03f));
            Mesh crown = Soft("Arbre_Feuillage", new Vector3(1.9f, 1.6f, 1.9f), 0.75f), tuft = Soft("Arbre_Feuillage_Petit", new Vector3(1.2f, 1f, 1.2f), 0.48f);
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject tree = Group(parent, "Arbre_" + (i + 1), spots[i] + Vector3.up * Ground, i * 67f);
                tree.transform.localScale = Vector3.one * (0.9f + i * 5 % 4 * 0.13f);
                Part(tree, "Tronc", trunk, Vector3.zero, _bark);
                Part(tree, "Feuillage", crown, new Vector3(0f, 2.5f, 0f), _leaves);
                Part(tree, "Feuillage_Bas", tuft, new Vector3(0.62f, 2.1f, 0.3f), _leaves);
                Part(tree, "Feuillage_Haut", tuft, new Vector3(-0.35f, 3.2f, -0.2f), _leaves);
                Collider(tree, new Vector3(0.24f, 2f, 0.24f), new Vector3(0f, 1f, 0f));
            }
        }

        private void Hedge(GameObject parent, string name, Vector3 size, Vector3 foot) =>
            Collider(Part(parent, name, Soft(name, size, 0.14f, 0.02f), foot + Vector3.up * (Ground + size.y / 2f - 0.05f), _hedge), size + Vector3.up * 2f, Vector3.up);

        private void BuildStreetLights(GameObject parent)
        {
            Mesh pole = Cable("Lampadaire", 0.05f, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 3.8f, 0f), new Vector3(0f, 4.5f, -0.15f), new Vector3(0f, 4.7f, -0.9f));
            for (int i = 0; i < 6; i++)
            {
                bool north = i % 2 == 0;
                GameObject lamp = Group(parent, "Lampadaire_" + (i + 1), new Vector3(-17.5f + i * 7f, Ground, north ? RoadNear + 0.35f : RoadFar - 0.35f), north ? 0f : 180f);
                Part(lamp, "Mat", pole, Vector3.zero, _trim);
                Box(lamp, "Tete", new Vector3(0.2f, 0.07f, 0.5f), new Vector3(0f, 4.67f, -1.05f), _trim, 0.02f);
                Collider(lamp, new Vector3(0.14f, 4f, 0.14f), new Vector3(0f, 2f, 0f));
            }
        }

        /// <summary>Maisons au loin, pour que la rue ne s'arrête pas dans le vide.</summary>
        private void BuildHorizon(GameObject parent)
        {
            Material[] facades = { _art.Lit("Exterieur_Facade_A", new Color32(196, 178, 154, 255), 0.05f), _art.Lit("Exterieur_Facade_B", new Color32(170, 140, 118, 255), 0.05f) };
            Material tiles = _art.Lit("Exterieur_Toit", new Color32(122, 78, 64, 255), 0.05f);
            var places = new List<Vector3>();
            for (int i = 0; i < 6; i++) places.Add(new Vector3(-27f + i * 10.5f, 0f, 21f + i % 2 * 5f));
            for (int i = 0; i < 6; i++) places.Add(new Vector3(-26f + i * 10.5f, 0f, -47f - i % 2 * 5f));
            foreach (float x in new[] { -34f, -45f, 34f, 45f })
                foreach (float z in new[] { -3f, -24f }) places.Add(new Vector3(x, 0f, z));
            for (int i = 0; i < places.Count; i++)
            {
                float width = 6.4f + i % 3, height = 3.6f + i * 5 % 3 * 0.9f;
                GameObject house = Group(parent, "Maison_" + (i + 1), places[i] + Vector3.up * Ground);
                Box(house, "Murs", new Vector3(width, height, 6f), new Vector3(0f, height / 2f, 0f), facades[i % 2], 0f);
                GameObject slope = Group(house, "Pente", new Vector3(0f, height, 0f));
                slope.transform.localScale = new Vector3(1f, 0.5f, 1f); // carré sur la pointe, aplati : toit à deux pentes
                Box(slope, "Toit", new Vector3(width / 1.36f, width / 1.36f, 6.4f), Vector3.zero, tiles, 0f).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var panes = new List<Block>();
                for (int w = 0; w < 6; w++) panes.Add(new Block(new Vector3(0.9f, 1.1f, 6.1f), new Vector3((w % 3 - 1) * width * 0.3f, w < 3 ? 1.3f : height - 0.7f, 0f)));
                Part(house, "Fenetres", Blocks("Lointain_Fenetres_" + (i + 1), 0f, panes.ToArray()), Vector3.zero, _glass);
            }
        }
    }
}
