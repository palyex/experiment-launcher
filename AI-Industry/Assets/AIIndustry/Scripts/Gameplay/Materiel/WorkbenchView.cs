using System;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// L'établi : montre la machine telle que la partie la connaît et ouvre le montage. Il ne décide de rien.
    /// </summary>
    public sealed class WorkbenchView : HardwareInteractable
    {
        [Serializable]
        public struct Sleeve
        {
            [Tooltip("Produit de la catégorie « gaines ». Vide = câbles d'origine.")]
            public string productId;
            public Material material;
        }

        [Header("Machine")]
        [Tooltip("Dans l'ordre du montage : une pièce qui en porte d'autres vient avant elles.")]
        [SerializeField] private PartSlot[] slots = Array.Empty<PartSlot>();
        [Tooltip("Dans l'ordre : carte mère, processeur, carte graphique.")]
        [SerializeField] private PowerCable[] cables = Array.Empty<PowerCable>();
        [SerializeField] private Sleeve[] sleeves = Array.Empty<Sleeve>();
        [SerializeField] private AssemblyCamera assemblyCamera;

        [Header("Écran")]
        [SerializeField] private Renderer screen;
        [SerializeField] private Material screenOn;
        [SerializeField] private Material screenOff;
        [SerializeField] private Light screenGlow;
        [SerializeField] private LoopFader fan;

        private bool _ready;

        public AssemblyCamera Camera => assemblyCamera;
        public override string ActionText => Hardware.CarriedCount > 0 ? "Déballer et monter" : Hardware.Computer.Installed(ComponentCategory.Case) != null ? "Modifier" : "Monter";
        public override string DisplayName => Hardware.CarriedCount > 0 ? "sur l'établi" : "le PC";

        /// <summary>Vrai pendant qu'une pièce ou un câble se met en place.</summary>
        public bool IsMoving => slots.Any(slot => slot.IsMoving) || cables.Any(cable => cable.IsMoving);

        /// <summary>Sons des gestes, émis au moment du contact.</summary>
        public event Action<SoundId, Vector3> SoundEmitted;

        public PartSlot Slot(ComponentCategory category) => Array.Find(slots, slot => slot.Category == category);

        public override void Interact(IGameGateway gateway)
        {
            if (Hardware.CarriedCount > 0) gateway.Send(new UnpackCarriedCommand());
            Context.Screens.Open(GameScreen.Assembly);
        }

        public override void Refresh()
        {
            IReadOnlyComputerBuild computer = Hardware.Computer;
            foreach (PartSlot slot in slots)
            {
                slot.Show(computer.Installed(slot.Category), _ready);
                if (slot.Model != null) slot.Model.SetRunning(computer.IsRunning);
            }
            for (int i = 0; i < cables.Length; i++) ShowCable((CableKind)i, cables[i]);
            screen.sharedMaterial = computer.IsRunning ? screenOn : screenOff;
            screenGlow.enabled = computer.IsRunning;
            fan.SetActive(computer.IsRunning);
            _ready = true;
        }

        private void Awake()
        {
            foreach (PartSlot slot in slots) slot.SoundEmitted += (sound, position) => SoundEmitted?.Invoke(sound, position);
            foreach (PowerCable cable in cables) cable.Plugged += position => SoundEmitted?.Invoke(SoundId.Brancher, position);
        }

        private void ShowCable(CableKind kind, PowerCable cable)
        {
            Transform outlet = Point(ComponentCategory.PowerSupply, "Sortie");
            Transform socket = kind == CableKind.GraphicsCard ? Point(ComponentCategory.GraphicsCard, "Prise")
                : Point(ComponentCategory.Motherboard, kind == CableKind.Motherboard ? "Prise24" : "Prise8");
            if (!Hardware.Computer.IsConnected(kind) || outlet == null || socket == null)
            {
                cable.Hide();
                return;
            }
            string chosen = Hardware.Computer.Installed(ComponentCategory.Cables)?.Product.Id ?? "";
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
