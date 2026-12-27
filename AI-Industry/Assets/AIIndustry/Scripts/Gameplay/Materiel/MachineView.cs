using System;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Un PC du joueur, posé où il veut chez lui. Créé par MachinesView quand un boîtier est posé.
    /// Pendant le montage il est couché, ouvert vers le plafond ;
    /// une fois complet, son panneau se referme et il se relève. Cette vue montre l'état de la partie et ne décide de rien.
    /// Repère du châssis : X de l'arrière vers la façade, Y vers le haut, côté ouvert vers -Z.
    /// </summary>
    public sealed class MachineView : HardwareInteractable
    {
        [Serializable]
        public struct Sleeve
        {
            [Tooltip("Produit de la catégorie « gaines ». Vide = câbles d'origine.")]
            public string productId;
            public Material material;
        }

        private const float StandSeconds = 0.75f, FloorGap = 0.006f;

        [Header("Machine")]
        [Tooltip("Suit l'endroit où le PC est posé.")]
        [SerializeField] private Transform place;
        [Tooltip("Tourne pour se coucher ou se relever. Porte les pièces.")]
        [SerializeField] private Transform chassis;
        [Tooltip("Dans l'ordre du montage : une pièce qui en porte d'autres vient avant elles.")]
        [SerializeField] private PartSlot[] slots = Array.Empty<PartSlot>();
        [SerializeField] private LoopFader fan;
        [SerializeField] private AssemblyCamera assemblyCamera;

        [Header("Câbles")]
        [Tooltip("Dans l'ordre : carte mère, processeur, carte graphique.")]
        [SerializeField] private PowerCable[] cables = Array.Empty<PowerCable>();
        [SerializeField] private Sleeve[] sleeves = Array.Empty<Sleeve>();
        [SerializeField] private PowerCable powerCord;
        [SerializeField] private PowerCable networkCord;
        [SerializeField] private Material powerSleeve;
        [SerializeField] private Material networkSleeve;

        private Transform _carrier;
        private bool _isComplete;
        private bool _isChanging;
        private float _upright;
        private float _shownUpright = -1f;
        private bool _isCarried;
        private bool _wasClosed;
        private bool _ready;

        public AssemblyCamera Camera => assemblyCamera;

        /// <summary>Vrai quand tout l'intérieur est monté : le panneau est refermé et la machine debout.</summary>
        public bool IsClosed { get; private set; }

        /// <summary>Vrai pendant qu'une pièce ou un câble se met en place.</summary>
        public bool IsMoving => slots.Any(slot => slot.IsMoving) || cables.Any(cable => cable.IsMoving) || powerCord.IsMoving || networkCord.IsMoving;

        /// <summary>Sons des gestes, émis au moment du contact.</summary>
        public event Action<SoundId, Vector3> SoundEmitted;

        /// <summary>PC de la partie que cet objet représente.</summary>
        public IReadOnlyComputer Data { get; private set; }

        private IReadOnlyComputerBuild Computer => Data.Build;

        /// <param name="isNew">Vrai si le joueur vient de poser le boîtier : la suite s'anime dès maintenant.</param>
        public void Attach(SpaceContext context, IReadOnlyComputer data, Transform carrier, bool isNew)
        {
            Data = data;
            _ready = isNew;
            _carrier = carrier;
            foreach (PartSlot slot in slots) slot.SetHand(carrier);
            Bind(context);
        }

        /// <summary>Volume du souffle : plusieurs PC ne doivent pas couvrir tout le reste.</summary>
        public void SetFanLevel(float level) => fan.Level = level;

        public override string DisplayName => Hardware.Hands == HandsContent.Part ? HardwareTexts.WithArticle(Hardware.Held.Product.Category)
            : Computer.IsRunning ? "votre PC"
            : Computer.NextCable is CableKind cable ? HardwareTexts.Name(cable)
            : Computer.NextPlug is ComponentCategory cord ? HardwareTexts.WithArticle(cord) : "votre PC";

        public override bool IsAvailable => Hardware.Hands == HandsContent.Empty || Hardware.Hands == HandsContent.Part;

        public override string ActionText
        {
            get
            {
                if (Hardware.Hands == HandsContent.Part) return ComputerBuild.IsCord(Hardware.Held.Product.Category) ? "Brancher" : "Monter";
                if (Computer.IsRunning) return "Utiliser";
                if (Computer.NextCable != null || Computer.NextPlug != null) return "Brancher";
                return Computer.FindFaults().Count == 0 ? "Démarrer" : "Examiner";
            }
        }

        public override string SecondaryText => Hardware.Hands == HandsContent.Empty ? "Fiche du PC" : null;

        public PartSlot Slot(ComponentCategory category) => Array.Find(slots, slot => slot.Category == category);

        public override void Interact(IGameGateway gateway)
        {
            if (Hardware.Hands == HandsContent.Part) gateway.Send(new InstallHeldCommand(Data.Id));
            else if (Computer.IsRunning) Open(GameScreen.BuiltDesktop);
            else if (Computer.NextCable != null) gateway.Send(new ConnectCableCommand(Data.Id));
            else if (Computer.NextPlug != null) gateway.Send(new PlugComputerCommand(Data.Id));
            else if (Computer.FindFaults().Count == 0) gateway.Send(new ToggleComputerCommand(Data.Id));
            else InteractSecondary(gateway);
        }

        public override void InteractSecondary(IGameGateway gateway) => Open(GameScreen.ComputerSheet);

        private void Open(GameScreen screen)
        {
            Context.Space.Machines.Active = this;
            Context.Screens.Open(screen);
        }

        public override void Refresh()
        {
            Place();
            ProductDefinition held = Hardware.Held?.Product;
            _isComplete = Computer.FindFaults().All(fault => fault == RejectionReason.MissingPowerCord || fault == RejectionReason.MissingNetworkCable || fault == RejectionReason.CordUnplugged);
            _isChanging = held != null && !ComputerBuild.IsCord(held.Category) && Computer.CanInstall(held).IsAccepted;
            foreach (PartSlot slot in slots)
            {
                IReadOnlyHardwareItem part = Computer.Installed(slot.Category);
                slot.Show(part, _ready);
                slot.Preview(part == null && held != null && held.Category == slot.Category && Computer.CanInstall(held).IsAccepted ? held : null);
                if (slot.Model != null) slot.Model.SetRunning(Computer.IsRunning);
            }
            UpdateClosed(!_ready);
            if (!_ready) Stand(_upright = IsClosed ? 1f : 0f);
            else if (_shownUpright < 0f) Stand(_upright = 0f);
            for (int i = 0; i < cables.Length; i++) ShowCable((CableKind)i, cables[i]);
            ShowCords();
            fan.SetActive(Computer.IsRunning);
            if (Slot(ComponentCategory.Case).Model is ProductModel box) SetHighlightRenderers(box.GetComponentsInChildren<Renderer>(true));
            _ready = true;
        }

        private void Awake()
        {
            foreach (PartSlot slot in slots) slot.SoundEmitted += (sound, position) => SoundEmitted?.Invoke(sound, position);
            foreach (PowerCable cable in cables.Append(powerCord).Append(networkCord)) cable.Plugged += position => SoundEmitted?.Invoke(SoundId.Brancher, position);
        }

        private void Update()
        {
            if (Context == null) return;
            UpdateClosed(false);
            // On attend la dernière vis et le dernier câble avant de relever la machine.
            bool wait = IsClosed && _upright <= 0f && (slots.Any(slot => slot.IsMoving) || cables.Any(cable => cable.IsMoving));
            if (!wait) _upright = Mathf.MoveTowards(_upright, IsClosed ? 1f : 0f, Time.deltaTime / StandSeconds);
            if (Mathf.Approximately(_upright, _shownUpright)) return;
            Stand(_upright);
            ShowCords();
            if (_upright >= 1f) SoundEmitted?.Invoke(SoundId.Ranger, chassis.position);
        }

        /// <summary>Suit la partie : posé dans le local, ou dans les bras du joueur.</summary>
        private void Place()
        {
            bool carried = Data.IsCarried && _carrier != null;
            if (carried != _isCarried)
            {
                place.SetParent(carried ? _carrier : transform, false);
                _isCarried = carried;
                foreach (Collider item in chassis.GetComponentsInChildren<Collider>(true)) item.enabled = !carried;
            }
            if (carried) place.SetLocalPositionAndRotation(new Vector3(0f, IsClosed ? -0.42f : -0.25f, 0.24f), Quaternion.Euler(0f, IsClosed ? 24f : 0f, 0f));
            else Context.Space.Apply(Data.Placement, place);
        }

        /// <summary>Fermée quand il ne manque rien à l'intérieur, sauf si le joueur s'apprête à y monter une pièce.</summary>
        private void UpdateClosed(bool instant)
        {
            IsClosed = Computer.IsRunning || _isComplete && !_isChanging && !(assemblyCamera.IsOpen && !Data.IsCarried);
            if (Slot(ComponentCategory.Case).Model is ProductModel box && (IsClosed != _wasClosed || instant)) box.SetClosed(IsClosed && (instant || _upright > 0f || !IsMoving), !instant);
            else if (IsClosed && !IsMoving && Slot(ComponentCategory.Case).Model is ProductModel ready) ready.SetClosed(true, true);
            _wasClosed = IsClosed;
        }

        /// <summary>De couché (0) à debout (1), en pivotant sur l'arête du bas.</summary>
        private void Stand(float upright)
        {
            _shownUpright = upright;
            ProductModel box = Slot(ComponentCategory.Case).Model;
            if (box == null)
            {
                _shownUpright = -1f; // le prochain boîtier posé devra être orienté
                return;
            }
            Bounds bounds = box.Bounds;
            float t = upright * upright * (3f - 2f * upright);
            Quaternion rotation = Quaternion.Euler(90f * (1f - t), 0f, 0f);
            var edge = new Vector3(bounds.center.x, bounds.min.y, bounds.max.z);
            var floor = new Vector3(0f, FloorGap * (1f - t), Mathf.Lerp(-bounds.size.y / 2f, bounds.size.z / 2f, t));
            chassis.SetLocalPositionAndRotation(floor - rotation * edge, rotation);
        }

        // ---------- Câbles entre la machine et le mur ----------

        private void ShowCords()
        {
            ShowCord(ComponentCategory.PowerCord, powerCord, powerSleeve, Point(ComponentCategory.PowerSupply, "Secteur"));
            ShowCord(ComponentCategory.NetworkCable, networkCord, networkSleeve, Point(ComponentCategory.Motherboard, "Reseau"));
        }

        private void ShowCord(ComponentCategory cord, PowerCable cable, Material sleeve, Transform outlet)
        {
            string socketId = Computer.PluggedInto(cord);
            SocketView socket = socketId != null ? Context.Space.Socket(socketId) : null;
            if (socket == null || outlet == null || _isCarried)
            {
                cable.Hide();
                return;
            }
            Transform frame = cable.transform;
            Vector3 up = Vector3.up, start = outlet.position, back = -chassis.right, end = socket.PlugPoint.position, away = -socket.PlugPoint.forward;
            float radius = 0.005f, floor = Context.Space.transform.position.y + radius;
            Vector3 OnFloor(Vector3 point) => new Vector3(point.x, floor, point.z);
            Vector3 leave = start + back * 0.08f - up * 0.004f, land = OnFloor(start + back * 0.14f), arrive = OnFloor(end + away * 0.1f);
            // Un câble posé par terre ne va jamais tout droit.
            Vector3 along = arrive - land, side = Vector3.Cross(up, along.normalized) * Mathf.Min(0.16f, along.magnitude * 0.12f) * (cord == ComponentCategory.PowerCord ? 1f : -1f);
            var points = new[] { start, start + back * 0.045f, leave, land, Vector3.Lerp(land, arrive, 0.33f) + side, Vector3.Lerp(land, arrive, 0.7f) - side * 0.6f, arrive, end + away * 0.075f, end + away * 0.045f, end };
            cable.Show(points.Select(frame.InverseTransformPoint).ToArray(), sleeve, _ready);
        }

        // ---------- Câbles de l'alimentation, dans la machine ----------

        private void ShowCable(CableKind kind, PowerCable cable)
        {
            Transform outlet = Point(ComponentCategory.PowerSupply, "Sortie");
            Transform socket = kind == CableKind.GraphicsCard ? Point(ComponentCategory.GraphicsCard, "Prise")
                : Point(ComponentCategory.Motherboard, kind == CableKind.Motherboard ? "Prise24" : "Prise8");
            if (!Computer.IsConnected(kind) || outlet == null || socket == null)
            {
                cable.Hide();
                return;
            }
            string chosen = Computer.Installed(ComponentCategory.Cables)?.Product.Id ?? "";
            Material sleeve = sleeves.First(entry => entry.productId == chosen).material;
            Transform frame = cable.transform;
            cable.Show(Route(kind, SettledPosition(frame, outlet, ComponentCategory.PowerSupply), SettledPosition(frame, socket, kind == CableKind.GraphicsCard ? ComponentCategory.GraphicsCard : ComponentCategory.Motherboard)), sleeve, _ready);
        }

        private Transform Point(ComponentCategory part, string point)
        {
            ProductModel model = Slot(part).Model;
            return model != null ? model.Point(point) : null;
        }

        /// <summary>Position du point une fois la pièce posée, même si elle est encore en vol.</summary>
        private Vector3 SettledPosition(Transform frame, Transform point, ComponentCategory part)
        {
            PartSlot slot = Slot(part);
            return frame.InverseTransformPoint(slot.transform.TransformPoint(slot.Model.transform.InverseTransformPoint(point.position)));
        }

        /// <summary>
        /// Trajet propre, comme sur une machine soignée : le long du passe-câbles, à droite de la carte mère.
        /// Repère : X vers la façade, Y vers le haut du boîtier, -Z vers le joueur.
        /// </summary>
        private static Vector3[] Route(CableKind kind, Vector3 from, Vector3 to)
        {
            const float duct = 0.283f, back = 0.086f;
            switch (kind)
            {
                case CableKind.Motherboard:
                    return new[] { from, from + new Vector3(0.05f, 0.004f, 0.01f), new Vector3(duct, from.y + 0.07f, back), new Vector3(duct + 0.004f, to.y - 0.04f, back - 0.006f), new Vector3(duct, to.y, back - 0.03f), to + new Vector3(0.008f, 0f, -0.026f), to };
                case CableKind.Processor:
                    return new[] { from, from + new Vector3(0.06f, 0f, 0.03f), new Vector3(duct + 0.016f, from.y + 0.09f, back + 0.006f), new Vector3(duct + 0.016f, to.y - 0.05f, back + 0.006f), new Vector3(duct - 0.03f, to.y + 0.012f, back), new Vector3(to.x + 0.06f, to.y + 0.012f, back - 0.01f), to + new Vector3(0.008f, 0.004f, -0.024f), to };
                default:
                    return new[] { from, from + new Vector3(0.05f, 0.01f, -0.01f), new Vector3(to.x + 0.055f, to.y - 0.075f, to.z + 0.02f), to + new Vector3(0.03f, -0.03f, -0.014f), to + new Vector3(0.004f, 0f, -0.022f), to };
            }
        }
    }
}
