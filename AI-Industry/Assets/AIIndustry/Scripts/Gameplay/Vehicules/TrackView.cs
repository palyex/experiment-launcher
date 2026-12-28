using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Chenille : des patins qui font le tour des galets. Son tracé est l'enveloppe des galets,
    /// il suit donc le modèle si l'on déplace une roue.
    /// </summary>
    public sealed class TrackView : MonoBehaviour
    {
        private const int CircleSteps = 32;

        [Tooltip("Un patin, sa face au sol vers le bas.")]
        [SerializeField] private Transform link;
        [Tooltip("Centre des galets : Z en longueur, Y en hauteur.")]
        [SerializeField] private Vector2[] wheels = Array.Empty<Vector2>();
        [SerializeField, Min(0.01f)] private float radius = 0.29f;
        [SerializeField, Min(0.05f)] private float spacing = 0.17f;

        private readonly List<Vector2> _path = new List<Vector2>();
        private readonly List<float> _distances = new List<float>();
        private Transform[] _links;
        private float _length, _offset;

        private void Awake()
        {
            BuildPath();
            int count = Mathf.Max(1, Mathf.RoundToInt(_length / spacing));
            _links = new Transform[count];
            _links[0] = link;
            for (int i = 1; i < count; i++) _links[i] = Instantiate(link, transform);
            Turn(0f);
        }

        /// <summary>Avance la chenille de cette distance, en mètres.</summary>
        public void Turn(float distance)
        {
            _offset = Mathf.Repeat(_offset - distance, _length);
            float step = _length / _links.Length;
            for (int i = 0; i < _links.Length; i++)
            {
                Vector2 before = At(_offset + i * step - 0.03f), after = At(_offset + i * step + 0.03f), middle = (before + after) / 2f, along = after - before;
                // Le tracé tourne dans le sens direct (Z, Y) : l'extérieur est à sa droite.
                _links[i].SetLocalPositionAndRotation(new Vector3(0f, middle.y, middle.x), Quaternion.LookRotation(new Vector3(0f, along.y, along.x), new Vector3(0f, along.x, -along.y)));
            }
        }

        private Vector2 At(float distance)
        {
            distance = Mathf.Repeat(distance, _length);
            int i = _distances.BinarySearch(distance);
            if (i < 0) i = ~i - 1;
            Vector2 from = _path[i], to = _path[(i + 1) % _path.Count];
            return Vector2.MoveTowards(from, to, distance - _distances[i]);
        }

        private void BuildPath()
        {
            Vector2[] points = wheels.SelectMany(wheel => Enumerable.Range(0, CircleSteps).Select(i => wheel + radius * new Vector2(Mathf.Cos(i * 2f * Mathf.PI / CircleSteps), Mathf.Sin(i * 2f * Mathf.PI / CircleSteps))))
                .OrderBy(point => point.x).ThenBy(point => point.y).ToArray();
            Wrap(points);
            Wrap(points.Reverse());
            foreach (int i in Enumerable.Range(0, _path.Count))
            {
                _distances.Add(_length);
                _length += Vector2.Distance(_path[i], _path[(i + 1) % _path.Count]);
            }
        }

        /// <summary>Une moitié de l'enveloppe convexe.</summary>
        private void Wrap(IEnumerable<Vector2> points)
        {
            int start = _path.Count;
            foreach (Vector2 point in points)
            {
                while (_path.Count >= start + 2 && Cross(_path[_path.Count - 1] - _path[_path.Count - 2], point - _path[_path.Count - 1]) <= 0f) _path.RemoveAt(_path.Count - 1);
                _path.Add(point);
            }
            _path.RemoveAt(_path.Count - 1); // il ouvre l'autre moitié
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
