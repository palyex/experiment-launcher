using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Atelier : il montre l'équipe et l'avancée des commandes confiées. Les règles sont dans PlayerStaff ;
    /// ici, un monteur travaille à son établi, et un livreur prend le PC sur l'étagère puis part par l'ascenseur.
    /// </summary>
    public sealed class WorkshopView : MonoBehaviour
    {
        /// <summary>Temps que prend un livreur pour quitter l'atelier, puis pour y revenir.</summary>
        private const float LeaveSeconds = 26f, ReturnSeconds = 4f, LiftPatience = 14f, BenchWidth = 1.2f;

        [SerializeField] private EmployeeView employee;
        [SerializeField] private ProductModelLibrary models;
        [Tooltip("Dessus de chaque établi, face au monteur (-Z).")]
        [SerializeField] private Transform[] benches = Array.Empty<Transform>();
        [Tooltip("Où se tient chaque monteur.")]
        [SerializeField] private Transform[] builderSpots = Array.Empty<Transform>();
        [Tooltip("Où attend chaque livreur.")]
        [SerializeField] private Transform[] courierSpots = Array.Empty<Transform>();
        [Tooltip("Où se tient chacun dans les bureaux : les commerciaux d'abord, puis les ingénieurs.")]
        [SerializeField] private Transform[] deskSpots = Array.Empty<Transform>();
        [SerializeField] private int sellers;
        [Tooltip("Places des PC terminés sur l'étagère.")]
        [SerializeField] private Transform[] shelf = Array.Empty<Transform>();
        [Tooltip("Où l'on prend un PC sur l'étagère.")]
        [SerializeField] private Transform pickUp;
        [Tooltip("Chemin du livreur jusqu'à la porte de l'ascenseur.")]
        [SerializeField] private Transform[] exit = Array.Empty<Transform>();
        [Tooltip("Où il se tient dans la cabine.")]
        [SerializeField] private Transform cabin;

        private readonly Dictionary<string, EmployeeView> _team = new Dictionary<string, EmployeeView>();
        private readonly Dictionary<string, BenchPc> _computers = new Dictionary<string, BenchPc>();
        private readonly Dictionary<string, int> _places = new Dictionary<string, int>(), _legs = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _waits = new Dictionary<string, float>();
        private SpaceContext _context;
        private PlayerMotor _player;

        public IReadOnlyCollection<EmployeeView> Team => _team.Values;
        public IReadOnlyCollection<BenchPc> Computers => _computers.Values;
        public Vector3 PlayerPosition => _player != null ? _player.transform.position : transform.position;
        private IReadOnlyPlayerStaff Staff => _context.Profile.Staff;

        public EmployeeView Find(string employeeId) => _team.TryGetValue(employeeId, out EmployeeView view) ? view : null;

        public void Bind(SpaceContext context)
        {
            Unbind();
            _context = context;
            _context.Gateway.StaffChanged += OnStaffChanged;
            Refresh();
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (_context != null) _context.Gateway.StaffChanged -= OnStaffChanged;
            _context = null;
            foreach (EmployeeView view in _team.Values) if (view != null) Destroy(view.gameObject);
            foreach (BenchPc computer in _computers.Values) if (computer != null) Destroy(computer.gameObject);
            _team.Clear();
            _computers.Clear();
            _places.Clear();
            _legs.Clear();
            _waits.Clear();
        }

        private void OnStaffChanged(StaffChanged change)
        {
            if (change.Owner == _context.Owner) Refresh();
        }

        public void Say(EmployeeView view)
        {
            IReadOnlyWorkshopJob job = Staff.JobOf(view.Definition.Id);
            bool isWaiting = Staff.Jobs.Any(item => item.NeedsMoney);
            string text = job != null ? $"C'est pour {job.Customer.Name}. J'en suis à {Mathf.FloorToInt((float)job.Progress * 100f)} %."
                : view.Definition.Role == StaffRole.Seller ? $"Grâce à moi, chaque vente rapporte {view.Definition.Boost} % de plus."
                : view.Definition.Role == StaffRole.Engineer ? $"J'améliore votre IA : elle rapporte {view.Definition.Boost} % de plus."
                : view.Definition.Role == StaffRole.Builder && isWaiting ? "Il me faut les pièces, mais le compte est à sec."
                : Staff.Jobs.Count == 0 ? "Rien à faire pour l'instant. Confiez-moi une commande dans l'application Équipe." : view.Definition.Motto;
            _context.Notifications.Post($"{view.Definition.Name} : « {text} »");
        }

        /// <summary>Recrée ce qui manque et enlève ce qui n'a plus lieu d'être.</summary>
        private void Refresh()
        {
            foreach (string gone in _team.Keys.Where(id => Staff.Team.All(item => item.Definition.Id != id)).ToArray())
            {
                Destroy(_team[gone].gameObject);
                _team.Remove(gone);
                _places.Remove(gone);
                _legs.Remove(gone);
                _waits.Remove(gone);
            }
            foreach (IReadOnlyEmployee member in Staff.Team)
            {
                EmployeeDefinition who = member.Definition;
                if (_team.ContainsKey(who.Id)) continue;
                Transform[] spots = SpotsOf(who.Role);
                int place = Enumerable.Range(0, spots.Length).First(i => _team.Values.All(other => other.Definition.Role != who.Role || _places[other.Definition.Id] != i));
                EmployeeView view = Instantiate(employee, transform);
                view.name = "Employe_" + who.Id;
                view.Initialize(who, this);
                view.PlaceAt(spots[place].position, spots[place].rotation);
                _team[who.Id] = view;
                _places[who.Id] = place;
            }
            foreach (string gone in _computers.Keys.Where(id => Staff.JobFor(id) == null || Staff.JobFor(id).Stage == JobStage.Waiting).ToArray())
            {
                Destroy(_computers[gone].gameObject);
                _computers.Remove(gone);
            }
            foreach (IReadOnlyWorkshopJob job in Staff.Jobs)
            {
                if (job.Stage == JobStage.Waiting || _computers.ContainsKey(job.Customer.Id)) continue;
                var computer = new GameObject("PC_" + job.Customer.Id).AddComponent<BenchPc>();
                computer.transform.SetParent(transform, false);
                computer.Create(models, KitFor(job.Compute).Products.ToArray(), BenchWidth);
                computer.Show(job.Stage == JobStage.Building ? (float)job.Progress : 1f, false);
                _computers[job.Customer.Id] = computer;
            }
        }

        /// <summary>D'où filmer l'atelier pour l'ordinateur : en hauteur, au-dessus de l'étagère.</summary>
        public (Vector3 Position, Quaternion Rotation) Viewpoint
        {
            get
            {
                Vector3 from = pickUp.position + pickUp.right * -1.1f + Vector3.up * 2.35f, to = benches[0].position + pickUp.forward * 0.5f;
                return (from, Quaternion.LookRotation(to - from));
            }
        }

        /// <summary>Étape où le livreur est parti : après l'attente devant l'ascenseur, puis la cabine.</summary>
        private int Gone => exit.Length + 3;

        /// <summary>Il appelle l'ascenseur, y entre et descend. S'il est pris trop longtemps, il passe par l'escalier.</summary>
        private void TakeLift(string id, int leg, bool isThere, float seconds)
        {
            ElevatorView lift = _context.Space.Elevator;
            int floor = _context.Space.Layout.Storey(_context.Space.transform.InverseTransformPoint(cabin.position).y);
            _waits[id] += seconds;
            bool isHere = lift != null && lift.Floor == floor && lift.IsOpen && !lift.IsMoving;
            if (leg == exit.Length + 1)
            {
                if (isHere) _legs[id] = leg + 1;
                else if (lift == null || _waits[id] > LiftPatience) _legs[id] = Gone;
                else if (lift.IsOpen && lift.Target == lift.Floor) lift.Go(floor);
            }
            else if (!isHere) _legs[id] = Gone; // les portes se ferment sur lui
            else if (isThere) lift.Go(0);
        }

        private Transform[] SpotsOf(StaffRole role) => role == StaffRole.Builder ? builderSpots : role == StaffRole.Courier ? courierSpots
            : role == StaffRole.Seller ? deskSpots.Take(sellers).ToArray() : deskSpots.Skip(sellers).ToArray();

        /// <summary>Kit dont la commande est issue, ou le plus proche en puissance.</summary>
        private static ProductKit KitFor(int compute) => ProductKit.All.OrderBy(kit => Mathf.Abs(OrderCatalog.Compute(kit) - compute)).First();

        private void Update()
        {
            if (_context == null) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerMotor>();
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (EmployeeView view in _team.Values)
            {
                IReadOnlyWorkshopJob job = Staff.JobOf(view.Definition.Id);
                if (view.Definition.Role == StaffRole.Builder) Build(view, job, seconds);
                else if (view.Definition.Role == StaffRole.Courier) Deliver(view, job, seconds);
                else Work(view, seconds);
            }
            int place = 0;
            foreach (IReadOnlyWorkshopJob job in Staff.Jobs)
                if (job.Stage == JobStage.Ready && _computers.TryGetValue(job.Customer.Id, out BenchPc computer))
                {
                    computer.gameObject.SetActive(place < shelf.Length);
                    if (place < shelf.Length) computer.transform.SetPositionAndRotation(shelf[place].position, shelf[place].rotation);
                    computer.Show(1f, true);
                    place++;
                }
        }

        private void Build(EmployeeView view, IReadOnlyWorkshopJob job, float seconds)
        {
            int place = _places[view.Definition.Id];
            bool isThere = view.WalkTo(builderSpots[place].position, builderSpots[place].rotation, seconds);
            view.Animate(job != null && isThere, false, seconds);
            if (job == null || !_computers.TryGetValue(job.Customer.Id, out BenchPc computer)) return;
            computer.gameObject.SetActive(true);
            computer.transform.SetPositionAndRotation(benches[place].position, benches[place].rotation);
            computer.Show((float)job.Progress, true);
        }

        /// <summary>Commercial ou ingénieur : il travaille debout, à son bureau.</summary>
        private void Work(EmployeeView view, float seconds)
        {
            Transform desk = SpotsOf(view.Definition.Role)[_places[view.Definition.Id]];
            view.Animate(view.WalkTo(desk.position, desk.rotation, seconds), false, seconds);
        }

        private void Deliver(EmployeeView view, IReadOnlyWorkshopJob job, float seconds)
        {
            string id = view.Definition.Id;
            Transform home = courierSpots[_places[id]];
            BenchPc computer = null;
            if (job != null) _computers.TryGetValue(job.Customer.Id, out computer);
            if (job == null)
            {
                // Il rentre par où il est sorti.
                if (_legs.Remove(id)) view.PlaceAt(exit[exit.Length - 1].position, exit[exit.Length - 1].rotation);
                view.SetVisible(true);
                view.WalkTo(home.position, home.rotation, seconds);
                view.Animate(false, false, seconds);
                return;
            }
            float done = (float)(StaffCatalog.DeliverySeconds / view.Definition.Speed - job.SecondsLeft);
            if (!_legs.ContainsKey(id))
            {
                _legs[id] = done > LeaveSeconds ? Gone : 0;
                _waits[id] = 0f;
            }
            int leg = _legs[id];
            bool isGone = leg >= Gone || done > LeaveSeconds + ReturnSeconds;
            view.SetVisible(!isGone);
            if (computer != null) computer.gameObject.SetActive(!isGone);
            if (isGone) return;
            Transform goal = leg == 0 ? pickUp : leg <= exit.Length ? exit[leg - 1] : leg == exit.Length + 1 ? exit[exit.Length - 1] : cabin;
            bool isThere = view.WalkTo(goal.position, goal.rotation, seconds);
            if (leg <= exit.Length && isThere) _legs[id] = leg + 1;
            else if (leg > exit.Length) TakeLift(id, leg, isThere, seconds);
            view.Animate(false, leg > 0, seconds);
            if (computer == null) return;
            if (leg > 0) computer.transform.SetPositionAndRotation(view.Hands.position - Vector3.up * computer.Size.y * 0.5f, view.Hands.rotation);
            else computer.transform.SetPositionAndRotation(shelf[0].position, shelf[0].rotation);
        }
    }
}
