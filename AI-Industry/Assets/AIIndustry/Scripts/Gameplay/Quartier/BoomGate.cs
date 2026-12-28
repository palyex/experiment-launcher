using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Barrière automatique du bout de la rue : son bras se lève pour les voitures des habitants.</summary>
    public sealed class BoomGate : MonoBehaviour
    {
        private const float OpenAngle = 82f, Speed = 75f;

        [SerializeField] private Transform arm;
        [SerializeField] private float side = 1f;

        private float _angle;

        public bool IsOpen => _angle > OpenAngle - 5f;

        public void Move(bool open, float seconds)
        {
            _angle = Mathf.MoveTowards(_angle, open ? OpenAngle : 0f, Speed * seconds);
            arm.localRotation = Quaternion.Euler(side * _angle, 0f, 0f);
        }
    }
}
