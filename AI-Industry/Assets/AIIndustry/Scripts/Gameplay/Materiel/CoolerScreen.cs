using System;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Écran rond posé sur la pompe d'un watercooling. L'image est un panneau UI Toolkit rendu dans une texture ;
    /// de loin, le panneau s'endort et l'écran garde sa dernière image.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class CoolerScreen : MonoBehaviour
    {
        private const int Pixels = 256;
        private const float AwakeDistance = 6f, FrameSeconds = 0.05f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private UIDocument document;
        [SerializeField] private PanelSettings settings;
        [SerializeField] private Font font;
        [Tooltip("Éclat de l'écran allumé.")]
        [SerializeField, Min(0f)] private float brightness = 1.5f;

        private IReadOnlyComputer _computer;
        private IReadOnlyPlayerProfile _profile;
        private IReadOnlyWorld _world;
        private Func<bool> _isLit;
        private PanelSettings _panel;
        private RenderTexture _image;
        private Material _material;
        private ScreenFaceElement _face;
        private float _next;

        public bool IsLit { get; private set; }

        /// <summary>Texte affiché en grand, vide pour une animation.</summary>
        public string Value => _face?.Value ?? "";

        public void Bind(IReadOnlyComputer computer, IReadOnlyPlayerProfile profile, IReadOnlyWorld world, Func<bool> isLit)
        {
            _computer = computer;
            _profile = profile;
            _world = world;
            _isLit = isLit;
            _next = 0f;
            if (_panel != null) return;
            _image = new RenderTexture(Pixels, Pixels, 0, RenderTextureFormat.Default) { name = "Ecran_Watercooling", useMipMap = true, autoGenerateMips = true };
            _panel = Instantiate(settings);
            _panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panel.scale = 1f;
            _panel.targetTexture = _image;
            _panel.clearColor = true;
            _panel.colorClearValue = Color.black;
            _panel.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN)); // la souris ne passe jamais par ici
            _face = new ScreenFaceElement(font);
            document.panelSettings = _panel;
            _material = GetComponent<MeshRenderer>().material;
            _material.SetTexture(BaseMap, _image);
            _material.SetColor(BaseColor, Color.black);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_computer == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + FrameSeconds;
            bool lit = _isLit();
            if (lit != IsLit)
            {
                IsLit = lit;
                _material.SetColor(BaseColor, lit ? new Color(brightness, brightness, brightness, 1f) : Color.black);
            }
            Camera eyes = Camera.main;
            bool awake = lit && (eyes == null || (eyes.transform.position - transform.position).sqrMagnitude < AwakeDistance * AwakeDistance || !eyes.enabled);
            if (document.gameObject.activeSelf != awake) document.gameObject.SetActive(awake);
            if (!awake) return;
            // Le document refait sa racine à chaque réveil.
            if (_face.parent != document.rootVisualElement) document.rootVisualElement.Add(_face);
            _face.Show(_computer, _profile, _world, Time.unscaledTime);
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
