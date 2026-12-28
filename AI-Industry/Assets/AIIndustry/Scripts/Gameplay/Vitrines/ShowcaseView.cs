using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Vitrine murale, à un endroit prévu du logement. Rien n'apparaît tant que le menuisier n'est pas venu ;
    /// pendant la pose, elle se monte sous les yeux du joueur. Les règles sont dans PlayerShowcases.
    /// </summary>
    public sealed class ShowcaseView : MonoBehaviour
    {
        private const float RainbowSeconds = 9f, LightPower = 1.5f, PartialPower = 0.55f;

        [SerializeField] private string spotId = "";
        [SerializeField, Min(1)] private int slots = 1;
        [Tooltip("Caisson, sans fond ni portes.")]
        [SerializeField] private GameObject body;
        [Tooltip("Un fond par choix, dans l'ordre de ShowcaseBack.")]
        [SerializeField] private GameObject[] backs = Array.Empty<GameObject>();
        [SerializeField] private ShowcaseDoor[] doors = Array.Empty<ShowcaseDoor>();
        [SerializeField] private ShowcaseSlot[] places = Array.Empty<ShowcaseSlot>();
        [SerializeField] private Light[] lamps = Array.Empty<Light>();
        [SerializeField] private CarpenterView carpenter;

        [Header("Matières, dans l'ordre des choix")]
        [Tooltip("Bois d'origine du modèle, remplacé par celui que le joueur a choisi.")]
        [SerializeField] private Material wood;
        [SerializeField] private Material glow;
        [SerializeField] private Material backing;
        [SerializeField] private Material[] woods = Array.Empty<Material>();
        [SerializeField] private Material[] glows = Array.Empty<Material>();
        [Tooltip("Feutre assorti à chaque bois.")]
        [SerializeField] private Material[] felts = Array.Empty<Material>();
        [SerializeField] private Material mirror;

        /// <summary>Vitrine montrée à l'essai depuis l'ordinateur, sans être posée.</summary>
        private sealed class Trial : IReadOnlyShowcase
        {
            public ShowcaseSpot Spot { get; set; }
            public ShowcaseFinish Finish { get; set; }
            public ShowcaseLight Light { get; set; }
            public ShowcaseBack Back { get; set; }
        }

        private readonly Dictionary<Renderer, Material[]> _original = new Dictionary<Renderer, Material[]>();
        private SpaceContext _context;
        private Material _rainbow;
        private ShowcaseLight _light;
        private Trial _trial;
        private float _built = -1f;

        public string SpotId => spotId;
        public bool IsInstalled => Installed != null;
        public IReadOnlyList<ShowcaseDoor> Doors => doors;
        public IReadOnlyList<ShowcaseSlot> Places => places;
        public CarpenterView Carpenter => carpenter;
        public IReadOnlyShowcase Installed => _context?.Profile.Showcases.Find(spotId);
        private IReadOnlyShowcase Job => _context?.Profile.Showcases.Job is IReadOnlyShowcase job && job.Spot.Id == spotId ? job : null;

        /// <summary>Teinte de chaque lumière, aussi montrée dans l'application.</summary>
        public static Color ColorOf(ShowcaseLight light)
        {
            switch (light)
            {
                case ShowcaseLight.Warm: return new Color(1f, 0.8f, 0.54f);
                case ShowcaseLight.White: return new Color(0.92f, 0.96f, 1f);
                case ShowcaseLight.Blue: return new Color(0.25f, 0.56f, 1f);
                case ShowcaseLight.Violet: return new Color(0.62f, 0.34f, 1f);
                case ShowcaseLight.Pink: return new Color(1f, 0.36f, 0.72f);
                case ShowcaseLight.Red: return new Color(1f, 0.24f, 0.16f);
                case ShowcaseLight.Green: return new Color(0.28f, 1f, 0.52f);
                case ShowcaseLight.Rainbow: return Color.HSVToRGB(Mathf.Repeat(Time.time / RainbowSeconds, 1f), 0.75f, 1f);
                default: return new Color(0.16f, 0.17f, 0.19f);
            }
        }

        public ShowcaseSpot CreateDefinition(PlayerSpaceView space) => new ShowcaseSpot(spotId, space.ToPlacement(transform.position, transform.eulerAngles.y), slots);

        public void Bind(SpaceContext context)
        {
            Unbind();
            _context = context;
            _context.Gateway.ShowcaseChanged += OnChanged;
            if (carpenter != null) carpenter.Initialize(context.Notifications);
            Refresh();
        }

        private void OnDestroy()
        {
            Unbind();
            if (_rainbow != null) Destroy(_rainbow);
        }

        private void Unbind()
        {
            if (_context != null) _context.Gateway.ShowcaseChanged -= OnChanged;
            _context = null;
        }

        private void OnChanged(ShowcaseChanged change)
        {
            if (change.Owner == _context.Owner) Refresh();
        }

        /// <summary>Placement du PC de ce rang, tel que la partie le connaît.</summary>
        public Placement SlotPlacement(int index) => _context.Space.Layout.Showcases.First(spot => spot.Id == spotId).Slot(index);

        /// <summary>PC posé à cette place, ou null.</summary>
        public IReadOnlyComputer ComputerIn(int index)
        {
            Placement place = SlotPlacement(index);
            return _context.Profile.Hardware.Computers.FirstOrDefault(computer => !computer.IsCarried && !computer.IsLoaded
                && Math.Abs(computer.Placement.X - place.X) < 0.05 && Math.Abs(computer.Placement.Y - place.Y) < 0.05 && Math.Abs(computer.Placement.Z - place.Z) < 0.05);
        }

        /// <summary>Lumière suivante, sans ouvrir l'application.</summary>
        public void NextLight(IGameGateway gateway)
        {
            IReadOnlyShowcase showcase = Installed;
            if (showcase == null) return;
            int next = ((int)showcase.Light + 1) % ShowcaseCatalog.Lights.Count;
            gateway.Send(new CustomizeShowcaseCommand(spotId, showcase.Finish, ShowcaseCatalog.Lights[next], showcase.Back));
        }

        /// <summary>Montre la vitrine telle que le joueur la compose, le temps de choisir.</summary>
        public void Try(ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back)
        {
            _trial = new Trial { Finish = finish, Light = light, Back = back };
            Refresh();
        }

        public void StopTrying()
        {
            if (_trial == null) return;
            _trial = null;
            Refresh();
        }

        /// <summary>D'où la filmer pour l'application : de trois quarts, à hauteur des yeux.</summary>
        public (Vector3 Position, Quaternion Rotation) Viewpoint
        {
            get
            {
                Vector3 from = transform.TransformPoint(-0.42f, 0.62f, -1.75f), to = transform.TransformPoint(0f, 0.3f, -0.2f);
                return (from, Quaternion.LookRotation(to - from));
            }
        }

        private void Refresh()
        {
            _built = -1f;
            IReadOnlyShowcase showcase = _trial ?? Installed ?? Job;
            if (showcase != null) Paint(showcase);
            Assemble();
            foreach (ShowcaseSlot place in places) place.Refresh();
        }

        private void Paint(IReadOnlyShowcase showcase)
        {
            _light = showcase.Light;
            if (_rainbow == null) _rainbow = new Material(glow);
            Material light = _light == ShowcaseLight.Rainbow ? _rainbow : glows[(int)_light], finish = woods[(int)showcase.Finish];
            Material behind = showcase.Back == ShowcaseBack.Mirror ? mirror : showcase.Back == ShowcaseBack.Felt ? felts[(int)showcase.Finish] : finish;
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (!_original.TryGetValue(part, out Material[] original)) _original[part] = original = part.sharedMaterials;
                part.sharedMaterials = original.Select(material => material == wood ? finish : material == glow ? light : material == backing ? behind : material).ToArray();
            }
            foreach (Light lamp in lamps) lamp.color = ColorOf(_light);
        }

        /// <summary>Montre ce qui est déjà posé : le caisson, puis le fond, les portes et enfin la lumière.</summary>
        private void Assemble()
        {
            IReadOnlyShowcase showcase = _trial ?? Installed, job = _trial == null ? Job : null;
            float left = job != null ? (float)_context.Profile.Showcases.JobSecondsLeft : 0f;
            bool isWorking = job != null && left <= ShowcaseCatalog.WorkSeconds;
            if (carpenter != null) carpenter.Show(isWorking);
            float built = showcase != null ? 1f : isWorking ? 1f - left / (float)ShowcaseCatalog.WorkSeconds : 0f;
            int step = built >= 1f ? 5 : built > 0.85f ? 4 : built > 0.62f ? 3 : built > 0.4f ? 2 : built > 0.18f ? 1 : 0;
            if (step == _built) return;
            _built = step;
            showcase ??= job;
            body.SetActive(step >= 1);
            for (int i = 0; i < backs.Length; i++) backs[i].SetActive(step >= 2 && showcase != null && i == (int)showcase.Back);
            for (int i = 0; i < doors.Length; i++) doors[i].gameObject.SetActive(step >= 3 + (i > 0 ? 1 : 0) || step >= 5);
            foreach (ShowcaseSlot place in places) place.gameObject.SetActive(step >= 5 && Installed != null);
            foreach (Light lamp in lamps) lamp.enabled = step >= 5 && _light != ShowcaseLight.Off;
        }

        private void Update()
        {
            if (_context == null) return;
            if (Job != null) Assemble();
            if (_built < 5f || _light == ShowcaseLight.Off) return;
            Color color = ColorOf(_light);
            if (_light == ShowcaseLight.Rainbow) _rainbow.SetColor("_EmissionColor", color * 2f);
            bool isOpen = doors.Any(door => door.IsOpen);
            foreach (Light lamp in lamps)
            {
                lamp.color = color;
                lamp.intensity = Mathf.MoveTowards(lamp.intensity, isOpen ? LightPower : LightPower * PartialPower, Time.deltaTime * 2f); // elle s'avive quand on ouvre
            }
        }
    }
}
