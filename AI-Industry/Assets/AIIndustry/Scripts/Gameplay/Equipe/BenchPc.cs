using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>PC que l'équipe fabrique : ses pièces attendent à côté, puis entrent une à une dans le boîtier. Ce n'est qu'une image de la commande.</summary>
    public sealed class BenchPc : MonoBehaviour
    {
        private const float HopSeconds = 0.55f, LayoutGap = 0.05f;

        private readonly List<(ProductModel Model, Vector3 Start, Transform Goal)> _parts = new List<(ProductModel, Vector3, Transform)>();
        private readonly List<float> _hops = new List<float>();
        private ProductModel _box;

        /// <summary>Pièces déjà en place.</summary>
        public int Placed { get; private set; }
        public int Count => _parts.Count;
        public bool IsClosed { get; private set; }
        public Vector3 Size { get; private set; }

        /// <param name="products">Pièces du PC.</param>
        /// <param name="width">Largeur de l'établi où étaler les pièces.</param>
        public void Create(ProductModelLibrary models, IReadOnlyCollection<ProductDefinition> products, float width)
        {
            _box = models.Create(products.First(product => product.Category == ComponentCategory.Case), transform);
            Size = _box.Rest(false);
            _box.SetClosed(false, false);
            var placed = new List<ProductModel> { _box };
            float x = -width / 2f + 0.12f;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                if (category == ComponentCategory.Case || ComputerBuild.IsCord(category)) continue;
                ProductDefinition product = products.FirstOrDefault(item => item.Category == category);
                if (product == null) continue;
                Transform goal = placed.Select(model => model.Point(category.ToString())).FirstOrDefault(point => point != null);
                if (goal == null) continue;
                ProductModel part = models.Create(product, transform);
                Vector3 size = part.Rest(true);
                if (x + size.x > width / 2f) x = -width / 2f + 0.12f; // une seconde passe, un peu en avant
                float side = x + size.x / 2f;
                part.transform.localPosition += new Vector3(side, 0f, -Size.z / 2f - 0.12f);
                x += size.x + LayoutGap;
                _parts.Add((part, part.transform.localPosition, goal));
                _hops.Add(0f);
                placed.Add(part);
            }
        }

        /// <param name="progress">Avancée du montage, de 0 à 1.</param>
        public void Show(float progress, bool animate)
        {
            Placed = Mathf.Clamp(Mathf.FloorToInt(progress * (_parts.Count + 1)), 0, _parts.Count);
            for (int i = 0; i < _parts.Count; i++)
            {
                float target = i < Placed ? 1f : 0f;
                _hops[i] = animate ? Mathf.MoveTowards(_hops[i], target, Time.deltaTime / HopSeconds) : target;
                (ProductModel model, Vector3 start, Transform goal) = _parts[i];
                Vector3 from = transform.TransformPoint(start);
                float t = Mathf.SmoothStep(0f, 1f, _hops[i]);
                if (t <= 0f) continue;
                model.transform.SetPositionAndRotation(Vector3.Lerp(from, goal.position, t) + Vector3.up * (0.22f * Mathf.Sin(t * Mathf.PI)), Quaternion.Slerp(transform.rotation * Quaternion.Euler(90f, 0f, 0f), goal.rotation, t));
            }
            bool isClosed = progress >= 1f;
            if (isClosed == IsClosed) return;
            IsClosed = isClosed;
            _box.SetClosed(isClosed, animate);
        }
    }
}
