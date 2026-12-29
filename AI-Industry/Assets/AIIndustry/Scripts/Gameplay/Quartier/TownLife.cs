using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// La vie du quartier : voitures qui circulent et habitants qui se promènent. C'est un décor animé, calculé par chaque
    /// ordinateur : à plusieurs, deux joueurs ne voient pas les mêmes passants.
    /// </summary>
    public sealed class TownLife : MonoBehaviour
    {
        /// <summary>Hauteurs de la chaussée et du trottoir, comme dans OutsideBuilder.</summary>
        public const float RoadY = -0.17f, WalkY = -0.06f;

        private struct Obstacle
        {
            public Vector2 At;
            public float Radius;
            public bool IsPlayer;
            public TrafficCar Car;
            public object Engine;
        }

        [SerializeField] private TrafficCar[] cars = Array.Empty<TrafficCar>();
        [SerializeField] private Passerby[] people = Array.Empty<Passerby>();
        [SerializeField] private BoomGate[] gates = Array.Empty<BoomGate>();
        [Tooltip("À la montagne : milieu de la route en colimaçon. Vide en ville.")]
        [SerializeField] private Vector3[] road = Array.Empty<Vector3>();
        [Tooltip("À la montagne : neige sur les routes. Vide en ville.")]
        [SerializeField] private SnowyRoads snow;
        [SerializeField] private SnowPlough[] ploughs = Array.Empty<SnowPlough>();

        [SerializeField] private Region region;
        [Tooltip("De temps en temps, deux voitures se heurtent et les pompiers arrivent.")]
        [SerializeField] private RoadAccident accident;

        private readonly List<Obstacle> _obstacles = new List<Obstacle>();
        private TrafficCar[] _inJunction;
        private bool[] _wanted;
        private LocalGame _game;
        private SkyView _sky;
        private ServiceVan[] _vans = Array.Empty<ServiceVan>();
        private float _honk, _search;

        /// <summary>Les tests automatiques qui n'en ont pas besoin gardent une rue vide.</summary>
        public static bool IsEnabled { get; set; } = true;

        public IReadOnlyList<TrafficCar> Cars => cars;
        public IReadOnlyList<Passerby> People => people;
        public IReadOnlyList<BoomGate> Gates => gates;
        public IReadOnlyList<SnowPlough> Ploughs => ploughs;
        public SnowyRoads Snow => snow;
        public RoadAccident Accident => accident;

        /// <summary>Neige fraîche sur la route à cet endroit, de 0 (dégagée) à 1.</summary>
        public float SnowAt(Vector3 place) => snow != null && IsEnabled ? snow.DepthAt(place) : 0f;

        /// <summary>Routes de cette région.</summary>
        public TrafficPlan Plan { get; private set; }

        /// <summary>Allure de tout le monde, de 0 à 1.</summary>
        public float Pace => snow != null ? snow.Pace : 1f;
        public bool IsNight => _sky.AreLampsLit;
        public Vector3 PlayerPosition => _game.Player.transform.position;

        public void Initialize(LocalGame game, SkyView sky)
        {
            _game = game;
            _sky = sky;
            Plan = region == Region.Islands ? IslandsPlan.CreateTraffic() : road.Length > 0 ? ValleyPlan.Create(road) : TownPlan.Traffic;
            _inJunction = new TrafficCar[Plan.Junctions.Length];
            _wanted = new bool[Plan.Crossings.Length];
            if (snow != null) snow.Initialize(sky, game.Notifications, Plan);
            foreach (SnowPlough plough in ploughs) plough.gameObject.SetActive(IsEnabled);
            foreach (TrafficCar car in cars) car.gameObject.SetActive(IsEnabled);
            foreach (Passerby person in people) person.gameObject.SetActive(IsEnabled);
            if (!IsEnabled) return;
            foreach (TrafficCar car in cars) sky.Follow(car.GetComponentsInChildren<MeshRenderer>(true));
            foreach (SnowPlough plough in ploughs)
            {
                sky.Follow(plough.GetComponentsInChildren<MeshRenderer>(true));
                plough.Initialize(this, snow);
            }
            for (int i = 0; i < cars.Length; i++)
            {
                TrafficRoute route = Plan.Routes[i % Plan.Routes.Length];
                cars[i].Initialize(this);
                cars[i].Begin(route, StartPlace(i, route));
            }
            if (accident != null) accident.Initialize(this, game, sky);
            int seed = Environment.TickCount & 0xffff;
            for (int i = 0; i < people.Length; i++) people[i].Initialize(this, game.Notifications, seed + i);
        }

        /// <summary>Départ étalé le long du trajet, loin des autres et hors des carrefours.</summary>
        private float StartPlace(int index, TrafficRoute route)
        {
            for (float at = 20f + index * 23f; at < route.Length - 20f; at += 5f)
            {
                Vector2 place = route.At(at);
                bool isFree = true;
                foreach (Rect zone in Plan.Junctions) isFree &= (zone.center - place).magnitude > 18f;
                foreach (Rect zone in Plan.Crossings) isFree &= (zone.center - place).magnitude > 9f;
                for (int i = 0; i < index; i++) isFree &= (cars[i].Route.At(cars[i].Distance) - place).magnitude > 12f;
                if (isFree) return at;
            }
            return 0f;
        }

        // ---------- Ce que demandent les voitures ----------

        /// <summary>Mètres libres devant le pare-chocs, le long du trajet.</summary>
        public float ClearAhead(TrafficCar car, float reach, out bool isPlayer)
        {
            isPlayer = false;
            const float step = 0.8f;
            for (float ahead = 0f; ahead < reach; ahead += step)
            {
                float distance = car.Distance + car.HalfLength + ahead;
                if (distance > car.Route.Length) break;
                Vector2 at = car.Route.At(distance);
                foreach (Obstacle item in _obstacles)
                {
                    if (item.Car == car || (item.At - at).sqrMagnitude > (item.Radius + 1.02f) * (item.Radius + 1.02f)) continue;
                    // On ne freine pas pour ce qui est déjà à côté ou derrière soi.
                    if (Vector2.Dot(item.At - at, car.Route.Direction(distance)) < -0.35f) continue;
                    isPlayer = item.IsPlayer;
                    return ahead;
                }
            }
            return float.MaxValue;
        }

        /// <summary>Mètres libres devant un engin qui roule à côté de sa voie.</summary>
        /// <param name="side">Mètres vers la droite du trajet. Négatif : vers la gauche.</param>
        /// <param name="from">Début de la zone regardée, le long du trajet.</param>
        internal float ClearBeside(TrafficRoute route, float from, float side, float width, float reach, object self)
        {
            for (float ahead = 0f; ahead < reach && from + ahead < route.Length; ahead += 0.8f)
            {
                Vector2 way = route.Direction(from + ahead), at = route.At(from + ahead) + new Vector2(way.y, -way.x) * side;
                foreach (Obstacle item in _obstacles)
                    if (item.Engine != self && (item.At - at).sqrMagnitude < (item.Radius + width) * (item.Radius + width)) return ahead;
            }
            return float.MaxValue;
        }

        public bool TryEnter(int junction, TrafficCar car)
        {
            if (_inJunction[junction] == null) _inJunction[junction] = car;
            return _inJunction[junction] == car;
        }

        public void Leave(int junction, TrafficCar car)
        {
            if (_inJunction[junction] == car) _inJunction[junction] = null;
        }

        /// <summary>Quelqu'un attend au passage piéton, ou le traverse.</summary>
        public bool IsWanted(int crossing) => _wanted[crossing];

        // ---------- Ce que demandent les passants ----------

        public bool CanCross(int crossing)
        {
            foreach (TrafficCar car in cars)
                if (!car.LetsCross(crossing)) return false;
            foreach (SnowPlough plough in ploughs)
                if (!plough.Car.IsAway && !plough.Car.LetsCross(crossing)) return false;
            Vector2 middle = Plan.Crossings[crossing].center;
            if (accident != null && accident.Engine.IsOut && (Flat(accident.Engine.transform.position) - middle).sqrMagnitude < 16f * 16f) return false;
            foreach (ServiceVan van in _vans)
                if (van != null && van.IsVisible && (Flat(van.transform.position) - middle).sqrMagnitude < 13f * 13f) return false;
            VehicleView mine = _game.Player.Driver.Vehicle;
            return mine == null || Mathf.Abs(mine.Speed) < 0.5f || (Flat(mine.transform.position) - middle).sqrMagnitude > 18f * 18f;
        }

        /// <summary>Personne d'autre que cette voiture n'occupe cet endroit.</summary>
        public bool IsClear(Vector2 at, float radius, TrafficCar except)
        {
            foreach (Obstacle item in _obstacles)
                if (item.Car != except && (item.At - at).sqrMagnitude < (radius + item.Radius) * (radius + item.Radius)) return false;
            return true;
        }

        /// <summary>Le joueur, ou un véhicule de joueur, est juste devant.</summary>
        public bool IsInTheWay(Vector3 from, Vector3 forward)
        {
            Vector2 at = Flat(from), ahead = Flat(forward);
            foreach (Obstacle item in _obstacles)
            {
                if (!item.IsPlayer) continue;
                Vector2 towards = item.At - at;
                float front = Vector2.Dot(towards, ahead), side = Mathf.Abs(towards.x * ahead.y - towards.y * ahead.x);
                if (front > 0f && front < item.Radius + 0.75f && side < item.Radius + 0.3f) return true;
            }
            return false;
        }

        // ---------- Chaque image ----------

        private static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);

        private void Add(Vector3 position, float radius, bool isPlayer, TrafficCar car = null) => _obstacles.Add(new Obstacle { At = Flat(position), Radius = radius, IsPlayer = isPlayer, Car = car });

        /// <summary>Un véhicule compte pour trois disques, de l'avant à l'arrière.</summary>
        private void AddLong(Transform vehicle, float halfLength, float radius, bool isPlayer, TrafficCar car = null)
        {
            for (int i = -1; i <= 1; i++) Add(vehicle.position + vehicle.forward * (i * (halfLength - radius)), radius, isPlayer, car);
        }

        private Vector3? _closed;

        /// <summary>La route s'arrête là : plus aucune voiture ne passe.</summary>
        internal void Close(Vector3 at) => _closed = at;

        private void Look()
        {
            _obstacles.Clear();
            if (_closed.HasValue) Add(_closed.Value, 2.6f, false);
            if (!_game.IsAtTitle && _game.Player.Driver.Vehicle == null) Add(PlayerPosition, 0.35f, true);
            foreach (VehicleView vehicle in _game.Vehicles.All)
                if (vehicle.gameObject.activeSelf) AddLong(vehicle.transform, vehicle.Box.size.z / 2f, vehicle.Box.size.x / 2f, true);
            foreach (ServiceVan van in _vans)
                if (van != null && van.IsVisible) AddLong(van.transform, van.Current.halfLength, 0.98f, false);
            foreach (TrafficCar car in cars)
                if (!car.IsAway) AddLong(car.transform, car.HalfLength, 0.9f, false, car);
            if (accident != null && accident.Engine.IsOut)
                for (int i = -1; i <= 1; i++)
                {
                    Transform engine = accident.Engine.transform;
                    _obstacles.Add(new Obstacle { At = Flat(engine.position + engine.forward * (i * (FireEngine.HalfLength - 1.1f))), Radius = 1.1f, Engine = accident.Engine });
                }
            foreach (SnowPlough plough in ploughs)
                if (!plough.Car.IsAway) AddLong(plough.transform, plough.Car.HalfLength, 1.1f, false, plough.Car);
            Array.Clear(_wanted, 0, _wanted.Length);
            foreach (Passerby person in people)
            {
                if (person.Crossing >= 0) _wanted[person.Crossing] = true;
                if (person.IsOnRoad) Add(person.transform.position, 0.3f, false);
            }
        }

        private void Update()
        {
            if (_game == null || !IsEnabled || Time.deltaTime <= 0f) return;
            float seconds = Mathf.Min(Time.deltaTime, 0.1f);
            if ((_search -= seconds) <= 0f)
            {
                _search = 3f; // chaque base a ses camionnettes, et les joueurs vont et viennent
                _vans = FindObjectsByType<ServiceVan>(FindObjectsSortMode.None);
            }
            Look();
            _honk = Mathf.Max(0f, _honk - seconds);
            if (snow != null) Plough(seconds);
            if (snow != null)
                foreach (VehicleView vehicle in _game.Vehicles.All)
                    if (vehicle.gameObject.activeSelf && Mathf.Abs(vehicle.Speed) > 0.3f) snow.Track(vehicle.transform, vehicle.Box.size.x * 0.4f, vehicle.Box.size.z / 2f);
            foreach (TrafficCar car in cars)
            {
                car.Drive(seconds);
                if (snow != null && !car.IsAway) snow.Track(car.transform, 0.72f, 1.5f);
                if (car.IsAnnoyed && _honk <= 0f)
                {
                    _honk = 5f;
                    _game.Sounds.PlayAt(SoundId.Klaxon, car.transform.position, 0.7f, 1.1f);
                }
                if (car.Distance >= car.Route.Length - 0.6f) Restart(car);
            }
            if (accident != null) accident.Run(seconds);
            foreach (Passerby person in people) person.Walk(seconds);
            foreach (BoomGate gate in gates)
            {
                Vector2 at = Flat(gate.transform.position);
                bool open = false;
                foreach (TrafficCar car in cars) open |= (Flat(car.transform.position) - at).sqrMagnitude < 13f * 13f && Mathf.Abs(car.transform.position.z - gate.transform.position.z) < 2f;
                open |= accident != null && accident.Engine.IsOut && (Flat(accident.Engine.transform.position) - at).sqrMagnitude < 18f * 18f;
                foreach (ServiceVan van in _vans) open |= van != null && van.IsVisible && (Flat(van.transform.position) - at).sqrMagnitude < 13f * 13f;
                // Un joueur roule plus vite que les habitants : on lui ouvre de plus loin.
                foreach (VehicleView vehicle in _game.Vehicles.All) open |= vehicle.gameObject.activeSelf && vehicle.IsDriven && (Flat(vehicle.transform.position) - at).sqrMagnitude < 28f * 28f;
                open |= !_game.IsAtTitle && (Flat(PlayerPosition) - at).sqrMagnitude < 6f * 6f;
                gate.Move(open, seconds);
            }
        }

        /// <summary>Au fond du tunnel, la voiture repart pour un autre trajet dès que l'entrée est libre.</summary>
        private void Restart(TrafficCar car)
        {
            if (snow != null && snow.IsClosed || accident != null && accident.IsRoadClosed)
            {
                if (!car.IsAway) car.GoAway(); // elle attend dans le tunnel que la route rouvre
                return;
            }
            TrafficRoute route = Plan.Routes[UnityEngine.Random.Range(0, Plan.Routes.Length)];
            if (IsStartFree(car, route)) car.Begin(route, 0f);
        }

        /// <summary>Déneigeuses : elles sortent tant qu'il reste de la neige, chacune sur ses trajets.</summary>
        private void Plough(float seconds)
        {
            foreach (SnowPlough plough in ploughs)
            {
                TrafficCar car = plough.Car;
                car.Drive(seconds);
                plough.Work(seconds);
                if (!car.IsAway && car.Distance < car.Route.Length - 0.6f) continue;
                if (snow.NeedsPloughs)
                {
                    if (IsStartFree(car, plough.NextRoute(Plan))) plough.Leave(Plan);
                }
                else if (!car.IsAway) plough.Rest();
            }
        }

        private bool IsStartFree(TrafficCar car, TrafficRoute route)
        {
            foreach (SnowPlough plough in ploughs)
                if (plough.Car != car && !plough.Car.IsAway && (Flat(plough.transform.position) - route.At(0f)).sqrMagnitude < 16f * 16f) return false;
            foreach (TrafficCar other in cars)
                if (other != car && !other.IsAway && (Flat(other.transform.position) - route.At(0f)).sqrMagnitude < 14f * 14f) return false;
            foreach (Obstacle item in _obstacles)
                if (item.IsPlayer && (item.At - route.At(0f)).sqrMagnitude < 9f * 9f) return false; // un joueur est dans le tunnel
            return true;
        }
    }
}
