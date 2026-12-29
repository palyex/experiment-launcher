using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Editor
{
    /// <summary>Ce qu'un bateau a en plus : son sillage et ses embruns.</summary>
    internal sealed partial class VehicleBuilder
    {
        private void MakeFloat(GameObject root, VehicleView boat, Vector3 size, string id)
        {
            float half = size.z / 2f, planing = id == "horsbord" ? 5.5f : id == "caboteur" ? 1f : 2.6f;
            // Le sillage reste à plat sur l'eau ; les embruns partent de l'étrave, des deux côtés.
            ParticleSystem wake = BuildFoam(root, "Sillage", new Vector3(0f, 0.05f, -half + 0.1f), new Vector3(size.x * 0.75f, 0.02f, 0.3f), 2.6f, size.x * 0.55f, 0.35f, true);
            ParticleSystem spray = BuildFoam(root, "Embruns", new Vector3(0f, 0.12f, half * 0.45f), new Vector3(size.x * 0.95f, 0.1f, half * 0.5f), 0.7f, 0.26f, 1.7f, false);
            boat.Set("floats", true).Set("planing", planing).Set("wake", wake).Set("spray", spray);
        }

        private ParticleSystem BuildFoam(GameObject boat, string name, Vector3 position, Vector3 area, float life, float grain, float rise, bool isFlat)
        {
            GameObject holder = Group(boat, name, position);
            var foam = holder.AddComponent<ParticleSystem>();
            foam.Stop();
            ParticleSystem.MainModule main = foam.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(grain * 0.5f, grain);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, isFlat ? 0.55f : 0.7f), new Color(0.88f, 0.97f, 1f, 0.35f));
            main.gravityModifier = isFlat ? 0f : 0.6f;
            main.maxParticles = 420;
            ParticleSystem.EmissionModule emission = foam.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = foam.shape;
            shape.shapeType = isFlat ? ParticleSystemShapeType.Box : ParticleSystemShapeType.BoxEdge;
            shape.scale = area;
            ParticleSystem.VelocityOverLifetimeModule push = foam.velocityOverLifetime;
            push.enabled = true;
            push.space = ParticleSystemSimulationSpace.Local;
            push.x = new ParticleSystem.MinMaxCurve(-rise, rise);
            push.y = new ParticleSystem.MinMaxCurve(isFlat ? 0f : rise * 0.5f, isFlat ? 0f : rise);
            push.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.SizeOverLifetimeModule size = foam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, isFlat ? 2.4f : 1.5f));
            ParticleSystem.ColorOverLifetimeModule fade = foam.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
            gradient.alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(0f, 1f) };
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = isFlat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _art.SnowDust("Neige_Poudre");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return foam;
        }
    }
}
