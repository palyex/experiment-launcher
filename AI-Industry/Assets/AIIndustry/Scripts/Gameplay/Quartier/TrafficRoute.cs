using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Endroit précis d'un trajet : on s'y arrête s'il est pris.</summary>
    public readonly struct RoutePoint
    {
        public RoutePoint(int id, float from, float to)
        {
            Id = id;
            From = from;
            To = to;
        }

        /// <summary>Numéro du carrefour ou du passage piéton.</summary>
        public int Id { get; }

        /// <summary>Distances depuis le départ entre lesquelles le trajet le traverse.</summary>
        public float From { get; }
        public float To { get; }
    }

    /// <summary>
    /// Trajet d'une voiture : des lignes droites aux coins arrondis, avec la vitesse à ne pas dépasser en chaque point.
    /// Calcul pur, sans scène : il se teste seul.
    /// </summary>
    public sealed class TrafficRoute
    {
        private const float Step = 0.5f, Comfort = 2.6f, Turning = 2.4f;

        private readonly Vector2[] _points;
        private readonly float[] _heights;
        private readonly float[] _limits;

        /// <summary>Trajet à plat, à la hauteur donnée.</summary>
        public TrafficRoute(Vector2[] corners, float[] radii, float topSpeed, float height = 0f) : this(Round(corners, radii).Select(at => new Vector3(at.x, height, at.y)).ToArray(), topSpeed) { }

        /// <summary>Arrondit les coins d'un trajet.</summary>
        /// <param name="corners">Coins du trajet, en X et Z.</param>
        /// <param name="radii">Rayon du virage à chaque coin. Le premier et le dernier ne servent pas.</param>
        public static List<Vector2> Round(Vector2[] corners, float[] radii)
        {
            var line = new List<Vector2> { corners[0] };
            for (int i = 1; i < corners.Length - 1; i++)
            {
                Vector2 before = (corners[i - 1] - corners[i]).normalized * radii[i], after = (corners[i + 1] - corners[i]).normalized * radii[i];
                for (int k = 0; k <= 24; k++)
                {
                    float t = k / 24f;
                    line.Add(corners[i] + before * ((1f - t) * (1f - t)) + after * (t * t));
                }
            }
            line.Add(corners[corners.Length - 1]);
            return line;
        }

        /// <param name="line">Trajet déjà arrondi, avec le relief.</param>
        public TrafficRoute(Vector3[] line, float topSpeed)
        {
            Vector3[] even = Resample(line);
            _points = even.Select(at => new Vector2(at.x, at.z)).ToArray();
            _heights = even.Select(at => at.y).ToArray();
            Length = (_points.Length - 1) * Step;
            _limits = new float[_points.Length];
            for (int i = 0; i < _points.Length; i++)
            {
                float bend = Mathf.Abs(Curvature(i * Step));
                _limits[i] = bend < 0.004f ? topSpeed : Mathf.Min(topSpeed, Mathf.Sqrt(Turning / bend));
            }
            // On ralentit avant le virage, pas dedans.
            for (int i = _limits.Length - 2; i >= 0; i--) _limits[i] = Mathf.Min(_limits[i], Mathf.Sqrt(_limits[i + 1] * _limits[i + 1] + 2f * Comfort * Step));
        }

        public float Length { get; }

        /// <summary>Un point tous les demi-mètres, mesurés à plat.</summary>
        private static Vector3[] Resample(Vector3[] line)
        {
            var points = new List<Vector3> { line[0] };
            float left = Step;
            for (int i = 1; i < line.Length; i++)
            {
                Vector3 from = line[i - 1], to = line[i];
                float length = new Vector2(to.x - from.x, to.z - from.z).magnitude, at = left;
                for (; at <= length; at += Step) points.Add(Vector3.Lerp(from, to, at / length));
                left = at - length;
            }
            return points.ToArray();
        }

        public Vector2 At(float distance)
        {
            float place = Mathf.Clamp(distance / Step, 0f, _points.Length - 1.001f);
            int index = (int)place;
            return Vector2.Lerp(_points[index], _points[index + 1], place - index);
        }

        public float Height(float distance)
        {
            float place = Mathf.Clamp(distance / Step, 0f, _points.Length - 1.001f);
            int index = (int)place;
            return Mathf.Lerp(_heights[index], _heights[index + 1], place - index);
        }

        public Vector2 Direction(float distance) => (At(Mathf.Min(Length, distance + 0.6f)) - At(Mathf.Max(0f, distance - 0.6f))).normalized;

        /// <summary>Virage, en radians par mètre. Positif vers la droite.</summary>
        public float Curvature(float distance)
        {
            const float gap = 1f;
            Vector2 a = Direction(Mathf.Max(0f, distance - gap)), b = Direction(Mathf.Min(Length, distance + gap));
            return -Vector2.SignedAngle(a, b) * Mathf.Deg2Rad / (2f * gap);
        }

        public float Limit(float distance) => _limits[Mathf.Clamp(Mathf.RoundToInt(distance / Step), 0, _limits.Length - 1)];

        /// <summary>Portions du trajet qui se trouvent dans cette zone.</summary>
        public IEnumerable<RoutePoint> Through(int id, Rect zone)
        {
            float from = -1f;
            for (int i = 0; i < _points.Length; i++)
            {
                bool isIn = zone.Contains(_points[i]);
                if (isIn && from < 0f) from = i * Step;
                if (from < 0f || isIn && i < _points.Length - 1) continue;
                yield return new RoutePoint(id, from, i * Step);
                from = -1f;
            }
        }
    }
}
