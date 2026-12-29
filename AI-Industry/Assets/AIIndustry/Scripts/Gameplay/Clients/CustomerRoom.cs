using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Où en est la visite chez un client.</summary>
    public enum InstallStep
    {
        /// <summary>Il n'attend rien.</summary>
        None,
        /// <summary>Le PC est à poser sur le bureau.</summary>
        Place,
        /// <summary>Il manque des câbles.</summary>
        Connect,
        /// <summary>Tout est branché, il reste à l'allumer.</summary>
        Start,
        /// <summary>Le PC démarre et l'IA s'installe.</summary>
        Wait,
        /// <summary>C'est fini : le client profite de son PC.</summary>
        Done
    }

    /// <summary>
    /// Pièce d'un client où l'on installe soi-même le PC livré : la porte s'ouvre quand on sonne, on pose le PC sur le bureau,
    /// on branche ses trois câbles, on l'allume. La pièce ne décide de rien : elle montre l'état de la commande et envoie les gestes.
    /// </summary>
    public sealed class CustomerRoom : MonoBehaviour
    {
        private const float DoorAngle = 104f, DoorSeconds = 0.8f, AnswerSeconds = 0.9f, LongestAnswer = 4f, LeaveDistance = 9f, GreetDistance = 5f, AwakeDistance = 30f, TurnSeconds = 0.9f, WorkYaw = -52f, ShowYaw = 10f;
        private static readonly Dictionary<string, CustomerRoom> s_rooms = new Dictionary<string, CustomerRoom>();

        [Tooltip("Identifiant du client dans OrderCatalog.")]
        [SerializeField] private string customerId;
        [Tooltip("Là où se pose le PC.")]
        [SerializeField] private Transform spot;
        [Tooltip("Battants de la porte, gauche puis droit. Vide si l'endroit est ouvert.")]
        [SerializeField] private Transform[] leaves = Array.Empty<Transform>();
        [SerializeField] private InstallPoint desk;
        [SerializeField] private InstallCable[] cables = Array.Empty<InstallCable>();
        [SerializeField] private CustomerResident resident;
        [SerializeField] private CustomerScreen screen;
        [Tooltip("Intérieur de la pièce, dans son repère : il n'y pleut pas.")]
        [SerializeField] private Bounds inside;

        private CustomerView _door;
        private SoundPlayer _sounds;
        private Transform _kept;
        private MachineView _machine;
        private float _answer = -1f, _swing, _turn;
        private bool _isWelcome, _isDone;

        /// <summary>Pièce de ce client sur la carte où l'on se trouve, ou null.</summary>
        public static CustomerRoom Of(string customerId) => customerId != null && s_rooms.TryGetValue(customerId, out CustomerRoom room) ? room : null;

        public string CustomerId => customerId;
        public bool HasDoor => leaves.Length > 0;

        /// <summary>Vrai si l'on peut entrer.</summary>
        public bool IsOpen => !HasDoor || _isWelcome;
        public CustomerResident Resident => resident;
        public CustomerScreen Screen => screen;
        public InstallPoint Desk => desk;
        public IReadOnlyList<InstallCable> Cables => cables;
        public NotificationChannel Notifications { get; private set; }

        /// <summary>Joueur dont on montre la commande, ou null.</summary>
        public PlayerId? Seller => _door != null ? _door.Seller : null;
        public IReadOnlyPcOrder Order => _door != null ? _door.SellerOrder : null;

        /// <summary>Nom de l'IA que l'on installe : celle du vendeur.</summary>
        public string ModelName { get; private set; } = "Votre IA";

        public InstallStep Step
        {
            get
            {
                IReadOnlyPcOrder order = Order;
                if (order == null || !order.IsAccepted) return _isDone ? InstallStep.Done : InstallStep.None;
                if (order.Installed == null) return InstallStep.Place;
                if (order.Cables != CustomerCable.All) return InstallStep.Connect;
                return order.Boot > 0 ? InstallStep.Wait : InstallStep.Start;
            }
        }

        /// <summary>Avancement du premier démarrage, de 0 à 1.</summary>
        public float Boot => Step == InstallStep.Done ? 1f : (float)(Order?.Boot ?? 0d);

        /// <summary>Vrai si le joueur de cet ordinateur a le droit d'installer ce PC.</summary>
        public bool CanAct => _door != null && _door.CanAct;

        /// <summary>Vrai s'il a un PC dans les bras.</summary>
        public bool IsCarrying => _door != null && _door.IsCarrying;

        /// <summary>Volume de la pièce dans la scène, pour la pluie et l'ambiance.</summary>
        public Bounds Inside
        {
            get
            {
                var bounds = new Bounds(transform.TransformPoint(inside.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    bounds.Encapsulate(transform.TransformPoint(inside.center + Vector3.Scale(inside.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1f))));
                return bounds;
            }
        }

        private void OnEnable() => s_rooms[customerId] = this;

        private void OnDisable()
        {
            if (s_rooms.TryGetValue(customerId, out CustomerRoom room) && room == this) s_rooms.Remove(customerId);
        }

        internal void Initialize(CustomerView door, NotificationChannel notifications, SoundPlayer sounds)
        {
            _door = door;
            _sounds = sounds;
            Notifications = notifications;
            desk.Initialize(this);
            foreach (InstallCable cable in cables) cable.Initialize(this);
            resident.Initialize(this);
            screen.Initialize(this);
        }

        /// <summary>On a sonné, et il attend un PC : il arrive.</summary>
        internal void Ring()
        {
            if (_isWelcome || _answer >= 0f) return;
            _answer = 0f;
            resident.Answer();
        }

        /// <summary>Le PC de la partie vient d'être livré : la pièce garde son modèle tant que l'on est là.</summary>
        internal void Finish()
        {
            _isDone = _isWelcome;
            if (_isDone) resident.Celebrate();
        }

        internal void Play(SoundId sound, Vector3 position, float volume = 1f) => _sounds.PlayAt(sound, position, volume);

        internal void Send(IGameCommand command) => _door.Send(command);

        /// <summary>Endroit du PC de ce joueur, ou null si la pièce montre déjà celui d'un autre.</summary>
        internal Transform SpotOf(PlayerId owner, MachineView machine)
        {
            if (Seller != owner) return null;
            if (_machine != machine)
            {
                _machine = machine;
                _turn = 0f;
                desk.Fit(machine.Size);
            }
            return spot;
        }

        /// <summary>Garde le PC posé alors que sa vue disparaît. Faux si la pièce n'en veut pas.</summary>
        internal bool Keep(MachineView machine, Transform place)
        {
            if (_machine != machine || !_isDone || !isActiveAndEnabled) return false;
            Discard();
            _kept = place;
            return true;
        }

        /// <summary>Prise du PC où va ce câble. L'avant sort du boîtier.</summary>
        internal bool TryPort(CustomerCable cable, out Pose port)
        {
            port = default;
            return _machine != null && _machine.TryPort(cable, out port);
        }

        private void Discard()
        {
            if (_kept != null) Destroy(_kept.gameObject);
            _kept = null;
        }

        private void Update()
        {
            if (_door == null) return;
            Camera eyes = Camera.main;
            Vector3 away = eyes != null ? eyes.transform.position - transform.position : Vector3.zero;
            away.y = 0f;
            bool isNear = away.sqrMagnitude < AwakeDistance * AwakeDistance;
            screen.IsNear = resident.IsNear = isNear;
            foreach (InstallCable cable in cables) cable.IsNear = isNear;
            if (_door.SellerProfile?.Lab.Model is IReadOnlyAiModel model) ModelName = model.Name;

            if (_answer >= 0f && ((_answer += Time.deltaTime) >= AnswerSeconds && resident.IsAtDoor || _answer >= LongestAnswer))
            {
                _answer = -1f;
                Open();
            }
            if (!_isWelcome && Order?.Installed != null) Open(); // on revient finir une installation
            if (!HasDoor && Step == InstallStep.Place && CanAct && away.sqrMagnitude < GreetDistance * GreetDistance) Open(); // au comptoir, on est vu de loin
            if (_isWelcome && Order?.Installed == null && away.sqrMagnitude > LeaveDistance * LeaveDistance) Close();

            float target = IsOpen ? 1f : 0f;
            if (HasDoor && _swing != target)
            {
                _swing = Mathf.MoveTowards(_swing, target, Time.deltaTime / DoorSeconds);
                float t = _swing * _swing * (3f - 2f * _swing);
                for (int i = 0; i < leaves.Length; i++) leaves[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * DoorAngle * t, 0f);
            }

            // Posé de biais, ses prises vers nous ; une fois branché, il se remet face à la pièce.
            InstallStep step = Step;
            float turned = step == InstallStep.Start || step == InstallStep.Wait || step == InstallStep.Done ? 1f : 0f;
            _turn = Mathf.MoveTowards(_turn, turned, Time.deltaTime / TurnSeconds);
            float ease = _turn * _turn * (3f - 2f * _turn);
            spot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(WorkYaw, ShowYaw, ease), 0f);
        }

        private void Open()
        {
            if (_isWelcome) return;
            _isWelcome = true;
            if (HasDoor) Play(SoundId.PorteOuvre, leaves[0].position);
            resident.Welcome();
        }

        private void Close()
        {
            _isWelcome = _isDone = false;
            if (HasDoor) Play(SoundId.PorteFerme, leaves[0].position);
            resident.Rest();
            Discard();
        }
    }
}
