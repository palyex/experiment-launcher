using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Éclaircit l'objet visé en ajoutant une fine couche transparente par-dessus ses matériaux.</summary>
    public sealed class InteractionHighlighter : MonoBehaviour
    {
        [SerializeField] private Material highlightMaterial;

        private readonly List<Material> _materials = new List<Material>();
        private Interactable _current;

        public void Show(Interactable target)
        {
            if (_current == target) return;
            if (_current != null) SetHighlighted(_current, false);
            _current = target;
            if (_current != null) SetHighlighted(_current, true);
        }

        private void OnDisable() => Show(null);

        private void SetHighlighted(Interactable target, bool highlighted)
        {
            foreach (Renderer item in target.HighlightRenderers)
            {
                if (item == null) continue;
                item.GetSharedMaterials(_materials);
                _materials.Remove(highlightMaterial);
                if (highlighted) _materials.Add(highlightMaterial);
                item.SetSharedMaterials(_materials);
            }
        }
    }
}
