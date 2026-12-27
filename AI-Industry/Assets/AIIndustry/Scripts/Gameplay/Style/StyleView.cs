using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Pose sur un local les styles choisis par son propriétaire : peintures, sol, porte, vieil ordinateur, lumières.</summary>
    public sealed class StyleView : MonoBehaviour
    {
        /// <summary>Un matériau que l'on remplace.</summary>
        [Serializable]
        public struct Surface
        {
            public StyleTarget target;
            public Renderer renderer;
            public int slot;
            [Tooltip("Coché pour une pièce faite dans Blender.")]
            public bool isModel;
        }

        /// <summary>Lumière qui n'existe que si le joueur en a choisi une.</summary>
        [Serializable]
        public struct Lamp
        {
            public StyleTarget target;
            public GameObject root;
            public Renderer[] bulbs;
            public Light light;
            [Tooltip("Appareil qui lui donne le courant.")]
            public DeviceView power;
        }

        [SerializeField] private StyleLibrary library;
        [SerializeField] private Surface[] surfaces = Array.Empty<Surface>();
        [SerializeField] private Lamp[] lamps = Array.Empty<Lamp>();

        private readonly Dictionary<StyleTarget, StyleDefinition> _tried = new Dictionary<StyleTarget, StyleDefinition>();
        private Material[] _originals;
        private SpaceContext _context;

        public IReadOnlyList<Surface> Surfaces => surfaces;
        public IReadOnlyList<Lamp> Lamps => lamps;

        public void Define(StyleLibrary styles, Surface[] allSurfaces, Lamp[] allLamps)
        {
            library = styles;
            surfaces = allSurfaces;
            lamps = allLamps;
        }

        public void Bind(SpaceContext context)
        {
            _context = context;
            _originals = surfaces.Select(surface => surface.renderer.sharedMaterials[surface.slot]).ToArray();
            foreach (DeviceView power in lamps.Select(lamp => lamp.power).Distinct()) power.StateChanged += OnPowerChanged;
            context.Gateway.StyleChanged += OnStyleChanged;
            foreach (StyleTarget target in Enum.GetValues(typeof(StyleTarget))) Show(target);
        }

        private void OnDestroy()
        {
            if (_context == null) return;
            _context.Gateway.StyleChanged -= OnStyleChanged;
            foreach (DeviceView power in lamps.Select(lamp => lamp.power).Distinct()) if (power != null) power.StateChanged -= OnPowerChanged;
        }

        /// <summary>Montre un style sans l'acheter. Rien ne change dans la partie.</summary>
        /// <param name="style">Style à essayer, ou null pour l'aspect d'origine.</param>
        public void Try(StyleTarget target, StyleDefinition style)
        {
            _tried[target] = style;
            Show(target);
        }

        /// <summary>Remet partout les styles vraiment posés.</summary>
        public void StopTrying()
        {
            StyleTarget[] targets = _tried.Keys.ToArray();
            _tried.Clear();
            foreach (StyleTarget target in targets) Show(target);
        }

        private void OnStyleChanged(StyleChanged change)
        {
            if (change.Owner != _context.Owner) return;
            _tried.Remove(change.Target);
            Show(change.Target);
        }

        private void OnPowerChanged(DeviceState state, bool instant)
        {
            foreach (StyleTarget target in lamps.Select(lamp => lamp.target).Distinct()) Show(target);
        }

        private void Show(StyleTarget target)
        {
            StyleDefinition style = _tried.TryGetValue(target, out StyleDefinition tried) ? tried : _context.Profile.Style.Current(target);
            StyleLibrary.Look look = style != null ? library.Find(style.Id) : null;
            for (int i = 0; i < surfaces.Length; i++)
            {
                Surface surface = surfaces[i];
                if (surface.target != target) continue;
                Material[] materials = surface.renderer.sharedMaterials;
                materials[surface.slot] = look == null ? _originals[i] : surface.isModel ? look.modelMaterial : look.materials[0];
                surface.renderer.sharedMaterials = materials;
            }
            foreach (Lamp lamp in lamps)
            {
                if (lamp.target != target) continue;
                lamp.root.SetActive(look != null);
                if (look == null) continue;
                bool isLit = lamp.power.State.IsRunning;
                lamp.light.enabled = isLit;
                lamp.light.color = look.color;
                for (int i = 0; i < lamp.bulbs.Length; i++) lamp.bulbs[i].sharedMaterial = isLit ? look.materials[i % look.materials.Length] : library.LightOff;
            }
        }
    }
}
