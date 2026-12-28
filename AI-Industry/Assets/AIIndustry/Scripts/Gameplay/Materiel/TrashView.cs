using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Poubelle de recyclage : son couvercle se soulève et les cartons pliés tombent dedans, l'un après l'autre.</summary>
    public sealed class TrashView : HardwareInteractable
    {
        private const float FallSeconds = 0.38f, FallDelay = 0.09f, LidAngle = 105f, LidSpeed = 420f;

        [SerializeField] private Transform lid;
        [Tooltip("Ouverture de la poubelle.")]
        [SerializeField] private Transform mouth;
        [SerializeField] private CartonView carton;

        private readonly List<(Transform Carton, Vector3 From, float Start)> _falling = new List<(Transform, Vector3, float)>();
        private float _angle;
        private int _carried;

        private int CarriedBoxes => Hardware.EmptyBoxes.Count(box => box.IsCarried);

        public override bool IsAvailable => Hardware.Hands == HandsContent.EmptyBoxes || Hardware.Hands == HandsContent.Empty;
        public override string ActionText => _carried > 0 ? "Jeter" : "Regarder";
        public override string DisplayName => _carried > 1 ? $"les {_carried} cartons" : _carried == 1 ? "le carton" : "la poubelle";

        public override void Refresh() => _carried = CarriedBoxes;

        public override void Interact(IGameGateway gateway)
        {
            if (_carried == 0)
            {
                Context.Notifications.Post("Bac à cartons. Pliez vos cartons vides et apportez-les ici.");
                return;
            }
            IReadOnlyEmptyBox[] contents = Hardware.EmptyBoxes.Where(box => box.IsCarried).ToArray();
            gateway.Send(new ThrowBoxesCommand());
            if (CarriedBoxes > 0) return; // refusé
            Transform eyes = Camera.main != null ? Camera.main.transform : mouth;
            for (int i = 0; i < contents.Length; i++)
            {
                CartonView copy = Instantiate(carton, transform, false);
                copy.gameObject.SetActive(true);
                copy.Show(contents[i].Content, contents[i].IsLarge, CartonState.Flat, null);
                Vector3 from = eyes.position + eyes.forward * 0.6f + Vector3.down * 0.35f;
                copy.transform.position = from;
                _falling.Add((copy.transform, from, Time.time + 0.12f + i * FallDelay));
            }
        }

        private void Update()
        {
            _angle = Mathf.MoveTowards(_angle, _falling.Count > 0 ? LidAngle : 0f, LidSpeed * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(_angle, 0f, 0f);
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                (Transform item, Vector3 from, float start) = _falling[i];
                float t = Mathf.Clamp01((Time.time - start) / FallSeconds);
                item.position = Vector3.Lerp(from, mouth.position, t) + Vector3.up * (0.35f * Mathf.Sin(t * Mathf.PI));
                item.rotation = Quaternion.Slerp(transform.rotation, mouth.rotation * Quaternion.Euler(80f, 0f, 0f), t);
                if (t < 1f) continue;
                Destroy(item.gameObject);
                _falling.RemoveAt(i);
            }
        }
    }
}
