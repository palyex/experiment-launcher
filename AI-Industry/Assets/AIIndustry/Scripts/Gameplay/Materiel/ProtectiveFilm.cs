using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Film de protection du panneau neuf : il se décolle par un coin, s'enroule sur lui-même et s'en va. Le dernier geste d'un montage.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ProtectiveFilm : MonoBehaviour
    {
        private const int Cells = 28;
        private const float Wait = 0.15f, PeelSeconds = 0.95f, LeaveSeconds = 0.3f, Gap = 0.0025f;
        private static readonly Vector2 Direction = new Vector2(-0.82f, -0.57f); // du coin haut de la façade vers l'arrière

        private Mesh _mesh;
        private Vector2[] _flat;
        private Vector3[] _bent;
        private float _time = float.MaxValue, _length, _radius;
        private Vector3 _rest;
        private Vector2 _corner;

        public bool IsPeeling => _time < Wait + PeelSeconds + LeaveSeconds;

        /// <param name="panel">Encombrement du boîtier, dans le repère du parent. Le panneau est du côté -Z.</param>
        public void Peel(Bounds panel)
        {
            Build();
            Vector2 size = new Vector2(panel.size.x * 0.93f, panel.size.y * 0.92f);
            var corner = new Vector2(-Mathf.Sign(Direction.x) * size.x / 2f, -Mathf.Sign(Direction.y) * size.y / 2f);
            _length = 0f;
            for (int i = 0; i < _flat.Length / 2; i++)
            {
                var at = new Vector2((i % (Cells + 1) / (float)Cells - 0.5f) * size.x, (i / (Cells + 1) / (float)Cells - 0.5f) * size.y);
                _flat[i] = _flat[i + _flat.Length / 2] = at;
                _length = Mathf.Max(_length, Vector2.Dot(at - corner, Direction.normalized));
            }
            _corner = corner;
            _radius = Mathf.Max(0.016f, _length * 0.05f);
            _rest = new Vector3(panel.center.x, panel.center.y, panel.min.z - Gap);
            transform.localPosition = _rest;
            _time = 0f;
            gameObject.SetActive(true);
            Bend(0f);
        }

        private void Build()
        {
            if (_mesh != null) return;
            int count = (Cells + 1) * (Cells + 1);
            _flat = new Vector2[count * 2];
            _bent = new Vector3[count * 2]; // un côté pour chaque face
            var triangles = new int[Cells * Cells * 12];
            for (int y = 0, t = 0; y < Cells; y++)
                for (int x = 0; x < Cells; x++)
                {
                    int a = y * (Cells + 1) + x, b = a + 1, c = a + Cells + 1, d = c + 1;
                    foreach (int corner in new[] { a, c, b, b, c, d, a + count, b + count, c + count, b + count, d + count, c + count }) triangles[t++] = corner;
                }
            _mesh = new Mesh { name = "Film_Protection" };
            _mesh.MarkDynamic();
            _mesh.vertices = _bent;
            _mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void Update()
        {
            if (!IsPeeling)
            {
                gameObject.SetActive(false);
                return;
            }
            _time += Time.deltaTime;
            float peeled = Mathf.Clamp01((_time - Wait) / PeelSeconds), gone = Mathf.Clamp01((_time - Wait - PeelSeconds) / LeaveSeconds);
            Bend(peeled * peeled * (3f - 2f * peeled));
            transform.localPosition = _rest + new Vector3(-0.1f, 0.05f, -0.45f) * (gone * gone);
            transform.localScale = Vector3.one * (1f - 0.8f * gone);
        }

        /// <summary>Ce qui est décollé s'enroule autour d'un cylindre qui avance en biais, puis se rabat au-dessus du reste.</summary>
        private void Bend(float share)
        {
            Vector2 along = Direction.normalized;
            float front = share * (_length + _radius * Mathf.PI);
            for (int i = 0; i < _flat.Length; i++)
            {
                Vector2 at = _flat[i];
                float place = Vector2.Dot(at - _corner, along), loose = front - place, moved = place, height = 0f;
                if (loose > 0f)
                {
                    float angle = loose / _radius;
                    height = angle < Mathf.PI ? _radius * (1f - Mathf.Cos(angle)) : 2f * _radius;
                    moved = angle < Mathf.PI ? front - _radius * Mathf.Sin(angle) : front + loose - Mathf.PI * _radius;
                }
                at += along * (moved - place);
                _bent[i] = new Vector3(at.x, at.y, -height);
            }
            _mesh.vertices = _bent;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }
    }
}
