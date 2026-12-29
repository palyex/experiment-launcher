using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Petit aérodrome : une piste balisée, un avion prêt à partir, une aérogare et une manche à air.
    /// Repère : l'avion décolle vers +Z, l'aérogare et le parking sont à l'ouest, vers -X.
    /// </summary>
    internal sealed class AirfieldBuilder : SceneBuilder
    {
        public const float Length = 84f, HalfWidth = 6.5f, Apron = 17f;
        private const float Top = 0.05f, PlaneAt = -31f;
        private readonly OutsideBuilder _outside;

        public AirfieldBuilder(ArtLibrary art, OutsideBuilder outside) : base(art) => _outside = outside;

        /// <param name="root">Au milieu de la piste, au niveau du sol.</param>
        public AirplaneView Build(GameObject root, string name, params Region[] flights)
        {
            Material asphalt = _art.Lit("Piste", new Color32(74, 78, 84, 255), 0.14f, texture: "Beton", tiling: 0.3f), paint = _art.Lit("Piste_Peinture", new Color32(236, 238, 236, 255), 0.2f), yellow = _art.Lit("Piste_Jaune", new Color32(244, 194, 48, 255), 0.25f);
            Surface(Box(root, "Piste", new Vector3(HalfWidth * 2f, 0.3f, Length), new Vector3(0f, Top - 0.15f, 0f), asphalt, 0f, true), SoundId.PasDur);
            Surface(Box(root, "Parking_Avion", new Vector3(Apron - HalfWidth, 0.3f, 30f), new Vector3(-(Apron + HalfWidth) / 2f, Top - 0.152f, -24f), asphalt, 0f, true), SoundId.PasDur);

            const float line = Top + 0.004f;
            var white = new List<Block>();
            for (float z = -Length / 2f + 14f; z < Length / 2f - 10f; z += 7f) white.Add(new Block(new Vector3(0.32f, 0.006f, 3.8f), new Vector3(0f, line, z)));
            foreach (float end in new[] { -1f, 1f })
                for (int i = 0; i < 8; i++) white.Add(new Block(new Vector3(0.7f, 0.006f, 5f), new Vector3((i - 3.5f) * 1.45f, line, end * (Length / 2f - 4f))));
            foreach (float side in new[] { -1f, 1f }) white.Add(new Block(new Vector3(0.16f, 0.006f, Length - 1f), new Vector3(side * (HalfWidth - 0.35f), line, 0f)));
            Part(root, "Marquage", Blocks("Piste_Marquage", 0f, white.ToArray()), Vector3.zero, paint);
            // Chemin des passagers, de l'aérogare à l'escalier
            Part(root, "Chemin", Blocks("Piste_Chemin", 0f, new Block(new Vector3(9.4f, 0.006f, 0.12f), new Vector3(-7.9f, line, PlaneAt - 0.5f)), new Block(new Vector3(9.4f, 0.006f, 0.12f), new Vector3(-7.9f, line, PlaneAt - 2.2f))), Vector3.zero, yellow);

            GameObject lamps = Group(root, "Balisage");
            for (int i = 0; i <= 6; i++)
                foreach (float side in new[] { -1f, 1f }) _outside.Model("feu-piste", lamps, new Vector3(side * (HalfWidth - 0.12f), Top, -Length / 2f + 1f + i * (Length - 2f) / 6f));
            foreach (float z in new[] { -26f, 0f, 26f }) _outside.LightAtNight(PointLight(lamps, "Lueur", new Vector3(0f, 2.4f, z), new Color(1f, 0.86f, 0.62f), 5f, 15f, false));

            Transform hall = _outside.Model("aerogare", root, new Vector3(-Apron + 2.9f, Top, -15f), -90f); // la façade regarde la piste
            Collider(hall.gameObject, new Vector3(9.2f, 3.8f, 5.2f), new Vector3(0f, 1.9f, 0f));
            _outside.LightAtNight(PointLight(hall.gameObject, "Lumiere", new Vector3(0f, 2.7f, -3.2f), new Color(1f, 0.9f, 0.74f), 8f, 11f, false));
            Transform sock = _outside.Model("manche-air", root, new Vector3(-HalfWidth - 2.6f, 0f, 20f), 20f);
            Collider(sock.gameObject, new Vector3(0.4f, 5f, 0.4f), new Vector3(0f, 2.5f, 0f));

            Transform plane = _outside.Model("avion", root, new Vector3(0f, Top, PlaneAt));
            GameObject body = plane.gameObject;
            body.name = name;
            Collider(body, new Vector3(2.3f, 2.4f, 14f), new Vector3(0f, 2.1f, 0f));
            Collider(body, new Vector3(1.6f, 1.6f, 1.1f), new Vector3(-1.9f, 0.8f, -1.35f)); // l'escalier
            foreach (float side in new[] { -1f, 1f }) Collider(body, new Vector3(0.5f, 1f, 1f), new Vector3(side * 1.9f, 0.5f, 0.1f));
            Transform[] turning = plane.Cast<Transform>().Where(part => part.name.StartsWith("Rotor_")).ToArray();
            GameObject exit = Group(root, "Arrivee", new Vector3(-6.4f, Top + 0.1f, PlaneAt - 1.35f), -90f);
            return body.AddComponent<AirplaneView>().Set("displayName", "Avion").Set("flights", flights).Set("exit", exit.transform).Set("engine", Loop(body, "Moteurs", "BoucleMoteur", 1f, 1.6f, 0.7f, 8f, 160f))
                .Set("propellers", turning.Where(part => part.name.StartsWith("Rotor_z")).ToArray()).Set("wheels", turning.Where(part => part.name.StartsWith("Rotor_x")).ToArray());
        }
    }
}
