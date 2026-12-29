using System.Collections;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Ferry du port. On monte à bord à pied ou au volant ; il lève sa rampe, sonne et prend le large avec le joueur, vu du quai.
    /// L'avant est vers +Z, la rampe vers -Z.
    /// </summary>
    [DefaultExecutionOrder(500)] // après la caméra du joueur et du véhicule
    public sealed class FerryView : MonoBehaviour
    {
        private const float RampSeconds = 1.6f, SailSeconds = 6f, Pulling = 1.5f, RampClosed = 78f, HornPitch = 0.4f;

        [Tooltip("Rampe arrière, qui pivote autour de sa charnière.")]
        [SerializeField] private Transform ramp;
        [Tooltip("D'où l'on regarde le départ, dans le repère du quai.")]
        [SerializeField] private Vector3 lookout = new Vector3(-13f, 5.2f, -7f);

        private Vector3 _dock, _eye;
        private Quaternion _facing;
        private Camera _view;

        public bool IsSailing { get; private set; }

        /// <summary>Lève la rampe et part. Se termine quand l'écran de voyage peut s'afficher.</summary>
        internal IEnumerator Sail(LocalGame game)
        {
            IsSailing = true;
            (_dock, _facing, _eye) = (transform.position, transform.rotation, transform.TransformPoint(lookout));
            _view = game.Player.ViewCamera;
            game.Player.Input.SetGameplayEnabled(false);
            game.Player.HeldItem.CarryPoint.gameObject.SetActive(false);
            TownLife town = FindFirstObjectByType<TownLife>();
            if (town != null) HoldTraffic(town);
            game.Notifications.Post("Bienvenue à bord ! Prochain arrêt : la ville.");
            game.Sounds.PlayAt(SoundId.Klaxon, transform.TransformPoint(0f, 9f, 18f), 1f, HornPitch);
            for (float time = 0f; time < RampSeconds; time += Time.deltaTime)
            {
                ramp.localRotation = Quaternion.Euler(RampClosed * Mathf.SmoothStep(0f, 1f, time / RampSeconds), 0f, 0f);
                yield return null;
            }
            ramp.localRotation = Quaternion.Euler(RampClosed, 0f, 0f);

            Vector3 way = _facing * Vector3.forward;
            for (float time = 0f; time < SailSeconds; time += Time.deltaTime)
            {
                Vector3 place = _dock + way * (Pulling * time * time * 0.5f) + Vector3.up * (0.07f * Mathf.Sin(time * 1.3f)), moved = place - transform.position;
                transform.SetPositionAndRotation(place, _facing * Quaternion.Euler(0.5f * Mathf.Sin(time * 1.1f), 0f, 0.9f * Mathf.Sin(time * 0.9f)));
                game.Player.Carry(moved);
                yield return null;
            }
        }

        /// <summary>Plus personne n'avance sur le quai ; les voitures déjà dans la cale partent avec lui.</summary>
        private void HoldTraffic(TownLife town)
        {
            Vector3 edge = transform.TransformPoint(0f, 0f, -1f);
            town.Close(edge);
            foreach (TrafficCar car in town.Cars)
                if (transform.InverseTransformPoint(car.transform.position).z > -3f) car.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!IsSailing) return;
            Quaternion look = Quaternion.LookRotation(transform.TransformPoint(0f, 3.6f, 14f) - _eye);
            _view.transform.SetPositionAndRotation(_eye, look);
        }
    }
}
