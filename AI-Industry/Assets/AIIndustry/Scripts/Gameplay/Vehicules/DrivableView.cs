using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce que l'on conduit : un véhicule dans la rue, ou le chariot élévateur chez soi. L'avant est vers +Z, l'origine au sol.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public abstract class DrivableView : Interactable
    {
        /// <summary>Ce qui arrête un véhicule : tout, y compris les murs invisibles, rangés dans « Ignore Raycast ».</summary>
        protected const int Solid = Physics.DefaultRaycastLayers | Physics.IgnoreRaycastLayer;

        private static readonly Collider[] s_touching = new Collider[24];

        [Tooltip("Là où se tient le conducteur : le point entre ses pieds quand il est debout.")]
        [SerializeField] private Transform seat;
        [Tooltip("Vrai si le conducteur se voit de dehors.")]
        [SerializeField] private bool isOpen;
        [SerializeField, Min(1f)] private float cameraDistance = 6f;

        private BoxCollider _box;

        public Transform Seat => seat;

        /// <summary>Yeux du conducteur, ou null si l'on ne conduit pas d'ici.</summary>
        public virtual Transform Eye => null;

        /// <summary>Prises des mains, gauche puis droite, ou null.</summary>
        public virtual Transform[] Grips => null;
        public bool IsOpen => isOpen;
        public float CameraDistance => cameraDistance;
        public BoxCollider Box => _box != null ? _box : _box = GetComponent<BoxCollider>();

        /// <summary>Vrai si l'on conduit debout.</summary>
        public virtual bool IsStanding => false;

        /// <summary>Inclinaison habituelle de la caméra, en degrés.</summary>
        public virtual float CameraTilt => 12f;

        /// <summary>Décalage habituel de la caméra autour de l'engin, en degrés : 0 pour rester juste derrière.</summary>
        public virtual float CameraTurn => 0f;

        /// <summary>Vitesse vers l'avant, en mètres par seconde.</summary>
        public abstract float Speed { get; }

        /// <summary>Force d'un choc, en mètres par seconde perdus.</summary>
        public event Action<float> Bumped;

        public abstract void SetDriven(bool driven);

        /// <summary>Une image de conduite.</summary>
        /// <param name="move">X : tourner, de -1 (gauche) à 1. Y : de -1 (freiner, reculer) à 1.</param>
        public abstract void Drive(IReadOnlyPlayerProfile profile, Vector2 move, bool brake, float seconds);

        /// <summary>Touche principale au volant. Faux si elle sert à descendre.</summary>
        public virtual bool Act() => false;

        /// <summary>Seconde touche au volant. Faux si elle sert à klaxonner.</summary>
        public virtual bool ActSecondary() => false;

        /// <summary>Le conducteur regarde depuis l'intérieur, ou de nouveau de dehors.</summary>
        public virtual void SetInside(bool inside) { }

        protected void Bump(float strength) => Bumped?.Invoke(strength);

        /// <summary>Le véhicule touche quelque chose. Vrai si cela cède : il passe au travers.</summary>
        protected virtual bool Strikes(Collider other, Vector3 point) => false;

        /// <summary>Sens dans lequel le dernier obstacle a repoussé le véhicule, et où.</summary>
        protected Vector3 HitNormal { get; private set; }
        protected Vector3 HitPoint { get; private set; }

        /// <summary>Écarte des murs, des arbres et des autres véhicules.</summary>
        protected Vector3 PushOut(Vector3 position, Quaternion rotation)
        {
            BoxCollider box = Box;
            for (int turn = 0; turn < 3; turn++)
            {
                int count = Physics.OverlapBoxNonAlloc(position + rotation * box.center, box.size / 2f, s_touching, rotation, Solid, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    Collider other = s_touching[i];
                    if (other == box || other is CharacterController || !Physics.ComputePenetration(box, position, rotation, other, other.transform.position, other.transform.rotation, out Vector3 away, out float depth)) continue;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.1f) continue; // un sol, pas un mur
                    Vector3 middle = position + rotation * box.center, point = Nearest(other, middle, box, position, rotation);
                    if (Strikes(other, point)) continue;
                    HitNormal = away.normalized;
                    HitPoint = point;
                    position += away.normalized * (depth + 0.002f);
                    moved = true;
                }
                if (!moved) break;
            }
            return position;
        }

        /// <summary>Point du véhicule le plus près de ce qu'il touche.</summary>
        private static Vector3 Nearest(Collider other, Vector3 middle, BoxCollider box, Vector3 position, Quaternion rotation)
        {
            bool isSimple = other is BoxCollider || other is SphereCollider || other is CapsuleCollider || other is MeshCollider mesh && mesh.convex;
            Vector3 near = isSimple ? other.ClosestPoint(middle) : other.bounds.ClosestPoint(middle);
            Vector3 local = Quaternion.Inverse(rotation) * (near - position) - box.center, half = box.size / 2f;
            local = new Vector3(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y * 0.6f, half.y * 0.6f), Mathf.Clamp(local.z, -half.z, half.z));
            return position + rotation * (box.center + local);
        }
    }
}
