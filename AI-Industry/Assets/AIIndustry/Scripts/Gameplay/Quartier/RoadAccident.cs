using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// De temps en temps, deux voitures d'habitants se heurtent, un moteur prend feu et les pompiers viennent l'éteindre.
    /// C'est un décor, comme la circulation : chaque ordinateur a les siens. Rien de ce qui appartient au joueur n'est abîmé,
    /// et la rue devant chez lui est toujours épargnée.
    /// </summary>
    public sealed class RoadAccident : MonoBehaviour
    {
        public enum Step { Quiet, Watching, Crashing, Burning, Rescue, Checking, Leaving, Clearing }

        private const float FirstSoonest = 150f, FirstLatest = 320f, Soonest = 420f, Latest = 900f, Near = 24f, Far = 130f, Patience = 45f, CallSeconds = 13f, SpraySeconds = 16f, CheckSeconds = 5f, Told = 110f,
            HomeGap = 24f, FireDistance = 4.6f, StopBefore = 12.5f, LongestDrive = 260f, Unseen = 42f, EngineUnseen = 120f;

        private static readonly RaycastHit[] s_hits = new RaycastHit[8];

        [SerializeField] private FireEngine engine;
        [Tooltip("Celui qui tient la lance, puis son équipier.")]
        [SerializeField] private Firefighter[] crew = System.Array.Empty<Firefighter>();
        [SerializeField] private CarFire fire;
        [Tooltip("Tuyau, du camion au lancier.")]
        [SerializeField] private LineRenderer hose;

        private readonly List<TrafficCar> _wrecks = new List<TrafficCar>();
        private TownLife _town;
        private LocalGame _game;
        private SkyView _sky;
        private float _wait, _time;
        private Vector3 _spot;

        public FireEngine Engine => engine;
        public CarFire Fire => fire;
        public Step Now { get; private set; }
        public IReadOnlyList<TrafficCar> Wrecks => _wrecks;

        /// <summary>Pendant l'intervention, aucune nouvelle voiture n'entre dans la rue.</summary>
        public bool IsRoadClosed => Now > Step.Crashing && Now < Step.Clearing;

        internal void Initialize(TownLife town, LocalGame game, SkyView sky)
        {
            (_town, _game, _sky) = (town, game, sky);
            engine.Initialize(town);
            sky.Follow(engine.GetComponentsInChildren<MeshRenderer>(true));
            foreach (Firefighter man in crew) man.GetIn();
            hose.enabled = false;
            _wait = Random.Range(FirstSoonest, FirstLatest);
        }

        /// <summary>Le prochain accident arrive dès que deux voitures s'y prêtent. Sert aux tests automatiques.</summary>
        public void Provoke() => _wait = 0f;

        internal void Run(float seconds)
        {
            engine.Drive(seconds);
            foreach (Firefighter man in crew) man.Walk(seconds);
            _time += seconds;
            switch (Now)
            {
                case Step.Quiet:
                    if (_game.IsAtTitle || (_wait -= seconds) > 0f || _sky.Snow > 0.3f || _town.Pace < 0.85f) return;
                    Go(Step.Watching);
                    break;
                case Step.Watching:
                    if (TryCrash()) Go(Step.Crashing);
                    break;
                case Step.Crashing:
                    if (_wrecks.Count > 1 && !_wrecks[0].HasHit && !_wrecks[1].HasHit) Collide();
                    if (_time > 1.6f) Ignite();
                    break;
                case Step.Burning:
                    fire.Set(Mathf.Min(1f, _time / 16f));
                    if (_time > CallSeconds) Call();
                    break;
                case Step.Rescue:
                    Rescue(seconds);
                    break;
                case Step.Checking:
                    fire.Water = 0f;
                    LayHose();
                    if (_time > CheckSeconds) PackUp();
                    break;
                case Step.Leaving:
                    LayHose();
                    Leave();
                    break;
                case Step.Clearing:
                    // Il disparaît au loin comme il est venu : jamais sous les yeux du joueur.
                    if (engine.IsOut && Vector3.Distance(engine.transform.position, _town.PlayerPosition) > EngineUnseen) engine.Hide();
                    if (engine.IsOut) return;
                    fire.Clear();
                    _wait = Random.Range(Soonest, Latest);
                    Go(Step.Quiet);
                    break;
            }
        }

        private void Go(Step step) => (Now, _time) = (step, 0f);

        private static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        // ---------- Le choc ----------

        /// <summary>Deux voitures qui se croisent ; à défaut, au bout d'un moment, une seule qui dérape.</summary>
        private bool TryCrash()
        {
            foreach (TrafficCar first in _town.Cars)
            {
                if (!CanCrash(first)) continue;
                foreach (TrafficCar second in _town.Cars)
                {
                    if (second == first || !CanCrash(second)) continue;
                    Vector3 between = second.transform.position - first.transform.position;
                    float gap = between.magnitude;
                    if (gap < 8.5f || gap > 14f || Vector3.Dot(first.transform.forward, second.transform.forward) > -0.95f || Vector3.Dot(between / gap, first.transform.forward) < 0.9f) continue;
                    // L'une mord sur la voie d'en face, l'autre freine en braquant : elles se touchent par le coin avant.
                    float time = gap / (first.Speed + second.Speed), across = Vector3.Dot(between, first.transform.right);
                    first.LoseControl(first.transform.forward * (first.Speed * 1.12f) + first.transform.right * (across / time * 0.8f), Mathf.Sign(across) * 0.55f);
                    second.LoseControl(second.transform.forward * second.Speed, Mathf.Sign(across) * -0.18f);
                    _wrecks.Add(first);
                    _wrecks.Add(second);
                    _game.Sounds.PlayAt(SoundId.Derapage, first.transform.position, 1f, 1f);
                    return true;
                }
                if (_time < Patience) continue;
                first.LoseControl(first.transform.forward * first.Speed + first.transform.right * 1.6f, 1.5f);
                _wrecks.Add(first);
                _game.Sounds.PlayAt(SoundId.Derapage, first.transform.position, 1f, 1f);
                return true;
            }
            return false;
        }

        /// <summary>Les pneus freineraient les voitures avant qu'elles se touchent : elles gardent leur élan jusqu'au choc.</summary>
        private void Collide()
        {
            Vector3 between = _wrecks[1].transform.position - _wrecks[0].transform.position;
            between.y = 0f;
            Vector3 way = between.normalized;
            _wrecks[0].Slide(way * 7.5f);
            _wrecks[1].Slide(way * -6.5f);
        }

        /// <summary>L'endroit convient : ligne droite, sol plat de chaque côté, personne autour, et loin de l'entrée d'une base.</summary>
        private bool CanCrash(TrafficCar car)
        {
            if (!car.CanBurn || car.IsAway || car.IsKnocked || car.Speed < 4.5f || car.Distance < 45f || car.Distance > car.Route.Length - 45f || Mathf.Abs(car.Route.Curvature(car.Distance)) > 0.012f) return false;
            Vector3 at = car.transform.position;
            float away = Vector3.Distance(at, _town.PlayerPosition);
            if (away < Near || away > Far) return false;
            Vector2 place = Flat(at);
            Vector2 home = Flat(_game.Space.transform.position) - place;
            if (Mathf.Abs(home.x) < HomeGap * 0.7f && Mathf.Abs(home.y) < HomeGap) return false;
            foreach (Rect zone in _town.Plan.Junctions)
                if ((zone.center - place).magnitude < 20f) return false;
            foreach (Rect zone in _town.Plan.Crossings)
                if ((zone.center - place).magnitude < 11f) return false;
            foreach (VehicleView vehicle in _game.Vehicles.All)
                if (vehicle.gameObject.activeSelf && (Flat(vehicle.transform.position) - place).magnitude < 16f) return false;
            foreach (Passerby person in _town.People)
                if ((Flat(person.transform.position) - place).magnitude < 7f) return false;
            for (int along = 0; along <= 12; along += 6)
                for (int side = -1; side <= 1; side += 2)
                    if (!TryGround(at + car.transform.forward * along + car.transform.right * (side * 4.2f), out float ground) || Mathf.Abs(ground - at.y) > 0.9f) return false;
            return true;
        }

        private static bool TryGround(Vector3 at, out float height)
        {
            int count = Physics.RaycastNonAlloc(at + Vector3.up * 1.5f, Vector3.down, s_hits, 4f, 1, QueryTriggerInteraction.Ignore);
            height = float.MinValue;
            for (int i = 0; i < count; i++)
                if (s_hits[i].collider.attachedRigidbody == null) height = Mathf.Max(height, s_hits[i].point.y);
            return height > float.MinValue;
        }

        private void Ignite()
        {
            fire.Light(_wrecks[0].transform, _wrecks[0].Bonnet);
            if (Vector3.Distance(_wrecks[0].transform.position, _town.PlayerPosition) < Told) _game.Notifications.Post("Accident sur la route ! Un moteur prend feu, les pompiers sont prévenus.");
            Go(Step.Burning);
        }

        // ---------- Les secours ----------

        private void Call()
        {
            Vector2 place = Flat(fire.transform.position);
            TrafficRoute best = null;
            float stop = float.MaxValue;
            foreach (TrafficRoute route in _town.Plan.Routes)
                for (float at = 20f; at < route.Length - 10f; at += 2f)
                {
                    if ((route.At(at) - place).sqrMagnitude > 7f * 7f) continue;
                    if (at < stop) (best, stop) = (route, at);
                    break;
                }
            if (best == null)
            {
                Finish(); // aucune route n'y mène : les flammes s'éteignent d'elles-mêmes
                return;
            }
            stop = Mathf.Max(6f, stop - StopBefore + 7f);
            // Une très longue route : il part de plus près, mais jamais sous les yeux du joueur.
            float from = Mathf.Max(0f, stop - LongestDrive);
            while (from > 0f && (best.At(from) - Flat(_town.PlayerPosition)).magnitude < EngineUnseen) from = Mathf.Max(0f, from - 20f);
            engine.Leave(best, from, stop);
            _isOnFoot = false;
            Go(Step.Rescue);
        }

        private bool _isOnFoot;
        private float _sprayed;

        private void Rescue(float seconds)
        {
            fire.Set(Mathf.Max(fire.Strength, Mathf.Min(1f, 0.75f + _time * 0.02f)));
            if (!engine.HasArrived)
            {
                if (_time > 130f || !engine.IsOut) Finish(); // la route est bouchée
                return;
            }
            Vector3 target = fire.transform.position;
            if (!_isOnFoot)
            {
                _isOnFoot = true;
                _sprayed = 0f;
                _spot = ChooseSpot(target);
                for (int i = 0; i < crew.Length; i++) crew[i].GetOut(engine.Door(i));
                Vector3 back = _spot - target;
                back.y = 0f;
                crew[0].GoTo(_spot, target);
                if (crew.Length > 1) crew[1].GoTo(_spot + back.normalized * 1.25f + Vector3.Cross(Vector3.up, back.normalized) * 0.3f, target);
                hose.enabled = true;
            }
            LayHose();
            if (!crew[0].IsThere) return;
            _sprayed += seconds;
            float strength = Mathf.Clamp01(1f - (_sprayed - 2f) / SpraySeconds);
            crew[0].Spray(target + Vector3.down * 0.1f, true);
            fire.Water = Mathf.Clamp01((_sprayed - 0.5f) / 1.5f);
            fire.Set(strength);
            if (strength > 0f) return;
            if (_sprayed < SpraySeconds + 5f) return; // on refroidit encore le moteur
            crew[0].Spray(Vector3.zero, false);
            if (Vector3.Distance(target, _town.PlayerPosition) < Told) _game.Notifications.Post("Les pompiers ont éteint le feu. La route rouvre dans un instant.");
            Go(Step.Checking);
        }

        /// <summary>Place du lancier : à bonne distance du feu, accessible depuis le camion et sans rien devant l'eau.</summary>
        private Vector3 ChooseSpot(Vector3 target)
        {
            Vector3 door = engine.Door(0), best = target + Vector3.ProjectOnPlane(door - target, Vector3.up).normalized * FireDistance;
            float least = float.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, spot = target + way * FireDistance;
                if (!TryGround(spot, out float ground) || Mathf.Abs(ground - target.y) > 2f) continue;
                spot.y = ground;
                float cost = Vector3.Distance(spot, door);
                if (Physics.CheckCapsule(spot + Vector3.up * 0.5f, spot + Vector3.up * 1.4f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) cost += 60f;
                if (IsBlocked(door, spot)) cost += 25f;
                if (IsBlocked(spot, target + way * 1.6f)) cost += 15f;
                if (cost < least) (least, best) = (cost, spot);
            }
            return best;
        }

        private static bool IsBlocked(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            way.y = 0f;
            Vector3 low = new Vector3(from.x, Mathf.Max(from.y, to.y) + 0.6f, from.z);
            return Physics.CapsuleCast(low, low + Vector3.up * 0.7f, 0.25f, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Le tuyau descend du camion, court sur la route en ondulant et remonte à la lance.</summary>
        private void LayHose()
        {
            if (!hose.enabled) return;
            Vector3 from = engine.Outlet.position, to = crew[0].Grip, across = Vector3.Cross(Vector3.up, to - from).normalized;
            int last = hose.positionCount - 1;
            float length = Vector3.Distance(from, to);
            for (int i = 0; i <= last; i++)
            {
                float share = i / (float)last, slack = Mathf.Sin(share * Mathf.PI);
                Vector3 at = Vector3.Lerp(from, to, share) + across * (slack * Mathf.Sin(share * 9f) * Mathf.Min(1.1f, length * 0.12f));
                float ground = TryGround(at, out float height) ? height + 0.04f : at.y;
                float lift = Mathf.Max(1f - Mathf.Clamp01(share * length / 1.3f), 1f - Mathf.Clamp01((1f - share) * length / 1.5f));
                at.y = Mathf.Lerp(ground, share < 0.5f ? from.y : to.y, lift * lift * (3f - 2f * lift));
                hose.SetPosition(i, at);
            }
        }

        private void PackUp()
        {
            for (int i = 0; i < crew.Length; i++) crew[i].GoTo(engine.Door(i), engine.transform.position);
            Go(Step.Leaving);
        }

        private void Leave()
        {
            bool isEmpty = true;
            foreach (Firefighter man in crew)
            {
                if (man.IsOut && (man.IsThere || _time > 14f)) man.GetIn();
                isEmpty &= !man.IsOut;
            }
            if (!isEmpty) return;
            hose.enabled = false;
            // Les épaves disparaissent dès qu'on ne les regarde plus ; sinon elles repartent au pas.
            bool isHidden = true;
            foreach (TrafficCar car in _wrecks) isHidden &= !IsSeen(car.transform.position);
            if (!isHidden && _time < 28f) return;
            if (isHidden) fire.Clear();
            foreach (TrafficCar car in _wrecks)
                if (isHidden) car.Retire();
                else car.Release();
            _wrecks.Clear();
            engine.GoHome();
            Go(Step.Clearing);
        }

        private bool IsSeen(Vector3 at)
        {
            Camera view = Camera.main;
            if (view == null) return false;
            Vector3 towards = at - view.transform.position;
            return towards.magnitude < Unseen * 0.5f || Vector3.Angle(view.transform.forward, towards) < 62f && towards.magnitude < Unseen * 4f;
        }

        /// <summary>Tout s'arrête proprement, sans pompiers.</summary>
        private void Finish()
        {
            foreach (Firefighter man in crew) man.GetIn();
            hose.enabled = false;
            fire.Clear();
            foreach (TrafficCar car in _wrecks) car.Release();
            _wrecks.Clear();
            if (engine.IsOut) engine.GoHome();
            Go(Step.Clearing);
        }
    }
}
