using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Place d'une pièce dans la machine. Elle suit le modèle qui la porte : le processeur se pose sur le support
    /// de la carte mère choisie. Une pièce ajoutée part de la main du joueur, fait le geste de sa catégorie (PartGesture), puis ses vis se serrent.
    /// </summary>
    public sealed class PartSlot : MonoBehaviour
    {
        private const float FlySeconds = 0.36f, LeaveSeconds = 0.26f, ScrewSeconds = 0.27f, ScrewDelay = 0.37f, FlashSeconds = 0.45f, PasteSeconds = 1.15f, ToolSeconds = 0.2f;
        private const float ScrewTravel = 0.035f, ScrewHead = 0.0012f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private ComponentCategory category;
        [Tooltip("Place de la pièce qui porte celle-ci. Vide pour le boîtier.")]
        [SerializeField] private PartSlot support;
        [Tooltip("Vis posée sur chaque point « Vis » du modèle.")]
        [SerializeField] private GameObject screw;
        [Tooltip("Tournevis et seringue, copiés quand cette place en a besoin.")]
        [SerializeField] private AssemblyTools tools;
        [Tooltip("Vrai dans une baie : les pièces y coulissent comme des tiroirs.")]
        [SerializeField] private bool isServer;
        [Tooltip("Aperçu de la pièce tenue en main, à sa future place.")]
        [SerializeField] private Material hologram;

        private readonly List<Transform> _screws = new List<Transform>();
        private IReadOnlyHardwareItem _shown;
        private Transform _hand;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private Transform _leaving;
        private Vector3 _leavingStart;
        private float _leaveTime;
        private float _time = float.MaxValue;
        private PartGesture _gesture;
        private int _stepsDone;
        private int _tightened;
        private int _seated;
        private ProductModel _preview;
        private GameObject _flash;
        private float _flashTime;
        private MaterialPropertyBlock _tint;
        private AssemblyTools _tools;
        private bool _hasPaste;

        public ComponentCategory Category => category;
        public ProductModel Model { get; private set; }

        /// <summary>Vrai pendant que la pièce arrive ou se visse.</summary>
        public bool IsMoving => _time < FlySeconds + Gesture.Seconds + (_screws.Count > 0 ? 2f * ToolSeconds + ScrewDelay * _screws.Count : 0f);

        /// <summary>Outils au travail en ce moment, ou rien.</summary>
        public AssemblyTools Tools => _tools;

        private PartGesture Gesture => _gesture ??= PartGesture.For(category, isServer);

        /// <summary>Son à faire entendre au moment exact du contact.</summary>
        public event Action<SoundId, Vector3> SoundEmitted;

        /// <summary>La pièce touche. Donne la force du choc, de 0 à 1, et si elle est maintenant en place.</summary>
        public event Action<PartSlot, float, bool> Touched;

        /// <summary>Une vis arrive au bout de son trou.</summary>
        public event Action<PartSlot, Vector3> Tightened;

        /// <summary>Main d'où viennent les pièces et où elles repartent.</summary>
        public void SetHand(Transform hand) => _hand = hand;

        public void Show(IReadOnlyHardwareItem item, bool animate)
        {
            Follow();
            if (item == _shown) return;
            _shown = item;
            if (Model != null) TakeAway(animate);
            _screws.Clear();
            Model = item != null ? models.Create(item.Product, transform) : null;
            // Un boîtier vient d'être posé exactement là : il n'a pas de trajet à faire.
            bool flies = animate && support != null;
            _hasPaste = flies && category == ComponentCategory.Cooler && !isServer;
            if (_tools != null) _tools.HideAll();
            _time = Model != null && animate ? _hasPaste ? -PasteSeconds : flies ? 0f : FlySeconds : float.MaxValue;
            _stepsDone = animate ? 1 : Gesture.Steps.Length;
            _tightened = _seated = 0;
            if (Model == null) return;
            for (int i = 1; Model.Point("Vis" + i) is Transform hole; i++)
            {
                Transform placed = Instantiate(screw, hole, false).transform;
                placed.gameObject.SetActive(!animate);
                _screws.Add(placed);
            }
            if (!animate) return;
            if (_tools == null && (_hasPaste || _screws.Count > 0))
            {
                _tools = Instantiate(tools, transform, false);
                _tools.gameObject.SetActive(true);
            }
            (_fromPosition, _fromRotation) = _hand != null ? (_hand.position, _hand.rotation) : (transform.position + Vector3.up * 0.3f, transform.rotation);
            Pose(_time);
        }

        /// <summary>Montre où ira la pièce que le joueur tient, ou rien.</summary>
        public void Preview(ProductDefinition product)
        {
            Follow();
            if (_preview != null && product != null && _preview.ProductId == product.Id) return;
            if (_preview != null) Destroy(_preview.gameObject);
            _preview = product != null ? Copy(product) : null;
        }

        /// <summary>Se place où la pièce porteuse va se poser, même si elle est encore en vol.</summary>
        private void Follow()
        {
            if (support != null && support.Model != null && support.Model.Point(category.ToString()) is Transform point)
                transform.position = support.transform.TransformPoint(support.Model.transform.InverseTransformPoint(point.position));
        }

        private ProductModel Copy(ProductDefinition product)
        {
            ProductModel copy = models.Create(product, transform);
            Hologram.Paint(copy.gameObject, hologram);
            return copy;
        }

        private void TakeAway(bool animate)
        {
            if (_leaving != null) Destroy(_leaving.gameObject);
            _leaving = null;
            if (animate)
            {
                _leaving = Model.transform;
                _leavingStart = _leaving.position;
                _leaveTime = 0f;
            }
            else Destroy(Model.gameObject);
        }

        private void Update()
        {
            if (_leaving != null)
            {
                _leaveTime += Time.deltaTime / LeaveSeconds;
                Vector3 lifted = _leavingStart + Vector3.up * 0.12f;
                _leaving.position = _leaveTime < 0.35f ? Vector3.Lerp(_leavingStart, lifted, _leaveTime / 0.35f)
                    : Vector3.Lerp(lifted, _hand != null ? _hand.position : lifted, (_leaveTime - 0.35f) / 0.65f);
                if (_leaveTime >= 1f)
                {
                    Destroy(_leaving.gameObject);
                    _leaving = null;
                }
            }
            if (_flash != null) Fade();
            if (Model == null || !IsMoving) return;
            _time += Time.deltaTime;
            Pose(_time);
        }

        private void Pose(float time)
        {
            Transform model = Model.transform;
            if (time < 0f)
            {
                // La pièce attend dans la main pendant que l'on met la pâte.
                if (_hand != null) (_fromPosition, _fromRotation) = (_hand.position, _hand.rotation);
                model.SetPositionAndRotation(_fromPosition, _fromRotation);
                SpreadPaste(1f + time / PasteSeconds);
                return;
            }
            if (_hasPaste) _tools.HideSyringe();
            if (time < FlySeconds)
            {
                float t = time / FlySeconds, ease = 1f - (1f - t) * (1f - t) * (1f - t);
                // De la main vers le dessus de sa place, en arc de cercle.
                (Vector3 start, Quaternion tilt) = Gesture.At(0f, out _);
                model.position = Vector3.Lerp(_fromPosition, transform.TransformPoint(start), ease) + Vector3.up * (0.09f * Mathf.Sin(ease * Mathf.PI));
                model.rotation = Quaternion.Slerp(_fromRotation, transform.rotation * tilt, ease);
                return;
            }
            (Vector3 place, Quaternion rotation) = Gesture.At(time - FlySeconds, out int done);
            model.SetLocalPositionAndRotation(place, rotation);
            if (_hasPaste && _stepsDone < Gesture.Steps.Length) _tools.ShowPaste(transform.position, transform.rotation, 1f, Mathf.InverseLerp(0.012f, 0f, -place.z));
            while (_stepsDone < done)
            {
                PartGesture.Step step = Gesture.Steps[_stepsDone++];
                bool isLast = _stepsDone == Gesture.Steps.Length;
                if (step.Strength > 0f || isLast) Touched?.Invoke(this, step.Strength, isLast);
                if (step.Sound.HasValue) SoundEmitted?.Invoke(step.Sound.Value, transform.position);
                if (isLast && _hasPaste) _tools.HidePaste(); // elle est sous le ventirad
                if (isLast) Glow();
            }
            if (done < Gesture.Steps.Length) return;

            float elapsed = time - FlySeconds - Gesture.Seconds - ToolSeconds;
            if (_screws.Count > 0) MoveScrewdriver(elapsed);
            for (int i = 0; i < _screws.Count; i++)
            {
                float turn = Mathf.Clamp01((elapsed - i * ScrewDelay) / ScrewSeconds);
                _screws[i].gameObject.SetActive(turn > 0f);
                _screws[i].SetLocalPositionAndRotation(new Vector3(0f, 0f, -ScrewTravel * (1f - turn)), Quaternion.Euler(0f, 0f, turn * 1080f));
                if (turn >= 1f && i >= _seated)
                {
                    _seated = i + 1;
                    Tightened?.Invoke(this, _screws[i].position);
                }
                if (turn <= 0f || i < _tightened) continue;
                _tightened = i + 1;
                SoundEmitted?.Invoke(SoundId.Visser, _screws[i].position);
            }
        }

        /// <summary>La seringue vient de la main, dépose une noix de pâte au milieu du processeur, puis repart.</summary>
        private void SpreadPaste(float share)
        {
            float there = Mathf.SmoothStep(0f, 1f, share / 0.28f) * Mathf.SmoothStep(0f, 1f, (1f - share) / 0.24f), pressed = Mathf.InverseLerp(0.3f, 0.74f, share);
            Quaternion leaning = transform.rotation * Quaternion.Euler(-16f, 12f, 0f);
            Vector3 tip = transform.position - transform.forward * (0.0008f + 0.0032f * pressed);
            Vector3 hand = _hand != null ? _hand.position : tip - transform.forward * 0.25f;
            _tools.ShowSyringe(Vector3.Lerp(hand, tip, there), leaning, pressed);
            _tools.ShowPaste(transform.position, transform.rotation, pressed, 0f);
        }

        /// <summary>Le tournevis arrive de la main, serre chaque vis, passe à la suivante en se relevant un peu, puis s'en va.</summary>
        private void MoveScrewdriver(float elapsed)
        {
            int last = _screws.Count - 1;
            if (elapsed >= ScrewDelay * _screws.Count + ToolSeconds)
            {
                _tools.HideScrewdriver();
                return;
            }
            int index = Mathf.Clamp(Mathf.FloorToInt(elapsed / ScrewDelay), 0, last);
            float moment = elapsed - index * ScrewDelay;
            (Vector3 tip, Quaternion rotation) = OnScrew(index, moment);
            if (moment > ScrewSeconds && index < last)
            {
                float travel = Mathf.SmoothStep(0f, 1f, (moment - ScrewSeconds) / (ScrewDelay - ScrewSeconds));
                (Vector3 next, Quaternion turned) = OnScrew(index + 1, 0f);
                tip = Vector3.Lerp(tip, next, travel) - transform.forward * (0.02f * Mathf.Sin(travel * Mathf.PI));
                rotation = Quaternion.Slerp(rotation, turned, travel);
            }
            float away = elapsed < 0f ? -elapsed / ToolSeconds : Mathf.Max(0f, elapsed - ScrewDelay * last - ScrewSeconds) / (ScrewDelay - ScrewSeconds + ToolSeconds);
            if (away > 0f) tip = Vector3.Lerp(tip, _hand != null ? _hand.position : tip - transform.forward * 0.25f, away * away);
            _tools.ShowScrewdriver(tip, rotation, 1080f * Mathf.Clamp01(moment / ScrewSeconds));
        }

        private (Vector3 Tip, Quaternion Rotation) OnScrew(int index, float moment)
        {
            Transform hole = _screws[index].parent;
            float left = ScrewTravel * (1f - Mathf.Clamp01(moment / ScrewSeconds)) + ScrewHead;
            return (hole.position - hole.forward * left, hole.rotation);
        }

        /// <summary>Bref éclat blanc de toute la pièce, à l'instant où elle s'enclenche.</summary>
        public void Glow()
        {
            if (_flash != null) Destroy(_flash);
            _flash = Copy(_shown.Product).gameObject;
            _flash.transform.localScale = Vector3.one * 1.004f;
            _flashTime = 0f;
            Fade();
        }

        private void Fade()
        {
            _flashTime += Time.deltaTime / FlashSeconds;
            if (_flashTime >= 1f)
            {
                Destroy(_flash);
                _flash = null;
                return;
            }
            _tint ??= new MaterialPropertyBlock();
            _tint.SetColor(BaseColor, new Color(1f, 1f, 1f, 0.55f * (1f - _flashTime) * (1f - _flashTime)));
            foreach (Renderer item in _flash.GetComponentsInChildren<Renderer>()) item.SetPropertyBlock(_tint);
        }
    }
}
