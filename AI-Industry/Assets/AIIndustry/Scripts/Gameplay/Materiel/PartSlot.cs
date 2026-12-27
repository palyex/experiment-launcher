using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Place d'une pièce dans la machine. Elle suit le modèle qui la porte : le processeur se pose sur le support
    /// de la carte mère choisie. Une pièce ajoutée arrive en vol, se présente, s'enclenche, puis ses vis se serrent.
    /// </summary>
    public sealed class PartSlot : MonoBehaviour
    {
        private const float FlySeconds = 0.42f, SnapSeconds = 0.13f, LeaveSeconds = 0.3f, ScrewSeconds = 0.2f, ScrewDelay = 0.11f;
        private const float Hover = 0.055f, ScrewTravel = 0.03f;

        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private ComponentCategory category;
        [Tooltip("Place de la pièce qui porte celle-ci. Vide pour le boîtier.")]
        [SerializeField] private PartSlot support;
        [Tooltip("Vis posée sur chaque point « Vis » du modèle.")]
        [SerializeField] private GameObject screw;

        private readonly List<Transform> _screws = new List<Transform>();
        private IReadOnlyHardwareItem _shown;
        private Transform _leaving;
        private Vector3 _leavingStart;
        private float _leaveTime;
        private float _time = float.MaxValue;
        private bool _landed;
        private int _tightened;

        public ComponentCategory Category => category;
        public ProductModel Model { get; private set; }

        /// <summary>Vrai pendant que la pièce arrive ou se visse.</summary>
        public bool IsMoving => _time < FlySeconds + SnapSeconds + (_screws.Count > 0 ? ScrewSeconds + ScrewDelay * _screws.Count : 0f);

        /// <summary>Son à faire entendre au moment exact où le geste se termine.</summary>
        public event Action<SoundId, Vector3> SoundEmitted;

        public void Show(IReadOnlyHardwareItem item, bool animate)
        {
            if (support != null && support.Model != null && support.Model.Point(category.ToString()) is Transform point) transform.position = point.position;
            if (item == _shown) return;
            _shown = item;
            if (Model != null) TakeAway(animate);
            _screws.Clear();
            Model = item != null ? models.Create(item.Product, transform) : null;
            _time = Model != null && animate ? 0f : float.MaxValue;
            _landed = !animate;
            _tightened = 0;
            if (Model == null) return;
            for (int i = 1; Model.Point("Vis" + i) is Transform hole; i++)
            {
                Transform placed = Instantiate(screw, hole, false).transform;
                placed.gameObject.SetActive(!animate);
                _screws.Add(placed);
            }
            if (animate) Pose(0f);
        }

        private void TakeAway(bool animate)
        {
            if (_leaving != null) Destroy(_leaving.gameObject);
            _leaving = null;
            if (animate)
            {
                _leaving = Model.transform;
                _leavingStart = _leaving.localPosition;
                _leaveTime = 0f;
            }
            else Destroy(Model.gameObject);
        }

        private void Update()
        {
            if (_leaving != null)
            {
                _leaveTime += Time.deltaTime / LeaveSeconds;
                _leaving.localPosition = _leavingStart + new Vector3(0.12f, -0.05f, -0.4f) * (_leaveTime * _leaveTime);
                _leaving.localScale = Vector3.one * Mathf.Clamp01(1.6f - _leaveTime * 1.4f);
                if (_leaveTime >= 1f)
                {
                    Destroy(_leaving.gameObject);
                    _leaving = null;
                }
            }
            if (Model == null || !IsMoving) return;
            _time += Time.deltaTime;
            Pose(_time);
        }

        private void Pose(float time)
        {
            Transform model = Model.transform;
            var hover = new Vector3(0f, 0f, -Hover);
            if (time < FlySeconds)
            {
                float t = time / FlySeconds, ease = 1f - (1f - t) * (1f - t) * (1f - t);
                // Du plateau, en bas de l'écran, vers le dessus de sa place, en arc de cercle.
                model.localPosition = Vector3.Lerp(new Vector3(0.06f, -0.34f, -0.2f), hover, ease) + new Vector3(0f, 0f, -0.12f * Mathf.Sin(ease * Mathf.PI));
                model.localRotation = Quaternion.Slerp(Quaternion.Euler(24f, -16f, 10f), Quaternion.identity, ease);
                return;
            }
            float snap = Mathf.Clamp01((time - FlySeconds) / SnapSeconds);
            model.SetLocalPositionAndRotation(hover * (1f - snap * snap), Quaternion.identity);
            if (snap < 1f) return;
            if (!_landed)
            {
                _landed = true;
                SoundEmitted?.Invoke(category == ComponentCategory.Case || category == ComponentCategory.PowerSupply ? SoundId.Ranger : SoundId.Monter, transform.position);
            }

            float elapsed = time - FlySeconds - SnapSeconds;
            for (int i = 0; i < _screws.Count; i++)
            {
                float turn = Mathf.Clamp01((elapsed - i * ScrewDelay) / ScrewSeconds);
                _screws[i].gameObject.SetActive(turn > 0f);
                _screws[i].SetLocalPositionAndRotation(new Vector3(0f, 0f, -ScrewTravel * (1f - turn)), Quaternion.Euler(0f, 0f, turn * 1080f));
                if (turn <= 0f || i < _tightened) continue;
                _tightened = i + 1;
                SoundEmitted?.Invoke(SoundId.Visser, _screws[i].position);
            }
        }
    }
}
