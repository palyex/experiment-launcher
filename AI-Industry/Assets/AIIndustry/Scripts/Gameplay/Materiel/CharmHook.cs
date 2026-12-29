using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Charm accroché en haut du boîtier, devant la vitre. C'est un vrai pendule : il se balance quand on porte le PC,
    /// et se couche sur le panneau quand le PC est couché.
    /// </summary>
    [DefaultExecutionOrder(60)] // après le PC et les mains qui le portent
    public sealed class CharmHook : MonoBehaviour
    {
        private const float Size = 1.3f, Length = 0.058f, Step = 1f / 120f, Lost = 1.2f, Drag = 0.9f, Rub = 7f;
        private const float FromFront = 0.06f, FromTop = 0.02f, FromPanel = 0.007f;

        [SerializeField] private ProductModelLibrary models;

        private ProductModel _model;
        private Vector3 _bob, _before, _lastHook;
        private float _late;

        /// <summary>Charm accroché, ou null.</summary>
        public ProductModel Model => _model;

        /// <param name="box">Boîtier qui le porte, ou null.</param>
        /// <param name="swings">Vrai si l'on vient de l'accrocher : il se balance.</param>
        public void Show(ProductDefinition charm, ProductModel box, bool swings)
        {
            if (box == null) charm = null;
            if (box != null) transform.localPosition = PlaceOn(box);
            if ((_model != null ? _model.ProductId : null) == charm?.Id) return;
            if (_model != null) Destroy(_model.gameObject);
            _model = charm != null ? models.Create(charm, transform) : null;
            if (_model == null) return;
            _model.SetRunning(true); // ses petites lumières ne dépendent pas du PC
            Rest();
            if (swings) _before = _bob - (transform.parent.right * 0.5f - transform.parent.forward * 0.35f) * Step;
            Follow();
        }

        /// <summary>Un boîtier peut avoir son propre anneau ; sinon le charm pend au coin de la façade.</summary>
        private static Vector3 PlaceOn(ProductModel box)
        {
            if (box.Point("Charm") is Transform ring && ring != null) return box.transform.localPosition + ring.localPosition;
            Bounds bounds = box.Bounds;
            return box.transform.localPosition + new Vector3(bounds.max.x - FromFront, bounds.max.y - FromTop, bounds.min.z - FromPanel);
        }

        private float Reach => Length * Size * Mathf.Sqrt(transform.parent.lossyScale.x);

        private void Rest()
        {
            _lastHook = transform.position;
            _bob = _before = _lastHook + Vector3.down * Reach;
            _late = 0f;
        }

        private void LateUpdate()
        {
            if (_model == null) return;
            Vector3 hook = transform.position, start = _lastHook;
            if ((hook - start).sqrMagnitude > Lost * Lost)
            {
                Rest(); // le PC vient d'être posé ailleurs d'un coup
                Follow();
                return;
            }
            _late = Mathf.Min(_late + Time.deltaTime, Step * 12f);
            int steps = Mathf.FloorToInt(_late / Step);
            _late -= steps * Step;
            for (int i = 1; i <= steps; i++) Swing(Vector3.Lerp(start, hook, (float)i / steps));
            if (steps > 0) _lastHook = hook;
            Follow();
        }

        private void Swing(Vector3 hook)
        {
            Vector3 outside = -transform.parent.forward, speed = (_bob - _before) / Step;
            bool touches = Vector3.Dot(_bob - hook, outside) < 0.001f;
            speed += Physics.gravity * Step;
            speed *= 1f - (touches ? Rub : Drag) * Step;
            _before = _bob;
            _bob += speed * Step;
            float depth = Vector3.Dot(_bob - hook, outside);
            if (depth < 0f) _bob -= outside * depth; // le panneau l'arrête
            _bob = hook + (_bob - hook).normalized * Reach;
        }

        private void Follow()
        {
            Transform chassis = transform.parent;
            Vector3 up = (transform.position - _bob).normalized, ahead = Vector3.ProjectOnPlane(chassis.forward, up);
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.ProjectOnPlane(chassis.up, up);
            _model.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(ahead, up));
            float scale = chassis.lossyScale.x;
            _model.transform.localScale = Vector3.one * (Size / Mathf.Sqrt(Mathf.Max(0.01f, scale))); // sur un mini PC, il reste assez grand pour qu'on le reconnaisse
        }

        private void OnEnable()
        {
            if (_model != null) Rest();
        }
    }
}
