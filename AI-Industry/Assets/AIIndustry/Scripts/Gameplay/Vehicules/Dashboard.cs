using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Compteurs et écran central d'un véhicule : un seul panneau UI Toolkit rendu dans une texture, montré par deux surfaces.
    /// Il ne s'allume que pour le conducteur de cet ordinateur ; les autres véhicules gardent des écrans noirs.
    /// </summary>
    public sealed class Dashboard : MonoBehaviour
    {
        public const int Pixels = 1024;
        private const float FrameSeconds = 0.04f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private UIDocument document;
        [SerializeField] private PanelSettings settings;
        [SerializeField] private Font font;
        [SerializeField] private MeshRenderer cluster;
        [Tooltip("Écran du milieu, absent sur un quad.")]
        [SerializeField] private MeshRenderer centre;
        [Tooltip("Largeur sur hauteur des compteurs, puis de l'écran central.")]
        [SerializeField] private Vector2 shapes = new Vector2(2.5f, 1.7f);
        [SerializeField, Min(0f)] private float brightness = 1.35f;

        private PanelSettings _panel;
        private RenderTexture _image;
        private Material _clusterGlass, _centreGlass;
        private DashboardElement _face;
        private VehicleView _vehicle;
        private float _next;

        public bool IsLit { get; private set; }

        /// <summary>Vitesse écrite sur les compteurs.</summary>
        public string Speed => _face?.Speed ?? "";

        public void Light(VehicleView vehicle, IReadOnlyPlayerProfile profile, IReadOnlyWorld world, float topSpeed)
        {
            _vehicle = vehicle;
            Prepare();
            _face.Bind(vehicle, profile, world, topSpeed);
            document.gameObject.SetActive(true);
            document.rootVisualElement.Add(_face);
            Glow(true);
            _next = 0f;
        }

        public void Darken()
        {
            if (!IsLit) return;
            document.gameObject.SetActive(false);
            Glow(false);
        }

        private void Prepare()
        {
            if (_panel != null) return;
            _image = new RenderTexture(Pixels, Pixels, 0, RenderTextureFormat.Default) { name = "Tableau_De_Bord", useMipMap = true, autoGenerateMips = true, anisoLevel = 4 };
            _panel = Instantiate(settings);
            _panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panel.scale = 1f;
            _panel.targetTexture = _image;
            _panel.clearColor = true;
            _panel.colorClearValue = Color.black;
            _panel.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
            document.panelSettings = _panel;
            _face = new DashboardElement(font, shapes);
            _clusterGlass = Dress(cluster, _face.ClusterArea);
            if (centre != null) _centreGlass = Dress(centre, _face.CentreArea);
        }

        /// <summary>Une surface ne montre que sa part de l'image.</summary>
        private Material Dress(MeshRenderer surface, Rect area)
        {
            Material material = surface.material;
            material.SetTexture(BaseMap, _image);
            material.SetTextureScale(BaseMap, area.size / Pixels);
            material.SetTextureOffset(BaseMap, new Vector2(area.x / Pixels, 1f - area.yMax / Pixels));
            return material;
        }

        private void Glow(bool lit)
        {
            IsLit = lit;
            Color color = lit ? new Color(brightness, brightness, brightness, 1f) : Color.black;
            _clusterGlass.SetColor(BaseColor, color);
            if (_centreGlass != null) _centreGlass.SetColor(BaseColor, color);
        }

        private void Update()
        {
            if (!IsLit || Time.unscaledTime < _next || _vehicle == null) return;
            _next = Time.unscaledTime + FrameSeconds;
            _face.Show();
        }

        private void OnDestroy()
        {
            if (_clusterGlass != null) Destroy(_clusterGlass);
            if (_centreGlass != null) Destroy(_centreGlass);
            if (_panel != null) Destroy(_panel);
            if (_image == null) return;
            _image.Release();
            Destroy(_image);
        }
    }
}
