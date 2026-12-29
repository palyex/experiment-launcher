using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using static AIIndustry.Editor.MeshFactory;

namespace AIIndustry.Editor
{
    /// <summary>Éclats, étincelles et fumée des chocs. Un seul jeu pour toute la scène : il se déplace là où l'on se cogne.</summary>
    internal sealed class CrashBuilder : SceneBuilder
    {
        private readonly ProductBuilder _products;

        public CrashBuilder(ArtLibrary art, ProductBuilder products) : base(art) => _products = products;

        public CrashEffects Build()
        {
            var root = new GameObject("Chocs");
            Mesh shard = _art.Save(Blocks("Eclat_Tole", 0f, new Block(new Vector3(1f, 0.16f, 0.62f), Vector3.zero), new Block(new Vector3(0.5f, 0.14f, 0.4f), new Vector3(0.38f, 0.1f, 0.3f))));
            Mesh crumb = _art.Save(Blocks("Eclat_Verre", 0f, new Block(new Vector3(1f, 0.5f, 0.8f), Vector3.zero)));

            ParticleSystem sparks = System(root, "Etincelles", 400, 0.25f, 0.85f, 4f, 13f, 0.012f, 0.026f, 46f, 1.4f);
            ParticleSystemRenderer streak = Look(sparks, _art.Emissive("Etincelle_Choc", new Color32(255, 188, 96, 255), 7f), null);
            streak.renderMode = ParticleSystemRenderMode.Stretch;
            streak.velocityScale = 0.045f;
            streak.lengthScale = 1f;
            Bounce(sparks, 0.35f, 0.2f);

            ParticleSystem glass = System(root, "Verre", 700, 5f, 9f, 1.5f, 6.5f, 0.008f, 0.022f, 62f, 1f);
            Look(glass, _products.Material("Verre"), crumb);
            Tumbling(glass);
            Bounce(glass, 0.18f, 0.5f);

            ParticleSystem scraps = System(root, "Debris", 160, 7f, 12f, 1.5f, 7f, 0.03f, 0.12f, 52f, 1f);
            Look(scraps, _art.Lit("Debris_Choc", new Color32(30, 32, 36, 255), 0.4f), shard).shadowCastingMode = ShadowCastingMode.On;
            Tumbling(scraps);
            Bounce(scraps, 0.28f, 0.45f);

            ParticleSystem dust = System(root, "Poussiere", 120, 0.7f, 1.7f, 0.6f, 2.6f, 0.4f, 1.1f, 70f, 0f);
            dust.main.SetStartColor(new Color(0.7f, 0.68f, 0.64f, 0.32f));
            Look(dust, _art.SnowDust("Neige_Poudre"), null);
            Fade(dust, 2.4f);

            ParticleSystem smoke = System(root, "Fumee", 200, 1.8f, 3.4f, 0.5f, 1.1f, 0.25f, 0.5f, 12f, -0.05f);
            smoke.main.SetStartColor(new Color(0.42f, 0.42f, 0.44f, 0.5f));
            Look(smoke, _art.SnowDust("Neige_Poudre"), null);
            Fade(smoke, 4f);

            Light flash = PointLight(root, "Lueur", Vector3.zero, new Color(1f, 0.72f, 0.4f), 0f, 7f, false);
            flash.enabled = false;
            return root.AddComponent<CrashEffects>().Set("sparks", sparks).Set("glass", glass).Set("scraps", scraps).Set("dust", dust).Set("smoke", smoke).Set("flash", flash);
        }

        internal static ParticleSystem System(GameObject root, string name, int most, float shortest, float longest, float slow, float fast, float small, float large, float angle, float gravity)
        {
            var system = Group(root, name).AddComponent<ParticleSystem>();
            system.Stop();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
            main.startSpeed = new ParticleSystem.MinMaxCurve(slow, fast);
            main.startSize = new ParticleSystem.MinMaxCurve(small, large);
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false; // émis au moment du choc
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.22f;
            return system;
        }

        internal static ParticleSystemRenderer Look(ParticleSystem system, Material material, Mesh mesh)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (mesh == null) return renderer;
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            return renderer;
        }

        private static void Tumbling(ParticleSystem system)
        {
            ParticleSystem.MainModule main = system.main;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
        }

        /// <summary>Les éclats rebondissent sur la route et y restent un moment.</summary>
        private static void Bounce(ParticleSystem system, float bounce, float dampen)
        {
            ParticleSystem.CollisionModule collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            collision.collidesWith = Physics.DefaultRaycastLayers;
            collision.enableDynamicColliders = false;
            collision.bounce = bounce;
            collision.dampen = dampen;
            collision.radiusScale = 0.4f;
        }

        internal static void Fade(ParticleSystem system, float growth)
        {
            ParticleSystem.MainModule main = system.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f / growth, 1f, 1f));
            main.startSizeMultiplier *= growth;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
            gradient.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) };
            fade.color = gradient;
        }
    }

    internal static class ParticleExtensions
    {
        public static void SetStartColor(this ParticleSystem.MainModule main, Color color) => main.startColor = color;
    }
}
