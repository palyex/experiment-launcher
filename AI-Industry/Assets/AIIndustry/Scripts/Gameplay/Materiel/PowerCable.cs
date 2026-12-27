using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Câble gainé, fait de plusieurs brins parallèles comme sur une vraie alimentation. Il se déroule
    /// de l'alimentation vers sa prise ; son tracé est recalculé pour chaque machine.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PowerCable : MonoBehaviour
    {
        private const int StepsPerSegment = 12, Sides = 7;
        private const float Seconds = 0.6f;

        [SerializeField, Min(1)] private int strands = 6;
        [SerializeField] private float strandRadius = 0.0021f;
        [Tooltip("Direction dans laquelle les brins sont alignés, côté prise.")]
        [SerializeField] private Vector3 spread = Vector3.up;
        [SerializeField] private Vector3 plugSize = new Vector3(0.01f, 0.05f, 0.016f);
        [Tooltip("Modèles des fiches, vers +X. Vides : une prise simple est dessinée au bout.")]
        [SerializeField] private Transform startPlug;
        [SerializeField] private Transform endPlug;

        private readonly List<Vector3> _path = new List<Vector3>(), _vertices = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<int> _sleeves = new List<int>(), _plug = new List<int>();
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Material _sleeve;
        private float _progress = 1f;

        public bool IsMoving => gameObject.activeSelf && _progress < 1f;
        public event Action<Vector3> Plugged;

        /// <summary>« points » : passage du câble dans le repère de cet objet, de l'alimentation à la prise.</summary>
        public void Show(IReadOnlyList<Vector3> points, Material sleeve, bool animate)
        {
            bool wasVisible = gameObject.activeSelf;
            Prepare(sleeve);
            _path.Clear();
            for (int i = 0; i < points.Count - 1; i++)
                for (int step = 0; step < StepsPerSegment; step++) _path.Add(CatmullRom(points, i, step / (float)StepsPerSegment));
            _path.Add(points[points.Count - 1]);
            if (!wasVisible) _progress = animate ? 0f : 1f;
            Build();
        }

        /// <summary>Tracé déjà lissé, donné point par point : le câble le suit tel quel, sans s'y dérouler.</summary>
        public void Draw(IReadOnlyList<Vector3> path, Material sleeve)
        {
            Prepare(sleeve);
            _path.Clear();
            _path.AddRange(path);
            _progress = 1f;
            Build();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Prepare(Material sleeve)
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Cable" };
                _mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = GetComponent<MeshRenderer>();
            }
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (_sleeve == sleeve) return;
            _sleeve = sleeve;
            Material[] materials = _renderer.sharedMaterials;
            materials[0] = sleeve;
            _renderer.sharedMaterials = materials;
        }

        private void OnDestroy() => Destroy(_mesh);

        private void Update()
        {
            if (_progress >= 1f) return;
            _progress = Mathf.Min(1f, _progress + Time.deltaTime / Seconds);
            Build();
            if (_progress >= 1f) Plugged?.Invoke(transform.TransformPoint(_path[_path.Count - 1]));
        }

        private void Build()
        {
            float eased = _progress * _progress * (3f - 2f * _progress);
            int count = Mathf.Max(2, Mathf.CeilToInt(eased * (_path.Count - 1)) + 1);
            _vertices.Clear();
            _normals.Clear();
            _sleeves.Clear();
            _plug.Clear();
            for (int strand = 0; strand < strands; strand++)
            {
                float side = (strand - (strands - 1) / 2f) * strandRadius * 2.05f;
                int first = _vertices.Count;
                Vector3 previous = spread;
                for (int i = 0; i < count; i++)
                {
                    Vector3 forward = (_path[Mathf.Min(i + 1, _path.Count - 1)] - _path[Mathf.Max(i - 1, 0)]).normalized;
                    // Plusieurs brins restent côte à côte, à plat, tout le long du trajet ; un câble seul tourne sans se vriller.
                    Vector3 across = Vector3.ProjectOnPlane(strands > 1 ? spread : previous, forward);
                    across = across.sqrMagnitude > 0.02f ? across.normalized : Vector3.Cross(forward, Mathf.Abs(forward.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
                    previous = across;
                    Vector3 up = Vector3.Cross(forward, across), center = _path[i] + across * side;
                    for (int s = 0; s < Sides; s++)
                    {
                        float angle = s * 2f * Mathf.PI / Sides;
                        Vector3 normal = across * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                        _vertices.Add(center + normal * strandRadius);
                        _normals.Add(normal);
                        if (i == 0) continue;
                        int a = first + (i - 1) * Sides + s, b = first + (i - 1) * Sides + (s + 1) % Sides;
                        Triangle(a, b, a + Sides);
                        Triangle(b, b + Sides, a + Sides);
                    }
                }
            }
            if (endPlug == null) AddBox(_vertices, _normals, _plug, _path[count - 1], plugSize);
            else
            {
                PlacePlug(startPlug, _path[0], _path[0] - _path[1]);
                PlacePlug(endPlug, _path[count - 1], _path[count - 1] - _path[count - 2]);
            }
            _mesh.Clear();
            _mesh.subMeshCount = 2;
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetTriangles(_sleeves, 0);
            _mesh.SetTriangles(_plug, 1);
            _mesh.RecalculateBounds();
        }

        private void Triangle(int a, int b, int c)
        {
            _sleeves.Add(a);
            _sleeves.Add(b);
            _sleeves.Add(c);
        }

        private static void PlacePlug(Transform plug, Vector3 tip, Vector3 direction)
        {
            // La face large de la fiche reste horizontale, sauf si le câble arrive par dessous.
            Vector3 up = Mathf.Abs(direction.normalized.y) > 0.9f ? Vector3.forward : Vector3.up;
            plug.SetLocalPositionAndRotation(tip, Quaternion.LookRotation(direction, up) * Quaternion.Euler(0f, -90f, 0f));
        }

        private static void AddBox(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 center, Vector3 size)
        {
            foreach (Vector3 normal in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 u = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up, v = Vector3.Cross(normal, u);
                int first = vertices.Count;
                foreach ((float a, float b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    vertices.Add(center + Vector3.Scale(normal + u * a + v * b, size / 2f));
                    normals.Add(normal);
                }
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }

        internal static Vector3 CatmullRom(IReadOnlyList<Vector3> p, int i, float t)
        {
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
