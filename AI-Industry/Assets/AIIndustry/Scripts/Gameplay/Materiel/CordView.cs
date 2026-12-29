using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Câble souple entre un PC et une prise. Tenu en main, il a du poids : il pend et traîne par terre. Dès qu'il est
    /// branché ou lâché, il va se ranger au sol en contournant murs et meubles, puis ne bouge plus du tout.
    /// </summary>
    [RequireComponent(typeof(PowerCable))]
    public sealed class CordView : MonoBehaviour
    {
        private const float Step = 1f / 60f, Spacing = 0.075f, Gravity = 9.8f, Keep = 0.965f, Friction = 0.35f, Lead = 0.05f;
        private const float RestSeconds = 0.5f, RestSpeed = 0.012f, LongestFall = 1.6f, LaySeconds = 0.45f, SameSpot = 1e-5f, PlugSeconds = 0.17f, LooseLength = 0.75f, ReelSpeed = 4f;
        private const int MinPoints = 14, MaxPoints = 64, Iterations = 24, SettleSteps = 110, Smooth = 3;

        [SerializeField, Min(0.001f)] private float radius = 0.004f;
        [SerializeField] private LayerMask obstacles = ~(1 << 2);

        private static readonly Collider[] s_near = new Collider[12];

        private readonly CordRoute _route = new CordRoute();
        private Vector3[] _laidFrom, _laid;
        private float _laying = 1f, _routeLength;
        private readonly List<Vector3> _path = new List<Vector3>();
        private PowerCable _cable;
        private Vector3[] _points = Array.Empty<Vector3>(), _before = Array.Empty<Vector3>();
        private Vector3 _start, _startOut, _end, _endOut, _from;
        private Material _sleeve;
        private object _heldBy;
        private float _length, _maxLength, _floor, _time, _still, _falling, _plugging = 1f;
        private bool _isVisible, _wasSolid;

        public bool IsMoving => _isVisible && _plugging < 1f;

        /// <summary>Posé : plus rien ne le fait bouger tant que ses deux bouts restent en place.</summary>
        public bool IsAtRest => _isVisible && _laying >= 1f && _still >= RestSeconds;

        /// <summary>Boîtier d'où sort le câble. Reposé dessus, il pousse le câble sur les côtés au lieu de le cacher dedans.</summary>
        public BoxCollider Body { get; set; }

        /// <summary>La fiche vient d'entrer dans sa prise.</summary>
        public event Action<Vector3> Plugged;

        /// <summary>Points du câble dans la scène, pour les tests.</summary>
        public IReadOnlyList<Vector3> Points => _points;

        /// <param name="start">Où le câble sort du PC, et dans quelle direction.</param>
        /// <param name="end">Où va l'autre bout, et d'où il part. Ignorés si heldBy est null.</param>
        /// <param name="heldBy">Ce qui tient l'autre bout : une prise, la main, ou null s'il traîne par terre.</param>
        /// <param name="instant">Vrai au chargement : le câble est déjà posé, sans tomber sous les yeux du joueur.</param>
        public void Follow(Pose start, Pose end, object heldBy, float maxLength, float floor, Material sleeve, bool instant)
        {
            // PC reposé : le câble retombe d'un trait, sinon une boucle resterait prise de part et d'autre du boîtier.
            bool isSolid = Body != null && Body.enabled, isPutDown = isSolid && !_wasSolid;
            _wasSolid = isSolid;
            bool isNew = !_isVisible || isPutDown || !Mathf.Approximately(maxLength, _maxLength);
            // Un PC qui vibre ou une prise qui tremble d'un millimètre ne dérange pas un câble posé.
            bool moved = (start.position - _start).sqrMagnitude > SameSpot || (start.forward - _startOut).sqrMagnitude > 1e-3f;
            if (moved || isNew)
            {
                _start = start.position;
                _startOut = start.forward;
            }
            _maxLength = maxLength;
            _floor = floor + radius;
            if (isNew) Create(heldBy != null ? end.position : start.position + start.forward * 0.4f);
            if (!Equals(heldBy, _heldBy) && !isNew)
            {
                _from = _points[_points.Length - 1];
                _plugging = heldBy != null ? 0f : 1f;
                moved = true;
            }
            _heldBy = heldBy;
            if (_plugging < 1f)
            {
                _plugging = Mathf.Min(1f, _plugging + Time.deltaTime / PlugSeconds);
                moved = true;
            }
            Vector3 target = _plugging < 1f ? Vector3.Lerp(_from, end.position, _plugging * _plugging) : end.position;
            bool isEndMoved = heldBy != null && ((target - _end).sqrMagnitude > SameSpot || (end.forward - _endOut).sqrMagnitude > 1e-3f);
            moved |= isEndMoved;
            if (isEndMoved || heldBy == null || isNew || _plugging < 1f)
            {
                _end = target;
                _endOut = end.forward;
            }

            bool isPlugged = heldBy != null && !(heldBy is Transform); // une main est un Transform, une prise non
            float wanted = WantedLength(isPlugged);
            if (Mathf.Abs(wanted - _length) > 0.002f) moved = true;
            _length = isNew || wanted > _length ? wanted : Mathf.MoveTowards(_length, wanted, ReelSpeed * Time.deltaTime);

            if (isNew && instant)
            {
                if (isPlugged) Lay();
                else for (int i = 0; i < SettleSteps; i++) Simulate();
                Finish(sleeve);
                return;
            }
            if (moved || isNew)
            {
                _still = _falling = 0f;
                _laying = 1f;
                _isLaid = false;
            }
            if (_still >= RestSeconds)
            {
                if (_sleeve != sleeve) Draw(sleeve);
                return;
            }
            if (isPlugged && _plugging >= 1f && isSolid | Body == null && !_isLaid && (_falling += Time.deltaTime) > 0.12f)
            {
                // Les deux bouts sont en place : il glisse jusqu'à son tracé définitif.
                _laidFrom = (Vector3[])_points.Clone();
                Lay();
                _laid = _points;
                _points = (Vector3[])_laidFrom.Clone();
                _laying = 0f;
                _isLaid = true;
            }
            if (_laying < 1f)
            {
                _laying = Mathf.Min(1f, _laying + Time.deltaTime / LaySeconds);
                float share = Mathf.SmoothStep(0f, 1f, _laying);
                for (int i = 0; i < _points.Length; i++) _points[i] = Vector3.Lerp(_laidFrom[i], _laid[i], share);
                if (_laying >= 1f) Finish(sleeve);
                else Draw(sleeve);
            }
            else
            {
                _time = Mathf.Min(_time + Time.deltaTime, Step * 3f);
                float fastest = 0f;
                for (; _time >= Step; _time -= Step) fastest = Mathf.Max(fastest, Simulate());
                if (!isPlugged) _falling += Time.deltaTime;
                _still = fastest > RestSpeed ? 0f : _still + Time.deltaTime;
                if (!isPlugged && _falling > LongestFall) _still = RestSeconds; // il ne frétille pas indéfiniment
                Draw(sleeve);
            }
            if (_plugging >= 1f && heldBy != null && _from != Vector3.zero)
            {
                _from = Vector3.zero;
                Plugged?.Invoke(_end);
            }
        }

        private bool _isLaid;

        /// <summary>Longueur déroulée : un peu de mou, et de quoi suivre son tracé une fois branché.</summary>
        private float WantedLength(bool isPlugged)
        {
            if (_heldBy == null) return Mathf.Min(_maxLength, LooseLength);
            float straight = Vector3.Distance(_start, _end);
            return Mathf.Max(straight + 0.02f, Mathf.Min(_maxLength, straight * 1.12f + 0.3f), isPlugged ? _routeLength : 0f);
        }

        private void Finish(Material sleeve)
        {
            Array.Copy(_points, _before, _points.Length);
            _still = RestSeconds;
            _laying = 1f;
            _isLaid = true;
            Draw(sleeve);
        }

        /// <summary>Range le câble le long d'un chemin libre, puis le laisse retomber : le tracé final, calculé d'un coup.</summary>
        private void Lay()
        {
            Physics.SyncTransforms();
            Pose from = new Pose(_start, Quaternion.LookRotation(_startOut)), to = new Pose(_end, Quaternion.LookRotation(_endOut));
            if (_route.Find(from, to, _floor, obstacles, _points))
            {
                _routeLength = _route.Length * 1.03f + 0.03f;
                _length = WantedLength(true);
            }
            Array.Copy(_points, _before, _points.Length);
            for (int i = 0; i < SettleSteps; i++) Simulate();
        }

        public void Hide()
        {
            if (!_isVisible) return;
            _isVisible = false;
            _heldBy = null;
            _cable.Hide();
        }

        private void Create(Vector3 end)
        {
            if (_cable == null) _cable = GetComponent<PowerCable>();
            _isVisible = true;
            _plugging = 1f;
            _from = Vector3.zero;
            _routeLength = 0f;
            _isLaid = false;
            int count = Mathf.Clamp(Mathf.CeilToInt(_maxLength / Spacing), MinPoints, MaxPoints);
            _points = new Vector3[count];
            _before = new Vector3[count];
            // Un câble posé par terre ne va jamais tout droit.
            Vector3 along = end - _start, side = Vector3.Cross(Vector3.up, along).normalized * Mathf.Min(0.14f, along.magnitude * 0.1f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                Vector3 point = Vector3.Lerp(_start, end, t) + side * Mathf.Sin(t * Mathf.PI * 2f);
                point.y = Mathf.Max(point.y, _floor);
                _points[i] = _before[i] = point;
            }
        }

        /// <summary>Un pas de calcul : le poids, la longueur constante, la raideur, puis les obstacles. Rend la plus grande vitesse.</summary>
        private float Simulate()
        {
            int last = _points.Length - 1;
            float segment = _length / last, stiff = segment * 1.72f;
            for (int i = 0; i <= last; i++)
            {
                Vector3 now = _points[i], next = now + (now - _before[i]) * Keep + Vector3.down * (Gravity * Step * Step);
                _before[i] = now;
                _points[i] = next;
            }
            for (int pass = 0; pass < Iterations; pass++)
            {
                Anchor(last);
                for (int i = 0; i < last; i++) Pull(i, i + 1, segment, false);
                for (int i = last - 2; i >= 0; i--) Pull(i, i + 2, stiff, true);
            }
            Anchor(last);

            float fastest = 0f;
            int free = _heldBy != null ? last - 1 : last + 1;
            for (int i = 2; i < free; i++)
            {
                Vector3 from = _before[i], move = _points[i] - from;
                float distance = move.magnitude;
                if (distance > 1e-5f && Physics.Raycast(from, move / distance, out RaycastHit hit, distance + radius, obstacles, QueryTriggerInteraction.Ignore))
                {
                    Vector3 rest = hit.point + hit.normal * radius, slide = Vector3.ProjectOnPlane(_points[i] - rest, hit.normal);
                    _points[i] = rest + slide * Friction;
                }
                PushOut(i);
                Avoid(i);
                if (_points[i].y < _floor)
                {
                    _points[i].y = _floor;
                    _before[i] = Vector3.Lerp(_points[i], new Vector3(_before[i].x, _floor, _before[i].z), Friction);
                }
                fastest = Mathf.Max(fastest, (_points[i] - from).magnitude / Step);
            }
            return fastest;
        }

        /// <summary>Un point pris dans le boîtier en ressort par la face la plus proche, jamais par le dessous.</summary>
        private void PushOut(int i)
        {
            if (Body != null && Body.enabled) Leave(Body, i);
        }

        private void Leave(BoxCollider box, int i)
        {
            Transform frame = box.transform;
            Vector3 scale = frame.lossyScale, half = Vector3.Scale(box.size, scale) / 2f;
            Quaternion turn = frame.rotation;
            Vector3 inside = Quaternion.Inverse(turn) * (_points[i] - frame.TransformPoint(box.center));
            Vector3 room = half - new Vector3(Mathf.Abs(inside.x), Mathf.Abs(inside.y), Mathf.Abs(inside.z));
            if (room.x <= 0f || room.y <= 0f || room.z <= 0f) return;
            float nearest = float.MaxValue;
            Vector3 exit = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 way = Vector3.zero;
                way[axis] = Mathf.Sign(inside[axis]);
                way = turn * way;
                if (way.y < -0.5f || room[axis] >= nearest) continue;
                nearest = room[axis];
                exit = way;
            }
            _points[i] += exit * (nearest + radius);
        }

        /// <summary>Meubles et murs : un point trop près ressort par la face la plus proche.</summary>
        private void Avoid(int i)
        {
            int count = Physics.OverlapSphereNonAlloc(_points[i], radius * 1.6f, s_near, obstacles, QueryTriggerInteraction.Ignore);
            for (int n = 0; n < count; n++)
            {
                Collider other = s_near[n];
                if (other == Body || other is CharacterController || other is MeshCollider mesh && !mesh.convex || other.attachedRigidbody != null) continue;
                Vector3 away = _points[i] - other.ClosestPoint(_points[i]);
                float distance = away.magnitude;
                if (distance > 1e-5f) _points[i] += away * ((radius * 1.6f - distance) / distance);
                else if (other is BoxCollider box) Leave(box, i);
            }
        }

        private void Anchor(int last)
        {
            _points[0] = _start;
            _points[1] = _start + _startOut * Mathf.Min(Lead, _length / last);
            if (_heldBy == null) return;
            _points[last] = _end;
            _points[last - 1] = _end + _endOut * Mathf.Min(Lead, _length / last);
        }

        private void Pull(int a, int b, float length, bool onlyApart)
        {
            Vector3 gap = _points[b] - _points[a];
            float distance = gap.magnitude;
            if (distance < 1e-6f || onlyApart && distance >= length) return;
            Vector3 move = gap * ((distance - length) / distance * (onlyApart ? 0.15f : 0.5f));
            _points[a] += move;
            _points[b] -= move;
        }

        private void Draw(Material sleeve)
        {
            _sleeve = sleeve;
            _path.Clear();
            int last = _points.Length - 1;
            for (int i = 0; i < last; i++)
                for (int step = 0; step < Smooth; step++)
                {
                    Vector3 point = PowerCable.CatmullRom(_points, i, step / (float)Smooth);
                    point.y = Mathf.Max(point.y, Mathf.Min(_floor, Mathf.Min(_points[i].y, _points[i + 1].y)));
                    _path.Add(transform.InverseTransformPoint(point));
                }
            _path.Add(transform.InverseTransformPoint(_points[last]));
            _cable.Draw(_path, sleeve);
        }
    }
}
