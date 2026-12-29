using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>La trombe d'eau des îles : entonnoir, embruns au pied et nuage au sommet.</summary>
    internal sealed class StormBuilder : SceneBuilder
    {
        private const int Rings = 64, Sides = 40;

        public StormBuilder(ArtLibrary art) : base(art) { }

        public SeaStorm Build(GameObject parent)
        {
            GameObject root = Group(parent, "Orage_En_Mer"), spout = Group(root, "Trombe", new Vector3(0f, SeaView.Level, 0f));
            Object[] funnel =
            {
                Funnel(spout, "Coeur", 1f, _art.Spout("Trombe_Coeur", 1f, 1f)), Funnel(spout, "Voile", 1.75f, _art.Spout("Trombe_Voile", 0.4f, 0.55f))
            };

            Material puff = _art.SnowDust("Neige_Poudre");
            // Embruns arrachés à la mer : ils tournent autour du pied en montant.
            ParticleSystem spray = CrashBuilder.System(spout, "Embruns", 420, 2.4f, 4.2f, 1f, 3.5f, 2.6f, 5.5f, 24f, 0.05f);
            spray.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Loop(spray, new Color(0.86f, 0.9f, 0.94f, 0.34f));
            ParticleSystem.ShapeModule foot = spray.shape;
            foot.radius = 6f;
            Whirl(spray, 1.5f, 1.6f);
            CrashBuilder.Look(spray, puff, null).maxParticleSize = 2f;
            CrashBuilder.Fade(spray, 2.6f);

            ParticleSystem cloud = CrashBuilder.System(spout, "Nuage", 120, 9f, 14f, 0f, 1.2f, 26f, 44f, 80f, 0f);
            cloud.transform.localPosition = new Vector3(0f, SeaStorm.Height * 0.97f, 0f);
            cloud.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Loop(cloud, new Color(0.3f, 0.33f, 0.37f, 0.55f));
            ParticleSystem.ShapeModule top = cloud.shape;
            top.radius = 30f;
            Whirl(cloud, 0.16f, 0f);
            CrashBuilder.Look(cloud, puff, null).maxParticleSize = 4f;
            CrashBuilder.Fade(cloud, 1.6f);

            return root.AddComponent<SeaStorm>().Set("funnel", funnel).Set("spout", spout.transform).Set("spray", spray).Set("cloud", cloud)
                .Set("howl", Loop(spout, "Hurlement", "BoucleTrombe", 0.85f, 4f, 0.8f, 30f, 260f)).Set("roar", Loop(root, "Grondement", "BoucleRaz", 0.9f, 3f, 0.8f, 15f, 170f));
        }

        private static void Loop(ParticleSystem system, Color color)
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.SetStartColor(color);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
        }

        private static void Whirl(ParticleSystem system, float turns, float rise)
        {
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.VelocityOverLifetimeModule whirl = system.velocityOverLifetime;
            whirl.enabled = true;
            whirl.space = ParticleSystemSimulationSpace.Local;
            whirl.orbitalX = whirl.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            whirl.orbitalZ = new ParticleSystem.MinMaxCurve(turns);
            whirl.x = whirl.y = new ParticleSystem.MinMaxCurve(0f);
            whirl.z = new ParticleSystem.MinMaxCurve(rise);
        }

        /// <summary>Paroi ronde, étroite au-dessus de l'eau, évasée sous le nuage. Le shader la tord et la fait tourner.</summary>
        private Object Funnel(GameObject spout, string name, float wide, Material material)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var triangles = new List<int>();
            for (int ring = 0; ring <= Rings; ring++)
            {
                float up = ring / (float)Rings, radius = (3.2f + 2.4f * Mathf.Exp(-up * 22f) + 3.6f * up + 30f * Mathf.Pow(up, 5f)) * wide;
                for (int side = 0; side <= Sides; side++)
                {
                    float angle = side * 2f * Mathf.PI / Sides;
                    var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    points.Add(way * radius + Vector3.up * (up * SeaStorm.Height));
                    normals.Add(way);
                    places.Add(new Vector2(side / (float)Sides, up));
                }
            }
            for (int ring = 0; ring < Rings; ring++)
                for (int side = 0; side < Sides; side++)
                {
                    int a = ring * (Sides + 1) + side, b = a + 1, c = a + Sides + 1, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "Trombe_" + name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, places);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.up * SeaStorm.Height / 2f, new Vector3(150f, SeaStorm.Height * 1.1f, 150f));
            var renderer = Part(spout, name, mesh, Vector3.zero, material).GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
