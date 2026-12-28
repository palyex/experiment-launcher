using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Outils que l'on voit travailler pendant le montage : tournevis et seringue de pâte thermique.
    /// Leur pointe est à l'origine et ils partent vers -Z, du côté du joueur. PartSlot décide où ils vont.
    /// </summary>
    public sealed class AssemblyTools : MonoBehaviour
    {
        private const float PressTravel = 0.013f, FlatWidth = 2.3f, FlatHeight = 0.12f;

        [SerializeField] private Transform screwdriver;
        [SerializeField] private Transform syringe;
        [Tooltip("Piston de la seringue, enfant de celle-ci.")]
        [SerializeField] private Transform plunger;
        [SerializeField] private Transform paste;

        public bool IsScrewing => screwdriver.gameObject.activeSelf;
        public bool HasPaste => paste.gameObject.activeSelf;

        private void Awake() => HideAll();

        public void HideAll()
        {
            screwdriver.gameObject.SetActive(false);
            syringe.gameObject.SetActive(false);
            paste.gameObject.SetActive(false);
        }

        /// <param name="turn">Angle du manche, en degrés.</param>
        public void ShowScrewdriver(Vector3 tip, Quaternion rotation, float turn)
        {
            screwdriver.gameObject.SetActive(true);
            screwdriver.SetPositionAndRotation(tip, rotation * Quaternion.Euler(0f, 0f, turn));
        }

        public void HideScrewdriver() => screwdriver.gameObject.SetActive(false);

        /// <param name="pressed">Course du piston, de 0 à 1.</param>
        public void ShowSyringe(Vector3 tip, Quaternion rotation, float pressed)
        {
            syringe.gameObject.SetActive(true);
            syringe.SetPositionAndRotation(tip, rotation);
            plunger.localPosition = new Vector3(0f, 0f, PressTravel * pressed);
        }

        public void HideSyringe() => syringe.gameObject.SetActive(false);

        /// <param name="amount">Pâte sortie de la seringue, de 0 à 1.</param>
        /// <param name="crushed">De 0 (en noix) à 1 (étalée sous le ventirad).</param>
        public void ShowPaste(Vector3 position, Quaternion rotation, float amount, float crushed)
        {
            paste.gameObject.SetActive(amount > 0.02f);
            paste.SetPositionAndRotation(position, rotation);
            float wide = Mathf.Sqrt(Mathf.Clamp01(amount)) * Mathf.Lerp(1f, FlatWidth, crushed);
            paste.localScale = new Vector3(wide, wide, Mathf.Clamp01(amount) * Mathf.Lerp(1f, FlatHeight, crushed));
        }

        public void HidePaste() => paste.gameObject.SetActive(false);
    }
}
