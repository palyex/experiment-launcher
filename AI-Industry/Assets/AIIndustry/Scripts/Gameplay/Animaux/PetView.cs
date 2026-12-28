using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Un animal et ses gestes : il marche, sautille, se dandine ou vole selon son espèce, regarde autour de lui et remue la queue.
    /// Les pièces viennent d'Outils/blender/animaux.py.
    /// </summary>
    public sealed class PetView : MonoBehaviour
    {
        private const float StepsPerMeter = 5.2f;

        [SerializeField] private string petId = "";
        [Tooltip("Tout l'animal : il monte et descend avec ses pas.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [Tooltip("Avant gauche, avant droite, arrière gauche, arrière droite.")]
        [SerializeField] private Transform[] legs = System.Array.Empty<Transform>();
        [SerializeField] private Transform tail;
        [Tooltip("Gauche puis droite, ou vide.")]
        [SerializeField] private Transform[] wings = System.Array.Empty<Transform>();
        [Tooltip("Petites ailes de poulailler : elles restent le long du corps tant qu'il ne vole pas.")]
        [SerializeField] private bool foldsWings;

        [Tooltip("Hauteur de vol, en mètres. Zéro : il reste posé.")]
        [SerializeField] private float hover = 0.75f;

        private float _walk, _pace, _look, _lookGoal, _nextLook, _joy, _height, _offset;
        private PetMove _move;

        public string PetId => petId;

        /// <summary>Le pose, pour le regarder de près. L'abeille n'a rien pour se poser : elle vole bas.</summary>
        public void Settle() => hover = petId == "abeille" ? 0.22f : 0f;

        private void Awake()
        {
            PetDefinition pet = PetCatalog.Find(petId);
            _move = pet?.Move ?? PetMove.Walk;
            transform.localScale = Vector3.one * (pet?.Size ?? 1f);
            _offset = Random.value * 10f;
        }

        /// <summary>Petit saut de joie.</summary>
        public void Cheer() => _joy = 1f;

        /// <summary>Une image d'animation.</summary>
        /// <param name="speed">Vitesse au sol, en mètres par seconde.</param>
        public void Animate(float speed, float seconds)
        {
            float time = Time.time + _offset, blend = 1f - Mathf.Exp(-8f * seconds), size = transform.localScale.x;
            _pace = Mathf.Lerp(_pace, Mathf.Clamp01(speed / 1.4f), blend);
            _walk += speed * seconds * StepsPerMeter / size;
            _joy = Mathf.MoveTowards(_joy, 0f, seconds * 0.8f);
            bool flies = _move == PetMove.Fly && hover > 0f;
            _height = Mathf.Lerp(_height, flies ? hover / size : 0f, blend * 0.5f);

            float stride = Mathf.Sin(_walk) * 32f * _pace, lift = 0f, roll = 0f, pitch = 0f;
            switch (_move)
            {
                case PetMove.Hop:
                    float hop = Mathf.Abs(Mathf.Sin(_walk * 0.5f));
                    lift = hop * 0.13f * _pace;
                    pitch = Mathf.Cos(_walk * 0.5f) * Mathf.Sign(Mathf.Sin(_walk * 0.5f)) * -13f * _pace;
                    break;
                case PetMove.Waddle:
                    roll = Mathf.Sin(_walk) * 9f * _pace;
                    lift = Mathf.Abs(Mathf.Cos(_walk)) * 0.018f * _pace;
                    break;
                case PetMove.Fly when flies:
                    lift = _height + Mathf.Sin(time * 2.3f) * 0.045f;
                    pitch = _pace * 14f;
                    break;
                default:
                    lift = Mathf.Abs(Mathf.Cos(_walk)) * 0.02f * _pace;
                    break;
            }
            if (_joy > 0f) lift += Mathf.Abs(Mathf.Sin(_joy * Mathf.PI * 3f)) * 0.16f;
            body.localPosition = new Vector3(0f, lift, 0f);
            body.localRotation = Quaternion.Euler(pitch, 0f, roll);
            body.localScale = new Vector3(1f, 1f + Mathf.Sin(time * 2.1f) * 0.008f, 1f); // il respire

            for (int i = 0; i < legs.Length; i++)
            {
                float swing = _move == PetMove.Hop ? (i < 2 ? -1f : 1f) * Mathf.Sin(_walk * 0.5f) * 30f * _pace : (i == 0 || i == 3 ? 1f : -1f) * stride;
                legs[i].localRotation = Quaternion.Euler(flies ? 24f : swing, 0f, 0f);
            }

            _nextLook -= seconds;
            if (_nextLook <= 0f)
            {
                _nextLook = Random.Range(1.2f, 4.5f);
                _lookGoal = _pace > 0.2f ? 0f : Random.Range(-32f, 32f);
            }
            _look = Mathf.Lerp(_look, _lookGoal, 1f - Mathf.Exp(-3.5f * seconds));
            head.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f) * 2.5f - pitch * 0.7f, _look, Mathf.Sin(time * 0.7f) * 4f);
            tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * (5f + 7f * Mathf.Max(_pace, _joy))) * (12f + 16f * Mathf.Max(_pace, _joy)), 0f);
            for (int i = 0; i < wings.Length; i++)
            {
                float beat = flies ? Mathf.Sin(time * (petId == "abeille" ? 62f : 17f)) * (petId == "abeille" ? 22f : 34f) + (foldsWings ? 58f : 4f) : Mathf.Max(0f, _joy) * Mathf.Abs(Mathf.Sin(time * 22f)) * 55f + 3f;
                wings[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * beat);
            }
        }
    }
}
