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
    [DefaultExecutionOrder(50)] // après les mains du joueur : les câbles ne traînent pas d'une image
    public sealed class MachineView : HardwareInteractable
    {
        [Serializable]
        public struct Sleeve
        {
            [Tooltip("Gaines ou câble de couleur. Vide = câbles d'origine de l'alimentation.")]
            public string productId;
            public Material material;
        }

        private const float StandSeconds = 0.75f, FloorGap = 0.006f, LightStep = 0.16f, KickSeconds = 0.16f, KickDepth = 0.004f, GlideSeconds = 0.4f;

        /// <summary>Notes de la progression, en demi-tons : chaque pièce monte d'un cran, et la dernière prépare l'accord final.</summary>
        private static readonly int[] Notes = { 0, 2, 4, 7, 9, 12, 14, 16, 19 };

        [Header("Machine")]
        [Tooltip("Suit l'endroit où le PC est posé.")]
        [SerializeField] private Transform place;
        [Tooltip("Film que l'on décolle du panneau quand un PC est terminé.")]
        [SerializeField] private ProtectiveFilm film;
        [Tooltip("Écran d'une pompe de watercooling, copié sur les refroidisseurs qui en ont un.")]
        [SerializeField] private CoolerScreen coolerScreen;
        [Tooltip("Tourne pour se coucher ou se relever. Porte les pièces.")]
        [SerializeField] private Transform chassis;
        [Tooltip("Dans l'ordre du montage : une pièce qui en porte d'autres vient avant elles.")]
        [SerializeField] private PartSlot[] slots = Array.Empty<PartSlot>();
        [SerializeField] private CharmHook charm;
        [SerializeField] private LoopFader fan;
        [SerializeField] private AssemblyCamera assemblyCamera;
        [SerializeField] private AssemblySparkle sparkle;
        [Tooltip("Vrai pour une baie : elle reste debout, sa porte s'ouvre, et seul le chariot élévateur la déplace.")]
        [SerializeField] private bool isServer;

        [Header("Câbles")]
        [Tooltip("Dans l'ordre : carte mère, processeur, carte graphique.")]
        [SerializeField] private PowerCable[] cables = Array.Empty<PowerCable>();
        [SerializeField] private Sleeve[] sleeves = Array.Empty<Sleeve>();
        [SerializeField] private CordView powerCord;
        [SerializeField] private CordView networkCord;
        [SerializeField] private Material powerSleeve;
        [SerializeField] private Material networkSleeve;

        private bool _isComplete;
        private bool _isChanging;
        private float _upright;
        private float _shownUpright = -1f;
        private bool _isCarried, _isStowed;
        private float _glide = 1f;
        private Pose _glideFrom, _glideTo;
        private bool _wasClosed;
        private bool _ready;
        private bool _cordsReady;
        private bool _wasFinished;
        private bool _wasRunning;
        private float _kick;
        private float _kickForce;
        private ProductModel _box;

        /// <summary>Nom de l'objet qui porte tout le PC : un coffre le rend avant de disparaître.</summary>
        public const string PlaceName = "Place_PC";

        public AssemblyCamera Camera => assemblyCamera;
        public CharmHook Charm => charm;
        public ProtectiveFilm Film => film;

        /// <summary>Écran du watercooling monté, ou null.</summary>
        public CoolerScreen Screen { get; private set; }

        /// <summary>Vrai quand tout l'intérieur est monté : le panneau est refermé et la machine debout.</summary>
        public bool IsClosed { get; private set; }

        /// <summary>Vrai pendant qu'une pièce ou un câble se met en place.</summary>
        public bool IsMoving => slots.Any(slot => slot.IsMoving) || cables.Any(cable => cable.IsMoving) || powerCord.IsMoving || networkCord.IsMoving;

        /// <summary>Sons des gestes, émis au moment du contact. Le dernier nombre est la hauteur, ou 0 pour une hauteur naturelle.</summary>
        public event Action<SoundId, Vector3, float> SoundEmitted;

        /// <summary>PC de la partie que cet objet représente.</summary>
        public IReadOnlyComputer Data { get; private set; }

        /// <summary>Point du sol sur lequel elle est posée.</summary>
        public Vector3 Ground => place.position;

        /// <summary>Encombrement : largeur, hauteur, profondeur.</summary>
        public Vector3 Size => Slot(ComponentCategory.Case).Model.Bounds.size * Scale;

        /// <summary>Un PC de série limitée est bien plus grand que les autres. Dans les bras, il reprend une taille normale pour laisser voir le chemin.</summary>
        private float Scale => _isCarried ? 1f : Computer.Installed(ComponentCategory.Case)?.Product.Scale ?? 1f;

        private IReadOnlyComputerBuild Computer => Data.Build;

        /// <param name="isNew">Vrai si le joueur vient de poser le boîtier : la suite s'anime dès maintenant.</param>
        public void Attach(SpaceContext context, IReadOnlyComputer data, bool isNew)
        {
            Data = data;
            _ready = _cordsReady = isNew;
            _wasFinished = !isNew;
            Bind(context);
        }

        /// <summary>Volume du souffle : plusieurs PC ne doivent pas couvrir tout le reste.</summary>
        public void SetFanLevel(float level) => fan.Level = level;

        /// <summary>Longueur de câble qui reste au joueur, en mètres, s'il tient un câble de ce PC par le bout.</summary>
        public float LengthLeft => Mathf.Max(0f, Hardware.EndComputer != Data ? 0f : LengthOf(Hardware.EndCord) - Vector3.Distance(HandPose(Context.Space.HandsOf(Context.Gateway.LocalPlayer)).position, place.position));

        private bool IsBuilding => !Computer.IsRunning && Hardware.Hands == HandsContent.Empty;

        public override string DisplayName => Hardware.Hands == HandsContent.Part ? HardwareTexts.WithArticle(Hardware.Held.Product.Category, Hardware.Held.Product.IsServer)
            : IsBuilding && Computer.NextCable is CableKind cable ? HardwareTexts.Name(cable)
            : IsBuilding && Computer.NextPlug is ComponentCategory cord ? HardwareTexts.WithArticle(cord) : Name;

        private string Name
        {
            get
            {
                string name = HardwareTexts.Name(Hardware, Data);
                return name.StartsWith("Votre") ? "votre" + name.Substring(5) : "le " + name;
            }
        }

        // La fiche d'un PC s'ouvre sur l'écran de son propriétaire : un ami le monte, mais ne le démonte pas.
        public override bool IsAvailable => Hardware.Hands == HandsContent.Part || Hardware.Hands == HandsContent.Empty && !(Context.IsGuest && ActionText == "Examiner");

        public override string ActionText
        {
            get
            {
                if (Hardware.Hands == HandsContent.Part) return Hardware.Held.Product.Category == ComponentCategory.Charm ? "Accrocher" : ComputerBuild.IsCord(Hardware.Held.Product.Category) ? "Fixer" : "Monter";
                if (Computer.IsRunning) return "Éteindre";
                if (Computer.NextCable != null) return "Brancher";
                if (Computer.NextPlug != null) return "Prendre";
                return Computer.FindFaults().Count == 0 ? "Démarrer" : "Examiner";
            }
        }

        public override string SecondaryText => !Context.IsGuest && Hardware.Hands == HandsContent.Empty && ActionText != "Examiner" ? "Examiner" : null;
        public override string TertiaryText => Hardware.Hands == HandsContent.Empty ? "Déplacer" : null;

        public PartSlot Slot(ComponentCategory category) => Array.Find(slots, slot => slot.Category == category);

        public CordView Cord(ComponentCategory cord) => cord == ComponentCategory.PowerCord ? powerCord : networkCord;

        public override void Interact(IGameGateway gateway)
        {
            if (Hardware.Hands == HandsContent.Part) gateway.Send(new InstallHeldCommand(Data.Id));
            else if (Computer.IsRunning) gateway.Send(new ToggleComputerCommand(Data.Id));
            else if (Computer.NextCable != null) gateway.Send(new ConnectCableCommand(Data.Id));
            else if (Computer.NextPlug != null) gateway.Send(new TakeCableEndCommand(Data.Id));
            else if (Computer.FindFaults().Count == 0) gateway.Send(new ToggleComputerCommand(Data.Id));
            else InteractSecondary(gateway);
        }

        /// <summary>Ouvre la fiche. Seul le vieil ordinateur du bureau a un écran : les PC montés calculent, on ne s'en sert pas.</summary>
        public override void InteractSecondary(IGameGateway gateway)
        {
            if (Context.IsGuest) return;
            Context.Space.Machines.Active = this;
            Context.Screens.Open(GameScreen.ComputerSheet);
        }

        public override void InteractTertiary(IGameGateway gateway) => gateway.Send(new LiftComputerCommand(Data.Id));

        /// <summary>Vrai s'il tourne, chez soi ou pour la première fois chez un client.</summary>
        private bool IsRunning => Computer.IsRunning || Data.AtCustomer != null && Context.Profile.Orders.Find(Data.AtCustomer)?.Boot > 0;

        public override void Refresh()
        {
            foreach (PartSlot slot in slots) slot.SetHand(Context.Space.ActingHands);
            Place();
            ProductDefinition held = Hardware.Held?.Product;
            _isComplete = Computer.FindFaults().All(fault => fault == RejectionReason.MissingPowerCord || fault == RejectionReason.MissingNetworkCable || fault == RejectionReason.CordUnplugged);
            _isChanging = held != null && !ComputerBuild.StaysWithOwner(held.Category) && Computer.CanInstall(held).IsAccepted;
            for (int i = 0; i < slots.Length; i++)
            {
                PartSlot slot = slots[i];
                IReadOnlyHardwareItem part = Computer.Installed(slot.Category);
                slot.Show(part, _ready);
                slot.Preview(part == null && held != null && held.Category == slot.Category && Computer.CanInstall(held).IsAccepted ? held : null);
                if (slot.Model != null) slot.Model.SetRunning(IsRunning, _ready ? 0.5f + i * LightStep : 0f);
            }
            ShowCharm();
            ShowScreen();
            WatchPanel();
            UpdateClosed(!_ready);
            if (!_ready) Stand(_upright = isServer || IsClosed ? 1f : 0f);
            else if (_shownUpright < 0f) Stand(_upright = isServer ? 1f : 0f);
            for (int i = 0; i < cables.Length; i++) ShowCable((CableKind)i, cables[i]);
            fan.SetActive(IsRunning);
            if (_ready && IsRunning && !_wasRunning) sparkle.PowerOn(place.position);
            _wasRunning = IsRunning;
            if (Slot(ComponentCategory.Case).Model is ProductModel box) SetHighlightRenderers(box.GetComponentsInChildren<Renderer>(true));
            _ready = true;
        }

        private void Awake()
        {
            foreach (PartSlot slot in slots)
            {
                slot.SoundEmitted += Emit;
                slot.Touched += OnTouched;
                slot.Tightened += (part, position) =>
                {
                    sparkle.Tick(position, -part.transform.forward);
                    assemblyCamera.Punch(0.25f);
                };
            }
            foreach (PowerCable cable in cables) cable.Plugged += position =>
            {
                Shake(0.3f);
                assemblyCamera.Punch(0.4f);
                Burst(position, 0.3f);
                Emit(SoundId.Fiche, position);
            };
            foreach (CordView cord in new[] { powerCord, networkCord }) cord.Plugged += position =>
            {
                sparkle.Burst(position, position, Vector3.up, 0.3f);
                Emit(SoundId.Fiche, position);
            };
        }

        private void Emit(SoundId sound, Vector3 position) => SoundEmitted?.Invoke(sound, position, 0f);

        /// <summary>Une pièce touche : le PC encaisse le choc, et la note de progression monte quand elle est en place.</summary>
        private void OnTouched(PartSlot slot, float strength, bool isInPlace)
        {
            Shake(strength);
            if (slot.Category == ComponentCategory.Case) return;
            Burst(slot.Model.transform.TransformPoint(slot.Model.Bounds.center), strength);
            assemblyCamera.Punch(strength);
            if (!isInPlace) return;
            int rank = slots.Count(other => other.Model != null) - 2; // sans le boîtier, à partir de zéro
            SoundEmitted?.Invoke(SoundId.Carillon, slot.transform.position, Mathf.Pow(2f, Notes[Mathf.Clamp(rank, 0, Notes.Length - 1)] / 12f));
        }

        /// <summary>Éclats sur la pièce, et onde au ras du côté ouvert du boîtier : on la voit même au fond d'une grande tour.</summary>
        private void Burst(Vector3 position, float strength)
        {
            ProductModel box = Slot(ComponentCategory.Case).Model;
            Vector3 local = chassis.InverseTransformPoint(position);
            if (box != null) local.z = box.Bounds.min.z;
            sparkle.Burst(position - chassis.forward * 0.02f, chassis.TransformPoint(local), -chassis.forward, strength);
        }

        private void Shake(float strength)
        {
            _kick = 1f;
            _kickForce = strength;
        }

        /// <summary>Le bouquet final, une seule fois par PC : il vient de se relever, complet.</summary>
        private void Celebrate()
        {
            if (_wasFinished) return;
            _wasFinished = true;
            PartSlot box = Slot(ComponentCategory.Case);
            box.Glow();
            sparkle.Celebrate(chassis.TransformPoint(box.Model.Bounds.center), place.position);
            Emit(SoundId.Termine, chassis.position);
        }

        private void ShowCharm()
        {
            ProductDefinition hung = Computer.Installed(ComponentCategory.Charm)?.Product;
            bool isNew = _ready && hung != null && charm.Model?.ProductId != hung.Id;
            charm.Show(hung, Slot(ComponentCategory.Case).Model, isNew);
            if (!isNew) return;
            sparkle.Tick(charm.transform.position, -chassis.forward);
            Emit(SoundId.Fiche, charm.transform.position);
        }

        /// <summary>L'écran est accroché au modèle du watercooling : il s'en va avec lui. Il s'allume aussi quand on examine le PC.</summary>
        private void ShowScreen()
        {
            PartSlot cooler = Slot(ComponentCategory.Cooler);
            if (cooler.Model == null || Screen != null && Screen.transform.parent == cooler.Model.transform || Computer.Installed(ComponentCategory.Cooler)?.Product.HasScreen != true) return;
            Screen = Instantiate(coolerScreen, cooler.Model.transform, false);
            Screen.Bind(Data, Context.Profile, Context.Gateway.World, () => IsRunning || assemblyCamera.IsOpen);
        }

        private void WatchPanel()
        {
            ProductModel box = Slot(ComponentCategory.Case).Model;
            if (box == _box) return;
            _box = box;
            if (box == null) return;
            box.Closed += () =>
            {
                Emit(isServer ? SoundId.Armoire : SoundId.Panneau, chassis.position);
                if (isServer && _isComplete) Celebrate(); // un PC attend d'être relevé
                if (isServer || !_isComplete || _wasFinished) return;
                film.Peel(box.Bounds);
                SoundEmitted?.Invoke(SoundId.Deballer, chassis.position, 1.45f);
            };
        }

        /// <summary>Redressé et immobile là où on l'a posé.</summary>
        public bool IsStanding => _shownUpright >= 1f && _glide >= 1f && _kick <= 0f;

        private void Update()
        {
            if (Context == null) return;
            if (Data.IsAway) Stow();
            if (Data.AtCustomer != null && IsRunning != _wasRunning && Hardware.FindComputer(Data.Id) != null) Refresh();
            UpdateClosed(false);
            if (_kick > 0f)
            {
                _kick = Mathf.Max(0f, _kick - Time.deltaTime / KickSeconds);
                Stand(_upright);
            }
            if (_glide < 1f) Glide();
            if (assemblyCamera.IsOpen) assemblyCamera.Follow(slots.FirstOrDefault(slot => slot.IsMoving && slot.Category != ComponentCategory.Case)?.transform);
            // On attend la dernière vis et le dernier câble avant de relever la machine.
            bool wait = IsClosed && _upright <= 0f && (film.IsPeeling || !Slot(ComponentCategory.Case).Model.IsShut || slots.Any(slot => slot.IsMoving) || cables.Any(cable => cable.IsMoving));
            if (!wait) _upright = Mathf.MoveTowards(_upright, isServer || IsClosed ? 1f : 0f, Time.deltaTime / StandSeconds);
            if (Mathf.Approximately(_upright, _shownUpright)) return;
            Stand(_upright);
            if (_upright < 1f) return;
            Shake(0.5f);
            Emit(SoundId.Ranger, chassis.position);
            Celebrate();
        }

        /// <summary>Livré ou vendu pendant qu'on le porte, le PC est accroché aux mains et non à cette vue : il doit partir avec elle. Installé chez un client, il y reste.</summary>
        private void OnDestroy()
        {
            if (place == null) return;
            if (charm != null) charm.Show(null, null, false); // il reste au joueur
            CustomerRoom room = gameObject.scene.isLoaded ? CustomerRoom.Of(Data?.AtCustomer) : null;
            if (room == null || !room.Keep(this, place)) Destroy(place.gameObject);
        }

        /// <summary>Chargé dans un véhicule ou installé chez un client : on le voit là-bas, et nulle part si ce n'est pas sur cette carte.</summary>
        private void Stow()
        {
            CustomerRoom room = CustomerRoom.Of(Data.AtCustomer);
            Transform spot = room != null ? room.SpotOf(Context.Owner, this) : Data.IsLoaded && Context.Space.Trunk != null ? Context.Space.Trunk.SpotOf(Data.Id) : null;
            if (_isStowed && place.gameObject.activeSelf == (spot != null) && place.parent == (spot != null ? spot : transform)) return;
            bool glides = room != null && spot != null && _isCarried && place.gameObject.activeInHierarchy; // des bras au bureau
            _isStowed = true;
            _isCarried = false;
            place.name = PlaceName;
            place.SetParent(spot != null ? spot : transform, glides);
            _glide = 1f;
            if (glides) (_glideFrom, _glideTo, _glide) = (new Pose(place.localPosition, place.localRotation), new Pose(Vector3.zero, Quaternion.identity), 0f);
            else place.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (room != null && _shownUpright >= 0f) Stand(_shownUpright);
            if (glides) Emit(SoundId.Boitier, spot.position);
            place.gameObject.SetActive(spot != null);
            foreach (Collider item in chassis.GetComponentsInChildren<Collider>(true)) item.enabled = false;
        }

        /// <summary>Suit la partie : posé dans le local, ou dans les bras du joueur.</summary>
        private void Place()
        {
            if (Data.IsAway)
            {
                Stow();
                return;
            }
            place.gameObject.SetActive(true);
            Transform carrier = !isServer ? Context.Space.HandsOf(Data.Holder) : Context.Space.Forklift != null ? Context.Space.Forklift.Load : null;
            bool carried = Data.IsCarried && carrier != null;
            if (carried != _isCarried || _isStowed)
            {
                _isStowed = false;
                place.SetParent(carried ? carrier : transform, isServer); // une baie glisse jusqu'à sa nouvelle place
                if (isServer) (_glideFrom, _glide) = (new Pose(place.localPosition, place.localRotation), 0f);
                _isCarried = carried;
                if (_shownUpright >= 0f) Stand(_shownUpright);
                foreach (Collider item in chassis.GetComponentsInChildren<Collider>(true)) item.enabled = !carried;
            }
            if (isServer)
            {
                Pose seen = new Pose(place.localPosition, place.localRotation);
                if (carried) place.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                else Context.Space.Apply(Data.Placement, place);
                _glideTo = new Pose(place.localPosition, place.localRotation);
                if (_ready && _glide < 1f) place.SetLocalPositionAndRotation(seen.position, seen.rotation);
            }
            else if (carried) place.SetLocalPositionAndRotation(new Vector3(0f, IsClosed ? -0.42f : -0.25f, 0.24f), Quaternion.Euler(0f, IsClosed ? 24f : 0f, 0f));
            else Context.Space.Apply(Data.Placement, place);
        }

        private void Glide()
        {
            _glide = Mathf.Min(1f, _glide + Time.deltaTime / GlideSeconds);
            float t = _glide * _glide * (3f - 2f * _glide);
            place.SetLocalPositionAndRotation(Vector3.Lerp(_glideFrom.position, _glideTo.position, t), Quaternion.Slerp(_glideFrom.rotation, _glideTo.rotation, t));
        }

        /// <summary>Fermée quand il ne manque rien à l'intérieur, sauf si le joueur s'apprête à y monter une pièce.</summary>
        private void UpdateClosed(bool instant)
        {
            IsClosed = Computer.IsRunning || _isComplete && !_isChanging && !(assemblyCamera.IsOpen && !Data.IsCarried);
            if (Slot(ComponentCategory.Case).Model is ProductModel box && (IsClosed != _wasClosed || instant)) box.SetClosed(IsClosed && (instant || !isServer && _upright > 0f || !IsMoving), !instant);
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
            bounds = new Bounds(bounds.center * Scale, bounds.size * Scale);
            chassis.localScale = Vector3.one * Scale;
            float t = upright * upright * (3f - 2f * upright);
            Quaternion rotation = Quaternion.Euler(90f * (1f - t), 0f, 0f);
            var edge = new Vector3(bounds.center.x, bounds.min.y, bounds.max.z);
            var floor = new Vector3(0f, FloorGap * (1f - t), Mathf.Lerp(-bounds.size.y / 2f, bounds.size.z / 2f, t));
            // Un choc l'enfonce de quelques millimètres, puis il revient.
            Vector3 kick = Vector3.down * (KickDepth * _kickForce * Mathf.Sin(_kick * Mathf.PI));
            chassis.SetLocalPositionAndRotation(floor + kick - rotation * edge, rotation);
        }

        // ---------- Câbles entre la machine et le mur ----------

        /// <summary>Main du joueur, quand il tient le bout d'un câble. L'avant part de la fiche vers le câble.</summary>
        private static Pose HandPose(Transform hand) => new Pose(hand.TransformPoint(new Vector3(0.14f, 0.1f, -0.1f)), Quaternion.LookRotation(hand.TransformDirection(new Vector3(0.1f, -0.5f, -0.6f))));

        private float LengthOf(ComponentCategory cord) => (Computer.Installed(cord)?.Product.LengthMm ?? 0) / 1000f;

        // Les câbles suivent le PC porté, la main et les prises : on les remet à jour à chaque image.
        private void LateUpdate()
        {
            if (Context == null) return;
            FollowCord(ComponentCategory.PowerCord, powerCord, powerSleeve, Point(isServer ? ComponentCategory.Case : ComponentCategory.PowerSupply, "Secteur"));
            FollowCord(ComponentCategory.NetworkCable, networkCord, networkSleeve, Point(isServer ? ComponentCategory.Case : ComponentCategory.Motherboard, "Reseau"));
            _cordsReady = true;
        }

        private void FollowCord(ComponentCategory cord, CordView view, Material basic, Transform outlet)
        {
            IReadOnlyHardwareItem item = Computer.Installed(cord);
            if (item == null || outlet == null)
            {
                view.Hide();
                return;
            }
            view.Body = Slot(ComponentCategory.Case).Model.GetComponent<BoxCollider>();
            SocketView socket = Computer.PluggedInto(cord) is string id ? Context.Space.Socket(id) : null;
            PlayerId? holder = null;
            Transform hand = socket == null && Hardware.IsEndHeld(Data, cord, out holder) ? Context.Space.HandsOf(holder) : null;
            bool inHand = hand != null;
            Pose end = socket != null ? socket.PlugPose(Rank(cord, socket.SocketId)) : inHand ? HandPose(hand) : default;
            Material sleeve = sleeves.FirstOrDefault(entry => entry.productId == item.Product.Id).material;
            view.Follow(new Pose(outlet.position, Quaternion.LookRotation(isServer ? chassis.forward : -chassis.right)), end, (object)socket ?? (inHand ? hand : null), LengthOf(cord),
                Context.Space.FloorUnder(place.position), sleeve != null ? sleeve : basic, !_cordsReady);
            if (((inHand ? holder : Data.Holder) ?? Context.Owner) == Context.Gateway.LocalPlayer) CheckLength(cord, socket, hand);
        }

        /// <summary>Un câble n'est pas élastique : trop tiré, il sort de la prise ou échappe à la main.</summary>
        private void CheckLength(ComponentCategory cord, SocketView socket, Transform hand)
        {
            float length = LengthOf(cord);
            if (_isCarried && socket != null && Vector3.Distance(socket.PlugPoint.position, place.position) > length) Context.Gateway.Send(new PullOutCommand(cord));
            else if (hand != null && Vector3.Distance(HandPose(hand).position, place.position) > length)
            {
                Context.Gateway.Send(new DropCableEndCommand());
                Context.Notifications.Post($"Ce câble de {length:0} m ne va pas plus loin.");
            }
        }

        /// <summary>Plusieurs PC partagent la box : chacun a son port, dans l'ordre où ils ont été posés.</summary>
        private int Rank(ComponentCategory cord, string socketId) => Hardware.Computers.TakeWhile(computer => computer != Data).Count(computer => computer.Build.PluggedInto(cord) == socketId);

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
            cable.Show((isServer ? (Func<CableKind, Vector3, Vector3, Vector3[]>)ServerRoute : Route)(kind, SettledPosition(frame, outlet, ComponentCategory.PowerSupply), SettledPosition(frame, socket, kind == CableKind.GraphicsCard ? ComponentCategory.GraphicsCard : ComponentCategory.Motherboard)), sleeve, _ready);
        }

        /// <summary>Prise de l'arrière du PC où se branche un câble du client. L'avant sort du boîtier.</summary>
        internal bool TryPort(CustomerCable cable, out Pose port)
        {
            port = default;
            Transform network = Point(ComponentCategory.Motherboard, "Reseau");
            if (network == null || !place.gameObject.activeInHierarchy) return false;
            Vector3 at = network.position;
            if (cable == CustomerCable.Power && Point(ComponentCategory.PowerSupply, "Secteur") is Transform outlet && outlet != null) at = outlet.position;
            else if (cable == CustomerCable.Screen && Slot(ComponentCategory.GraphicsCard).Model is ProductModel card && card != null)
            {
                // L'équerre de la carte graphique affleure l'arrière, comme la prise réseau.
                Vector3 middle = chassis.InverseTransformPoint(card.transform.TransformPoint(card.Bounds.center));
                middle.x = chassis.InverseTransformPoint(network.position).x;
                at = chassis.TransformPoint(middle);
            }
            port = new Pose(at, Quaternion.LookRotation(-chassis.right));
            return true;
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

        /// <summary>Dans une baie : par la goulotte de droite, puis au-dessus des processeurs.</summary>
        private static Vector3[] ServerRoute(CableKind kind, Vector3 from, Vector3 to)
        {
            const float duct = 0.668f, front = -0.3f, top = 1.6f;
            switch (kind)
            {
                case CableKind.Motherboard:
                    return new[] { from, from + new Vector3(0.03f, 0.03f, 0.01f), new Vector3(duct, from.y + 0.1f, front), new Vector3(duct, to.y - 0.12f, front), new Vector3(duct - 0.004f, to.y, front * 0.5f), new Vector3(to.x + 0.04f, to.y, to.z - 0.06f), to + new Vector3(0f, 0f, -0.026f), to };
                case CableKind.Processor:
                    return new[] { from, from + new Vector3(0.03f, 0.04f, 0.03f), new Vector3(duct + 0.008f, from.y + 0.12f, front + 0.04f), new Vector3(duct + 0.008f, top - 0.12f, front + 0.04f), new Vector3(duct - 0.05f, top, 0.02f), new Vector3(to.x + 0.12f, top, to.z - 0.05f), new Vector3(to.x, to.y + 0.06f, to.z - 0.055f), to + new Vector3(0f, 0f, -0.024f), to };
                default:
                    return new[] { from, from + new Vector3(0.03f, 0.05f, -0.01f), new Vector3(duct + 0.004f, from.y + 0.14f, front - 0.02f), new Vector3(duct + 0.004f, to.y - 0.06f, front), new Vector3(to.x + 0.03f, to.y + 0.016f, to.z), to };
            }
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
