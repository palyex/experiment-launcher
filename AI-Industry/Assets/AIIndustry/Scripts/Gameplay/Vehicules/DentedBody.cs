using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Tôles d'un véhicule qui s'enfoncent là où il est percuté. Chaque véhicule abîmé a sa propre copie des formes ;
    /// l'original n'est jamais modifié.
    /// </summary>
    public sealed class DentedBody : MonoBehaviour
    {
        private const float Radius = 0.75f, Deepest = 0.3f, DepthPerSpeed = 0.022f;

        private sealed class Sheet
        {
            public MeshFilter Filter;
            public Mesh Original, Copy;
            public Vector3[] Rest, Now;
        }

        [Tooltip("Pièces qui se déforment : la carrosserie, pas les roues ni le tableau de bord.")]
        [SerializeField] private MeshFilter[] sheets = Array.Empty<MeshFilter>();

        private readonly List<Sheet> _dented = new List<Sheet>();

        /// <summary>État de la carrosserie, de 0 (neuve) à 1.</summary>
        public float Damage { get; private set; }

        /// <param name="point">Point du choc, dans le monde.</param>
        /// <param name="push">Sens dans lequel la tôle s'enfonce, dans le monde.</param>
        /// <param name="strength">Vitesse perdue, en mètres par seconde.</param>
        public void Dent(Vector3 point, Vector3 push, float strength)
        {
            float depth = Mathf.Min(Deepest * 0.7f, strength * DepthPerSpeed), radius = Radius * Mathf.Lerp(0.8f, 1.35f, strength / 18f);
            if (depth < 0.02f) return;
            Damage = Mathf.Clamp01(Damage + strength / 60f);
            foreach (MeshFilter filter in sheets)
            {
                if (filter == null || !filter.TryGetComponent(out Renderer look) || look.bounds.SqrDistance(point) > radius * radius) continue;
                Sheet sheet = Open(filter);
                Transform place = filter.transform;
                Vector3 at = place.InverseTransformPoint(point), towards = place.InverseTransformDirection(push).normalized;
                Vector3[] vertices = sheet.Now;
                bool changed = false;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float far = (sheet.Rest[i] - at).sqrMagnitude;
                    if (far > radius * radius) continue;
                    float share = 1f - far / (radius * radius);
                    // Un froissement régulier : deux points au même endroit bougent ensemble, la tôle ne se déchire pas.
                    Vector3 rest = sheet.Rest[i];
                    float crease = 0.72f + 0.28f * Mathf.Sin(rest.x * 23f + rest.y * 31f) * Mathf.Cos(rest.z * 19f + rest.y * 13f);
                    Vector3 moved = vertices[i] - rest + towards * (depth * share * share * crease);
                    vertices[i] = rest + Vector3.ClampMagnitude(moved, Deepest);
                    changed = true;
                }
                if (!changed) continue;
                sheet.Copy.SetVertices(vertices);
                sheet.Copy.RecalculateBounds();
            }
        }

        /// <summary>Carrosserie remise à neuf.</summary>
        public void Repair()
        {
            Damage = 0f;
            foreach (Sheet sheet in _dented)
            {
                if (sheet.Filter != null) sheet.Filter.sharedMesh = sheet.Original;
                Destroy(sheet.Copy);
            }
            _dented.Clear();
        }

        private Sheet Open(MeshFilter filter)
        {
            foreach (Sheet known in _dented)
                if (known.Filter == filter) return known;
            Mesh original = filter.sharedMesh;
            Vector3[] rest = original.vertices;
            var sheet = new Sheet { Filter = filter, Original = original, Copy = Instantiate(original), Rest = rest, Now = (Vector3[])rest.Clone() };
            sheet.Copy.MarkDynamic();
            filter.sharedMesh = sheet.Copy;
            _dented.Add(sheet);
            return sheet;
        }

        private void OnDestroy()
        {
            foreach (Sheet sheet in _dented) Destroy(sheet.Copy);
        }
    }
}
