using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Modèle 3D d'un produit. Son origine est son point de fixation. En marche, ses ventilateurs tournent,
    /// ses lumières s'allument. Pour un boîtier, le panneau latéral s'ouvre et se referme.
    /// </summary>
    public sealed class ProductModel : MonoBehaviour
    {
        private const float FlickerSeconds = 0.13f;
        private const float FanSpeed = 1400f, FanSeconds = 1.6f, PanelSeconds = 0.55f, PanelTravel = 0.3f, DoorAngle = 118f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Identifiant du produit dans le catalogue.")]
        [SerializeField] private string productId = "";
        [Tooltip("Endroits où d'autres pièces, des vis ou des câbles se fixent. Leur nom commence par « Point_ ».")]
        [SerializeField] private Transform[] points = Array.Empty<Transform>();
        [Tooltip("Hélices. Leur nom donne leur axe : « Rotor_x_1 ».")]
        [SerializeField] private Transform[] rotors = Array.Empty<Transform>();
        [Tooltip("Boîtier uniquement : panneau latéral amovible.")]
        [SerializeField] private Transform panel;
        [Tooltip("Porte sur charnières au lieu d'un panneau amovible : elle reste visible, ouverte.")]
        [SerializeField] private bool isHinged;
        [Tooltip("Axe des charnières, dans le repère du modèle.")]
        [SerializeField] private Vector3 hinge;
        [Tooltip("Matériaux qui s'éteignent avec la machine.")]
        [SerializeField] private Material[] lightMaterials = Array.Empty<Material>();

        [Tooltip("Encombrement, dans le repère du modèle.")]
        [SerializeField] private Vector3 boundsCenter;
        [SerializeField] private Vector3 boundsSize = Vector3.one * 0.1f;

        private readonly List<(Renderer Renderer, int Index)> _lights = new List<(Renderer, int)>();
        private MaterialPropertyBlock _dark;
        private Vector3 _panelRest;
        private bool _running;
        private float _lightDelay;
        private bool _areLightsOn = true;
        private bool _closed;
        private float _speed;
        private float _panelOpen = 1f;

        /// <summary>Le panneau vient de se poser contre le boîtier.</summary>
        public event Action Closed;

        public string ProductId => productId;

        /// <summary>Vrai quand le panneau est posé, ou s'il n'y en a pas.</summary>
        public bool IsShut => panel == null || _panelOpen <= 0f;

        /// <summary>Encombrement, dans le repère du modèle.</summary>
        public Bounds Bounds => new Bounds(boundsCenter, boundsSize);

        /// <summary>Pose le modèle au milieu de son parent, face visible vers le plafond ou debout. Renvoie son encombrement.</summary>
        public Vector3 Rest(bool lying)
        {
            Quaternion rotation = lying ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            Vector3 size = lying ? new Vector3(boundsSize.x, boundsSize.z, boundsSize.y) : boundsSize;
            transform.SetLocalPositionAndRotation(new Vector3(0f, size.y / 2f, 0f) - rotation * boundsCenter, rotation);
            return size;
        }

        /// <summary>Boîtier : remet ou retire le panneau latéral.</summary>
        public void SetClosed(bool closed, bool animate)
        {
            _closed = closed;
            if (animate || panel == null) return;
            _panelOpen = closed ? 0f : 1f;
            PlacePanel();
        }

        /// <summary>Endroit de fixation, par exemple « Motherboard » sur un boîtier. Null s'il n'existe pas.</summary>
        public Transform Point(string pointName) => Array.Find(points, point => point.name == "Point_" + pointName);

        /// <param name="lightDelay">À l'allumage, temps avant que ses lumières s'éveillent, en secondes.</param>
        public void SetRunning(bool running, float lightDelay = 0f)
        {
            if (running == _running) return;
            _running = running;
            _lightDelay = running ? lightDelay : 0f;
            if (_lightDelay <= 0f) ShowLights(running);
        }

        private void ShowLights(bool on)
        {
            if (on == _areLightsOn) return;
            _areLightsOn = on;
            foreach ((Renderer item, int index) in _lights) item.SetPropertyBlock(on ? null : _dark, index);
        }

        private void Awake()
        {
            _dark = new MaterialPropertyBlock();
            _dark.SetColor(EmissionColor, Color.black);
            foreach (Renderer item in GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = item.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (Array.IndexOf(lightMaterials, materials[i]) >= 0) _lights.Add((item, i));
            }
            if (panel != null)
            {
                _panelRest = panel.localPosition;
                PlacePanel();
            }
            ShowLights(false);
        }

        private void Update()
        {
            _speed = Mathf.MoveTowards(_speed, _running ? FanSpeed : 0f, FanSpeed / FanSeconds * Time.deltaTime);
            if (_speed > 0f)
                foreach (Transform rotor in rotors)
                {
                    Vector3 axis = rotor.name[6] == 'x' ? transform.right : rotor.name[6] == 'y' ? transform.up : transform.forward;
                    rotor.Rotate(axis, _speed * Time.deltaTime, Space.World);
                }

            if (_lightDelay > 0f)
            {
                _lightDelay -= Time.deltaTime;
                // Elles clignotent une fois avant de rester allumées.
                ShowLights(_lightDelay <= 0f || _lightDelay < FlickerSeconds && _lightDelay > FlickerSeconds * 0.55f);
            }

            if (panel == null) return;
            float target = _closed ? 0f : 1f;
            if (Mathf.Approximately(_panelOpen, target)) return;
            _panelOpen = Mathf.MoveTowards(_panelOpen, target, Time.deltaTime / PanelSeconds);
            PlacePanel();
            if (_panelOpen <= 0f) Closed?.Invoke();
        }

        private void PlacePanel()
        {
            if (isHinged)
            {
                float t = _panelOpen * _panelOpen * (3f - 2f * _panelOpen);
                Quaternion turn = Quaternion.Euler(0f, DoorAngle * t, 0f);
                panel.SetLocalPositionAndRotation(hinge + turn * (_panelRest - hinge), turn);
                return;
            }
            panel.gameObject.SetActive(_panelOpen < 1f);
            // Il se retire vers le joueur, du côté ouvert.
            panel.position = panel.parent.TransformPoint(_panelRest) - transform.forward * (PanelTravel * _panelOpen * _panelOpen);
        }
    }
}
