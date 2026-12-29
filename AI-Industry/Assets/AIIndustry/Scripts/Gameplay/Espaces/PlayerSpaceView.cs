using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Racine d'un local (la chambre, le garage...). Elle recense les appareils placés dans la scène
    /// et les relie aux données de leur propriétaire.
    /// </summary>
    public sealed class PlayerSpaceView : MonoBehaviour
    {
        [SerializeField] private Premises premises;
        [Tooltip("Nom affiché à l'écran.")]
        [SerializeField] private string displayName = "Chambre";
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Place de stationnement devant le local, où arrive le véhicule.")]
        [SerializeField] private Transform parkingSpot;
        [Tooltip("Aux îles : place du bateau, au bout du ponton. Vide ailleurs.")]
        [SerializeField] private Transform mooringSpot;
        [Tooltip("Dimensions intérieures, centrées sur cet objet au sol.")]
        [SerializeField] private Vector3 interiorSize = new Vector3(4.4f, 2.5f, 3.8f);

        [Tooltip("Où les déménageurs posent les PC, dans l'ordre.")]
        [SerializeField] private Transform[] computerSpots = System.Array.Empty<Transform>();
        [Tooltip("Où ils posent les serveurs, au rez-de-chaussée.")]
        [SerializeField] private Transform[] serverSpots = System.Array.Empty<Transform>();
        [Tooltip("Emplacements du quai, où arrivent les baies commandées.")]
        [SerializeField] private Transform[] docks = System.Array.Empty<Transform>();
        [Tooltip("Ce qui n'existe que si le joueur habite ici : intérieur, livraisons, camionnettes.")]
        [SerializeField] private GameObject occupied;
        [Tooltip("Bâtiment fermé, vu de la rue, quand personne n'y habite.")]
        [SerializeField] private GameObject vacant;
        [Tooltip("Lumières de dehors, allumées par le ciel quand la nuit tombe.")]
        [SerializeField] private Light[] nightLights = System.Array.Empty<Light>();
        [Tooltip("Emprise des toits, dans le repère de cet objet : il n'y pleut pas.")]
        [SerializeField] private Bounds[] roofs = System.Array.Empty<Bounds>();
        [Tooltip("Hauteur du second étage, plein et desservi par l'ascenseur. 0 s'il n'y en a pas.")]
        [SerializeField] private float topFloor;

        /// <summary>Distance entre le milieu d'un terrain et le mur de façade.</summary>
        public const float FrontWall = -1.9f;

        private readonly Dictionary<string, DeviceView> _devices = new Dictionary<string, DeviceView>();
        private IGameGateway _gateway;
        private PlayerId _owner;
        private Func<PlayerId, Transform> _handsOf;
        private IReadOnlyPlayerAccess _access;
        private HardwareInteractable[] _hardware = System.Array.Empty<HardwareInteractable>();

        public string DisplayName => displayName;
        public Transform SpawnPoint => spawnPoint;
        public Transform ParkingSpot => parkingSpot;

        /// <summary>Où attend le bateau du joueur, ou null loin de la mer.</summary>
        public Transform MooringSpot => mooringSpot;
        public Premises Premises => premises;
        public Light[] NightLights => nightLights;

        /// <summary>Emprise des toits dans la scène.</summary>
        public IEnumerable<Bounds> Roofs => roofs.Select(roof => new Bounds(transform.TransformPoint(roof.center), roof.size)); // tournés de 0 ou 180 degrés

        /// <summary>Appelé par l'éditeur quand il construit le bâtiment.</summary>
        public void DefineRoofs(Bounds[] bounds) => roofs = bounds;

        /// <summary>Pose le bâtiment sur un terrain de la rue. Toutes les façades s'alignent à la même distance de la route.</summary>
        public void PlaceOn(Vector3 plot, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(plot + turn * new Vector3(0f, 0f, interiorSize.z / 2f + FrontWall), turn);
        }

        /// <summary>Surface au sol en mètres carrés, étage compris.</summary>
        public int Area => Mathf.RoundToInt(interiorSize.x * interiorSize.z + (Layout.Upper is UpperFloor upper ? interiorSize.x * (interiorSize.z / 2f - (float)upper.Edge) + RoomArea(upper) : 0f) + (Layout.Top != null ? interiorSize.x * interiorSize.z : 0f));

        private float RoomArea(UpperFloor upper) => Mathf.Max(0f, interiorSize.x / 2f - (float)upper.RoomX) * ((float)upper.Edge + interiorSize.z / 2f);

        /// <summary>PC montés par le joueur, posés où il veut.</summary>
        public MachinesView Machines { get; private set; }

        /// <summary>Coffre du véhicule sorti par le propriétaire, ou null.</summary>
        public VehicleTrunk Trunk { get; set; }

        /// <summary>Ascenseur, ou null.</summary>
        public ElevatorView Elevator => _elevator != null ? _elevator : _elevator = GetComponentInChildren<ElevatorView>(true);
        private ElevatorView _elevator;

        /// <summary>Bruit du mobilier : ascenseur, portes des vitrines.</summary>
        public event System.Action<SoundId, Vector3> SoundEmitted;

        public void EmitSound(SoundId sound, Vector3 position) => SoundEmitted?.Invoke(sound, position);

        /// <summary>Vitrines, posées ou non.</summary>
        public IReadOnlyList<ShowcaseView> Showcases { get; private set; } = System.Array.Empty<ShowcaseView>();

        /// <summary>Atelier et son équipe, ou null.</summary>
        public WorkshopView Workshop { get; private set; }

        /// <summary>Chariot élévateur, ou null si ce local n'en a pas.</summary>
        public ForkliftView Forklift { get; private set; }

        /// <summary>Peintures, sols et lumières choisis par le joueur.</summary>
        public StyleView Style { get; private set; }

        /// <summary>Caméra de l'application qui permet de les choisir.</summary>
        public StylePreview Preview { get; private set; }

        /// <summary>Mains du joueur, où s'accroche ce qu'il porte.</summary>
        public Transform Hands { get; private set; }

        /// <summary>Limites et prises, telles que la partie les connaît.</summary>
        public SpaceLayout Layout { get; private set; }

        /// <summary>Vrai si ce point est à l'intérieur du local.</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= interiorSize.x / 2f && Mathf.Abs(local.z) <= interiorSize.z / 2f && local.y < interiorSize.y && local.y > -0.5f;
        }

        public bool TryGetDevice(string deviceId, out DeviceView device) => _devices.TryGetValue(deviceId, out device);

        public SocketView Socket(string socketId) => System.Array.Find(GetComponentsInChildren<SocketView>(true), socket => socket.SocketId == socketId);

        /// <summary>Montre le local habité, ou le bâtiment fermé.</summary>
        public void SetOccupied(bool isOccupied)
        {
            occupied.SetActive(isOccupied);
            vacant.SetActive(!isOccupied);
        }

        /// <summary>Décrit ce local à la partie : ses appareils, ses dimensions et ses prises.</summary>
        public PremisesSite CreateSite() =>
            new PremisesSite(premises, GetComponentsInChildren<DeviceView>(true).Select(device => device.CreateDefinition()).ToArray(), CreateLayout());

        private SpaceLayout CreateLayout()
        {
            SocketDefinition[] sockets = GetComponentsInChildren<SocketView>(true).Where(socket => !(socket is PowerStripView)).Select(socket => socket.CreateDefinition(transform)).ToArray();
            UpperFloorView upper = GetComponentInChildren<UpperFloorView>(true);
            return Layout = new SpaceLayout(interiorSize.x, interiorSize.z, sockets, Placements(computerSpots), upper != null ? upper.CreateDefinition() : null, Placements(serverSpots), Placements(docks),
                topFloor > 0f ? UpperFloor.Full(topFloor) : null, Elevator != null ? Elevator.CreateDefinition(transform) : null,
                GetComponentsInChildren<ShowcaseView>(true).Select(showcase => showcase.CreateDefinition(this)).ToArray());
        }

        private Placement[] Placements(Transform[] spots) => spots.Select(spot => ToPlacement(spot.position, spot.eulerAngles.y)).ToArray();

        /// <summary>Hauteur, dans la scène, du sol de l'étage où se trouve ce point.</summary>
        public float FloorUnder(Vector3 point) => transform.position.y + (float)Layout.FloorAt(transform.InverseTransformPoint(point).y);

        /// <summary>Convertit un endroit de la scène dans le repère du local.</summary>
        public Placement ToPlacement(Vector3 position, float yaw)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return new Placement(local.x, local.y, local.z, Mathf.Repeat(yaw - transform.eulerAngles.y, 360f));
        }

        public void Apply(Placement placement, Transform target) => target.SetPositionAndRotation(
            transform.TransformPoint(new Vector3((float)placement.X, (float)placement.Y, (float)placement.Z)), transform.rotation * Quaternion.Euler(0f, (float)placement.Yaw, 0f));

        /// <param name="hands">Mains du propriétaire, où s'accrochent les PC portés.</param>
        /// <param name="handsOf">Mains des autres joueurs, qui peuvent aider ici.</param>
        public void Bind(PlayerId owner, IGameGateway gateway, NotificationChannel notifications, ScreenChannel screens, Transform hands, Func<PlayerId, Transform> handsOf = null)
        {
            Unbind();
            if (!gateway.TryGetProfile(owner, out IReadOnlyPlayerProfile profile))
            {
                Debug.LogError($"Impossible de relier « {displayName} » : {owner} n'est pas dans la partie.", this);
                return;
            }

            _owner = owner;
            _gateway = gateway;
            foreach (DeviceView device in GetComponentsInChildren<DeviceView>(true))
            {
                _devices.Add(device.DeviceId, device);
                if (profile.Space.TryGetDevice(device.DeviceId, out DeviceState state)) device.Bind(owner, state);
            }
            foreach (InfoInteractable info in GetComponentsInChildren<InfoInteractable>(true)) info.Initialize(notifications);
            _hardware = GetComponentsInChildren<HardwareInteractable>(true);
            Machines = GetComponentInChildren<MachinesView>(true);
            Hands = ActingHands = hands;
            _handsOf = handsOf;
            _access = profile.Access;
            var context = new SpaceContext(owner, profile, gateway, notifications, screens, this);
            Forklift = GetComponentInChildren<ForkliftView>(true);
            foreach (HardwareInteractable item in _hardware) item.Bind(context);
            if (Forklift != null) Forklift.Bind(context);
            foreach (EnergyView item in GetComponentsInChildren<EnergyView>(true)) item.Bind(context);
            StatueView statue = GetComponentInChildren<StatueView>(true);
            if (statue != null) statue.Bind(context);
            Workshop = GetComponentInChildren<WorkshopView>(true);
            if (Workshop != null) Workshop.Bind(context);
            Showcases = GetComponentsInChildren<ShowcaseView>(true);
            foreach (ShowcaseView showcase in Showcases) showcase.Bind(context);
            if (Elevator != null) Elevator.SoundEmitted += EmitSound;
            Style = GetComponent<StyleView>();
            Style.Bind(context);
            Preview = GetComponentInChildren<StylePreview>(true);
            _gateway.DeviceChanged += OnDeviceChanged;
            _gateway.HardwareChanged += OnHardwareChanged;
            _gateway.EnergyChanged += OnEnergyChanged;
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (_gateway != null)
            {
                _gateway.DeviceChanged -= OnDeviceChanged;
                _gateway.HardwareChanged -= OnHardwareChanged;
                _gateway.EnergyChanged -= OnEnergyChanged;
            }
            if (_elevator != null) _elevator.SoundEmitted -= EmitSound;
            _gateway = null;
            _devices.Clear();
        }

        private void OnDeviceChanged(DeviceChanged change)
        {
            if (change.Owner == _owner && _devices.TryGetValue(change.DeviceId, out DeviceView device))
                device.ApplyState(change.State);
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            // Après un déménagement, le matériel n'est plus ici : cette vue va être remplacée par celle du nouveau local.
            if (change.Owner != _owner || change.Change == HardwareChange.Moved) return;
            ActingHands = HandsOf(change.By);
            RefreshHardware();
        }

        /// <summary>Mains de ce joueur, ou null si on ne le voit pas. Null ou le propriétaire : celles de la maison.</summary>
        public Transform HandsOf(PlayerId? holder) => holder == null || holder == _owner ? Hands : _handsOf?.Invoke(holder.Value);

        /// <summary>Mains qui viennent de faire le dernier geste : les pièces en partent.</summary>
        public Transform ActingHands { get; private set; }

        /// <summary>Passerelle à utiliser pour agir ici : chez un ami, tout est demandé en son nom.</summary>
        public IGameGateway Gateway => _gateway;

        /// <summary>Vrai si le joueur de cet ordinateur peut toucher au matériel d'ici.</summary>
        public bool AllowsHelp => _gateway != null && _access.AllowsHelp(_gateway.LocalPlayer);

        private void OnEnergyChanged(EnergyChanged change)
        {
            if (change.Owner == _owner && change.Change == EnergyChange.SocketAdded) RefreshHardware();
        }

        public EquipmentView Equipment(string deviceId) => _devices.TryGetValue(deviceId, out DeviceView device) ? device.GetComponent<EquipmentView>() : null;

        private void RefreshHardware()
        {
            foreach (HardwareInteractable item in _hardware) item.Refresh();
            if (Forklift != null) Forklift.Refresh();
        }
    }
}
