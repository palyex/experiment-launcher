using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>Écran du client : « aucun signal », le démarrage, l'installation de l'IA, puis son mot de bienvenue. Il ne se dessine que si l'on est tout près.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class CustomerScreen : MonoBehaviour
    {
        private const float FrameSeconds = 0.033f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private UIDocument document;
        [SerializeField] private PanelSettings settings;
        [SerializeField] private Font title;
        [SerializeField] private Font text;
        [Tooltip("Lumière que l'écran jette sur le bureau.")]
        [SerializeField] private Light glow;
        [SerializeField, Min(0f)] private float brightness = 1.25f;

        private CustomerRoom _room;
        private PanelSettings _panel;
        private RenderTexture _image;
        private Material _material;
        private CustomerScreenElement _page;
        private float _next;
        private bool _isLit = true;

        internal bool IsNear { private get; set; }

        /// <summary>Phrase affichée en grand, vide si l'écran est éteint.</summary>
        public string Headline => _isLit && _page != null ? _page.Headline : "";

        internal void Initialize(CustomerRoom room)
        {
            _room = room;
            _material = GetComponent<MeshRenderer>().material;
            document.gameObject.SetActive(false);
            Light(false);
        }

        private void Prepare()
        {
            _image = new RenderTexture(CustomerScreenElement.Width, CustomerScreenElement.Height, 0, RenderTextureFormat.Default) { name = "Ecran_Client", useMipMap = true, autoGenerateMips = true, anisoLevel = 4 };
            _panel = Instantiate(settings);
            _panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panel.scale = 1f;
            _panel.targetTexture = _image;
            _panel.clearColor = true;
            _panel.colorClearValue = Color.black;
            _panel.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN)); // la souris ne passe jamais par ici
            _page = new CustomerScreenElement(title, text);
            document.panelSettings = _panel;
            _material.SetTexture(BaseMap, _image);
        }

        private void Update()
        {
            if (_room == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + FrameSeconds;
            bool lit = IsNear && _room.Step != InstallStep.None;
            if (lit && _panel == null) Prepare();
            if (lit != _isLit) Light(lit);
            if (!lit) return;
            // Le document refait sa racine à chaque réveil.
            if (_page.parent != document.rootVisualElement) document.rootVisualElement.Add(_page);
            _page.Show(_room.Step, _room.Boot, _room.ModelName, _room.Resident.FirstName, Time.unscaledTime);
            glow.color = _page.Glow;
            glow.intensity = _page.GlowForce;
        }

        private void Light(bool lit)
        {
            _isLit = lit;
            glow.enabled = lit;
            _material.SetColor(BaseColor, lit ? new Color(brightness, brightness, brightness, 1f) : new Color(0.012f, 0.013f, 0.016f, 1f));
            document.gameObject.SetActive(lit);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_panel != null) Destroy(_panel);
            if (_image == null) return;
            _image.Release();
            Destroy(_image);
        }
    }
}
