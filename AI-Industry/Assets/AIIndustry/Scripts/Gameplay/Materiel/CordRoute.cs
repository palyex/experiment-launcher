using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Chemin d'un câble posé : il descend du PC jusqu'au sol, longe le plancher en contournant murs et meubles, puis remonte à la prise.
    /// </summary>
    internal sealed class CordRoute
    {
        private const float Cell = 0.09f, Margin = 0.7f, Room = 0.022f, Out = 0.07f;
        private const int Most = 90;

        private static readonly Vector2Int[] s_steps =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private readonly List<Vector3> _way = new List<Vector3>();
        private readonly SortedSet<(float Cost, int Cell)> _open = new SortedSet<(float, int)>();
        private float[] _cost;
        private int[] _from;
        private sbyte[] _free;
        private int _width, _depth;
        private Vector3 _origin;
        private LayerMask _obstacles;

        public float Length { get; private set; }

        /// <summary>Remplit « points », à écarts égaux. Faux s'il n'y a aucun passage : ils ne sont alors pas touchés.</summary>
        public bool Find(Pose start, Pose end, float floor, LayerMask obstacles, Vector3[] points)
        {
            _obstacles = obstacles;
            Vector3 from = start.position + start.forward * Out, to = end.position + end.forward * Out;
            float west = Mathf.Min(from.x, to.x) - Margin, south = Mathf.Min(from.z, to.z) - Margin;
            _width = Mathf.Min(Most, Mathf.CeilToInt((Mathf.Max(from.x, to.x) + Margin - west) / Cell) + 1);
            _depth = Mathf.Min(Most, Mathf.CeilToInt((Mathf.Max(from.z, to.z) + Margin - south) / Cell) + 1);
            _origin = new Vector3(west, floor + Room + 0.004f, south);
            int count = _width * _depth;
            if (_cost == null || _cost.Length < count) (_cost, _from, _free) = (new float[count], new int[count], new sbyte[count]);
            for (int i = 0; i < count; i++) (_cost[i], _from[i], _free[i]) = (float.MaxValue, -1, 0);

            int first = Nearest(from), last = Nearest(to);
            if (first < 0 || last < 0 || !Search(first, last)) return false;

            _way.Clear();
            for (int cell = last; cell >= 0; cell = _from[cell]) _way.Add(new Vector3(At(cell).x, floor, At(cell).z));
            _way.Reverse();
            Shorten();
            _way.InsertRange(0, new[] { start.position, from });
            _way.Add(to);
            _way.Add(end.position);
            Spread(points);
            return true;
        }

        private Vector3 At(int cell) => _origin + new Vector3(cell % _width * Cell, 0f, cell / _width * Cell);

        private bool IsFree(int cell)
        {
            if (_free[cell] == 0) _free[cell] = (sbyte)(Physics.CheckSphere(At(cell), Room, _obstacles, QueryTriggerInteraction.Ignore) ? -1 : 1);
            return _free[cell] > 0;
        }

        /// <summary>La case libre la plus proche, sans mur entre les deux.</summary>
        private int Nearest(Vector3 place)
        {
            int best = -1;
            float nearest = 0.8f * 0.8f;
            for (int cell = 0; cell < _width * _depth; cell++)
            {
                Vector3 at = At(cell), above = new Vector3(at.x, place.y, at.z);
                float distance = (above - place).sqrMagnitude;
                if (distance >= nearest || !IsFree(cell)) continue;
                if (Physics.Linecast(place, above, _obstacles, QueryTriggerInteraction.Ignore) || Physics.Linecast(above, at, _obstacles, QueryTriggerInteraction.Ignore)) continue;
                nearest = distance;
                best = cell;
            }
            return best;
        }

        private bool Search(int first, int last)
        {
            _open.Clear();
            _cost[first] = 0f;
            _open.Add((0f, first));
            Vector3 goal = At(last);
            while (_open.Count > 0)
            {
                (float Cost, int Cell) next = _open.Min;
                _open.Remove(next);
                int cell = next.Cell, x = cell % _width, z = cell / _width;
                if (cell == last) return true;
                foreach (Vector2Int step in s_steps)
                {
                    int nx = x + step.x, nz = z + step.y;
                    if (nx < 0 || nz < 0 || nx >= _width || nz >= _depth) continue;
                    int other = nz * _width + nx;
                    if (!IsFree(other)) continue;
                    float cost = _cost[cell] + Cell * (step.x != 0 && step.y != 0 ? 1.4142f : 1f);
                    if (cost >= _cost[other] - 1e-5f || IsCut(At(cell), At(other))) continue;
                    if (_cost[other] < float.MaxValue) _open.Remove((_cost[other] + Vector3.Distance(At(other), goal), other));
                    _cost[other] = cost;
                    _from[other] = cell;
                    _open.Add((cost + Vector3.Distance(At(other), goal), other));
                }
            }
            return false;
        }

        private bool IsCut(Vector3 a, Vector3 b) => Physics.Linecast(a, b, _obstacles, QueryTriggerInteraction.Ignore);

        /// <summary>Retire les marches d'escalier : on ne garde que les points où il faut vraiment tourner.</summary>
        private void Shorten()
        {
            float height = _origin.y;
            for (int i = 0; i < _way.Count - 2; i++)
                for (int far = _way.Count - 1; far > i + 1; far--)
                {
                    Vector3 a = new Vector3(_way[i].x, height, _way[i].z), b = new Vector3(_way[far].x, height, _way[far].z), along = b - a;
                    if (Physics.SphereCast(a, Room * 0.9f, along.normalized, out _, along.magnitude, _obstacles, QueryTriggerInteraction.Ignore)) continue;
                    _way.RemoveRange(i + 1, far - i - 1);
                    break;
                }
        }

        private void Spread(Vector3[] points)
        {
            Length = 0f;
            for (int i = 1; i < _way.Count; i++) Length += Vector3.Distance(_way[i - 1], _way[i]);
            int leg = 1;
            float done = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                float at = Length * i / (points.Length - 1);
                while (leg < _way.Count - 1 && at > done + Vector3.Distance(_way[leg - 1], _way[leg])) done += Vector3.Distance(_way[leg - 1], _way[leg++]);
                points[i] = Vector3.MoveTowards(_way[leg - 1], _way[leg], at - done);
            }
        }
    }
}
