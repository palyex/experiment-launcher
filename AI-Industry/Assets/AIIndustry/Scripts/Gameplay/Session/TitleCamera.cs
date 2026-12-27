using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Filme la maison du joueur depuis la rue pendant le menu d'accueil, à l'heure et par le temps qu'il fait dans sa partie.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class TitleCamera : MonoBehaviour
    {
        [Tooltip("Décale la maison vers la droite : le menu est à gauche.")]
        [SerializeField] private float turn = -13f;
        [SerializeField] private float step = 2f;
        [SerializeField] private float sway = 0.35f;

        private Transform _place;
        private Camera _eyes;

        public void Show(PlayerSpaceView space, Camera eyes)
        {
            _place = space.Preview.Place(StyleTarget.Facade);
            _eyes = eyes;
            _eyes.enabled = false;
            GetComponent<Camera>().enabled = true;
            LateUpdate();
        }

        public void Hide()
        {
            if (_eyes == null) return;
            _eyes.enabled = true;
            _eyes = null;
            GetComponent<Camera>().enabled = false;
        }

        // Un balancement très lent : l'image vit, sans distraire.
        private void LateUpdate()
        {
            if (_eyes == null) return;
            float time = Time.unscaledTime * 0.16f;
            Vector3 drift = new Vector3(Mathf.Sin(time) * sway, Mathf.Sin(time * 1.7f) * sway * 0.25f, -step);
            transform.SetPositionAndRotation(_place.TransformPoint(drift), Quaternion.Euler(-3f, _place.eulerAngles.y + turn - Mathf.Sin(time) * 0.8f, 0f));
        }
    }
}
