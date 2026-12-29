using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Poissons d'un aquarium : chacun fait ses longueurs à son rythme et se retourne au bout.</summary>
    public sealed class Shoal : MonoBehaviour
    {
        [SerializeField] private Transform[] fish = System.Array.Empty<Transform>();
        [Tooltip("Demi-longueur et demi-profondeur de l'eau, en mètres.")]
        [SerializeField] private Vector2 room = new Vector2(1.05f, 0.14f);

        private Vector3[] _home;
        private float[] _angle;
        private Camera _camera;

        private void Awake()
        {
            _home = System.Array.ConvertAll(fish, item => item.localPosition);
            _angle = new float[fish.Length];
        }

        private void Update()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null || (_camera.transform.position - transform.position).sqrMagnitude > 400f) return; // trop loin pour les voir
            float t = Time.time;
            for (int i = 0; i < fish.Length; i++)
            {
                float pace = 0.22f + 0.05f * (i * 37 % 7), phase = t * pace + i * 1.7f, along = Mathf.Sin(phase), way = Mathf.Cos(phase);
                fish[i].localPosition = new Vector3(along * room.x, _home[i].y + 0.05f * Mathf.Sin(t * 0.7f + i), Mathf.Clamp(_home[i].z + 0.06f * Mathf.Sin(t * 0.43f + i * 2f), -room.y, room.y));
                // Le modèle regarde vers +X. Il frétille de la queue en avançant.
                _angle[i] = Mathf.MoveTowards(_angle[i], way >= 0f ? 0f : 180f, Time.deltaTime * 240f);
                fish[i].localRotation = Quaternion.Euler(0f, _angle[i] + Mathf.Sin(t * (7f + i % 3) + i) * 9f * Mathf.Abs(way), 0f);
            }
        }
    }
}
