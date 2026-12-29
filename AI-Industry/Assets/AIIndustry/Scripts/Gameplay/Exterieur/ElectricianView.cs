using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// L'électricien : il descend de sa camionnette, entre, ouvre le coffret du compteur, y travaille une bonne minute, puis repart.
    /// Il ne fait que montrer les travaux de la partie, sans jamais couper le courant.
    /// </summary>
    public sealed class ElectricianView : HardwareInteractable
    {
        private const float Reach = 0.62f, StepsPerMeter = 2.5f, LeaveSeconds = 8f, StepUp = 1.4f;
        private static readonly string[] Outfit = { "tete-chantier", "haut-gilet", "bas-noir", "pieds-bottes" };
        private static readonly RaycastHit[] s_ground = new RaycastHit[8];

        private enum Task { Look, Screw, Wire, Measure, Test }

        [SerializeField] private AvatarView avatar;
        [Tooltip("Tout ce que l'on voit de lui.")]
        [SerializeField] private GameObject body;
        [SerializeField] private Collider solid;
        [SerializeField] private PowerPanelView panel;
        [SerializeField] private RockerDeviceVisual door;
        [Tooltip("Points de passage, de la porte vers le tableau : dehors, dans l'entrée, devant le tableau.")]
        [SerializeField] private Transform[] path = Array.Empty<Transform>();
        [SerializeField] private GameObject driver;
        [SerializeField] private GameObject tester;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light flash;

        private readonly List<Vector3> _way = new List<Vector3>();
        private ElectricianVan _van;
        private float _length, _walked, _swing, _next, _leaving = -1f, _talk, _shown;
        private bool _isDressed, _wasWorking;
        private Task _task = Task.Look;

        public override string DisplayName => "Samir, électricien";
        public override string ActionText => "Parler";
        public bool IsVisible => body.activeSelf;

        /// <summary>Vrai s'il a les mains dans le tableau.</summary>
        public bool IsWorking { get; private set; }

        public override void Interact(IGameGateway gateway)
        {
            _talk = 3f;
            Context.Notifications.Post(Context.Profile.Energy.Job == ElectricianJob.Socket ? "Samir : « Je tire une ligne pour votre nouvelle prise. Le courant reste là, continuez tranquillement. »"
                : Context.Profile.Energy.Job == ElectricianJob.Power ? "Samir : « Je remplace le disjoncteur et je règle votre compteur. Vous gardez le courant, ne vous dérangez pas. »" : "Samir : « Et voilà, c'est réglé. Bonne journée ! »");
        }

        private void Awake() => body.SetActive(false);

        private void Update()
        {
            if (Hardware == null) return;
            IReadOnlyPlayerEnergy energy = Context.Profile.Energy;
            float seconds = Time.deltaTime, left = energy.Job == ElectricianJob.None ? 0f : Smooth((float)energy.JobSecondsLeft);
            bool isHere = energy.Job != ElectricianJob.None && left <= EnergyCatalog.ElectricianVisitSeconds;
            if (!isHere)
            {
                if (_wasWorking) _leaving = 0f;
                solid.enabled = false;
                _wasWorking = IsWorking = false;
                if (_leaving < 0f)
                {
                    if (body.activeSelf) Hide();
                    return;
                }
                _leaving += seconds / LeaveSeconds;
                if (_leaving >= 1f) Hide();
                else Walk(1f - _leaving, true, seconds);
                return;
            }
            _wasWorking = true;
            _leaving = -1f;
            if (!body.activeSelf) Appear();
            float walk = (float)(EnergyCatalog.ElectricianVisitSeconds - EnergyCatalog.ElectricianWorkSeconds), arrived = Mathf.Clamp01((float)(EnergyCatalog.ElectricianVisitSeconds - left) / walk);
            IsWorking = arrived >= 1f;
            solid.enabled = IsWorking;
            if (!IsWorking) Walk(arrived, false, seconds);
            else Work(1f - left / (float)EnergyCatalog.ElectricianWorkSeconds, seconds);
        }

        /// <summary>À plusieurs, le temps de la partie avance par pas : on le lisse entre deux.</summary>
        private float Smooth(float left)
        {
            _shown = Mathf.Abs(left - _shown) > 1.5f ? left : Mathf.Max(left - 0.5f, Mathf.Min(_shown - Time.deltaTime, left + 0.5f));
            return Mathf.Max(0f, _shown);
        }

        private void Appear()
        {
            body.SetActive(true);
            if (!_isDressed) Dress();
            if (_van == null) _van = Context.Space.GetComponentInChildren<ElectricianVan>(true);
            _way.Clear();
            if (_van != null) _way.Add(_van.transform.position + (path[0].position - _van.transform.position).normalized * 1.5f);
            foreach (Transform point in path) _way.Add(point.position);
            _length = 0f;
            for (int i = 1; i < _way.Count; i++) _length += Vector3.Distance(_way[i - 1], _way[i]);
            _walked = 0f;
            Hold(Task.Look);
        }

        private void Hide()
        {
            _leaving = -1f;
            body.SetActive(false);
            panel.Finish();
            door.IsHeldOpen = false;
            flash.enabled = false;
        }

        private void Dress()
        {
            _isDressed = true;
            var clothes = new Dictionary<AvatarSlot, AvatarItem>();
            foreach (AvatarSlot slot in Enum.GetValues(typeof(AvatarSlot))) clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            foreach (string id in Outfit)
                if (AvatarCatalog.All.FirstOrDefault(item => item.Id == id) is AvatarItem piece) clothes[piece.Slot] = piece;
            avatar.Dress(slot => clothes[slot]);
            SetHighlightRenderers(avatar.GetComponentsInChildren<Renderer>().Where(item => item.gameObject.activeInHierarchy).ToArray());
        }

        /// <param name="share">0 à la camionnette, 1 devant le tableau.</param>
        private void Walk(float share, bool isLeaving, float seconds)
        {
            float distance = share * _length, moved = Mathf.Abs(distance - _walked);
            _walked = distance;
            int leg = 1;
            while (leg < _way.Count - 1 && distance > Vector3.Distance(_way[leg - 1], _way[leg])) distance -= Vector3.Distance(_way[leg - 1], _way[leg++]);
            Vector3 along = _way[leg] - _way[leg - 1], place = _way[leg - 1] + along.normalized * distance;
            along.y = 0f;
            place.y = Mathf.Lerp(body.transform.position.y, GroundAt(place), _swing < 1f ? 1f : 1f - Mathf.Exp(-12f * seconds));
            Quaternion facing = along.sqrMagnitude > 0.001f ? Quaternion.LookRotation(isLeaving ? -along : along) : body.transform.rotation;
            body.transform.SetPositionAndRotation(place, Quaternion.RotateTowards(body.transform.rotation, facing, 420f * seconds));

            // La porte s'ouvre devant lui et se referme derrière.
            float toDoor = Vector3.Distance(place, Vector3.Lerp(path[0].position, path[1].position, 0.4f));
            bool wasOpen = door.IsHeldOpen;
            door.IsHeldOpen = toDoor < 1.5f;
            if (door.IsHeldOpen != wasOpen && !door.IsSwitchedOn) Context.Space.EmitSound(door.IsHeldOpen ? SoundId.PorteOuvre : SoundId.PorteFerme, door.transform.position);

            _swing = Mathf.Lerp(_swing, 26f, 1f - Mathf.Exp(-9f * seconds));
            float stride = Mathf.Sin(_walked * StepsPerMeter * Mathf.PI / 2f) * _swing * Mathf.Clamp01(moved / Mathf.Max(0.0001f, seconds));
            avatar.LeftLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            avatar.RightLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            avatar.LeftArm.localRotation = Quaternion.Euler(stride * 0.8f, 0f, -4f);
            avatar.RightArm.localRotation = Quaternion.Euler(-stride * 0.8f, 0f, 4f);
            avatar.Skull.localRotation = Quaternion.identity;
            if (_task != Task.Look) Hold(Task.Look);
            panel.Work(isLeaving ? -1f : 0f);
        }

        /// <param name="share">Avancement des travaux au tableau, de 0 à 1.</param>
        private void Work(float share, float seconds)
        {
            _walked = _length;
            _swing = 0f;
            door.IsHeldOpen = false;
            Transform spot = path[path.Length - 1];
            body.transform.SetPositionAndRotation(new Vector3(spot.position.x, GroundAt(spot.position), spot.position.z), Quaternion.RotateTowards(body.transform.rotation, spot.rotation, 300f * seconds));
            panel.Work(share);

            // Dévisser, tirer les fils, visser, mesurer, essayer : il change de geste comme sur un vrai chantier.
            Task task = share < 0.05f ? Task.Look : share < 0.17f ? Task.Screw : share < 0.42f ? Task.Wire : share < 0.56f ? Task.Screw : share < 0.7f ? Task.Measure : share < 0.82f ? Task.Wire : share < 0.92f ? Task.Screw : Task.Test;
            if (task != _task) Hold(task);
            float time = Time.time;
            Quaternion left, right;
            switch (task)
            {
                case Task.Screw:
                    left = Quaternion.Euler(-84f, 12f, 0f);
                    right = Quaternion.Euler(-91f + 1.6f * Mathf.Sin(time * 34f), -10f, 0f);
                    break;
                case Task.Wire:
                    left = Quaternion.Euler(-88f + 9f * Mathf.Sin(time * 2.1f), 14f + 6f * Mathf.Sin(time * 1.3f), 0f);
                    right = Quaternion.Euler(-82f + 10f * Mathf.Sin(time * 2.7f + 1f), -14f + 7f * Mathf.Sin(time * 1.7f), 0f);
                    break;
                case Task.Measure:
                    left = Quaternion.Euler(-62f, 18f, 0f);
                    right = Quaternion.Euler(-94f + 5f * Mathf.Sin(time * 1.1f), -9f + 5f * Mathf.Sin(time * 0.7f), 0f);
                    break;
                case Task.Test:
                    left = Quaternion.Euler(-20f, 0f, -4f);
                    right = Quaternion.Euler(-98f + 6f * Mathf.Max(0f, Mathf.Sin(time * 3.4f)), -6f, 0f);
                    break;
                default:
                    left = right = Quaternion.Euler(-30f, 0f, 0f);
                    break;
            }
            float blend = 1f - Mathf.Exp(-9f * seconds);
            avatar.LeftArm.localRotation = Quaternion.Slerp(avatar.LeftArm.localRotation, left, blend);
            avatar.RightArm.localRotation = Quaternion.Slerp(avatar.RightArm.localRotation, right, blend);
            avatar.LeftLeg.localRotation = avatar.RightLeg.localRotation = Quaternion.identity;
            _talk = Mathf.Max(0f, _talk - seconds);
            Quaternion look = task == Task.Measure ? Quaternion.Euler(24f, 10f * Mathf.Sin(time * 0.8f), 0f) : Quaternion.Euler(6f + 6f * Mathf.Sin(time * 0.9f), 5f * Mathf.Sin(time * 0.6f), 0f);
            if (_talk > 0f && Camera.main != null)
            {
                Vector3 towards = body.transform.InverseTransformDirection(Camera.main.transform.position - avatar.Skull.position);
                look = Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg, -85f, 85f), 0f);
            }
            avatar.Skull.localRotation = Quaternion.Slerp(avatar.Skull.localRotation, look, blend);

            flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, 40f * seconds);
            flash.enabled = flash.intensity > 0.01f;
            if ((_next -= seconds) > 0f) return;
            switch (task)
            {
                case Task.Screw:
                    _next = UnityEngine.Random.Range(2.4f, 3.6f);
                    Context.Space.EmitSound(SoundId.Perceuse, panel.transform.position);
                    break;
                case Task.Wire:
                    _next = UnityEngine.Random.Range(1.8f, 4.2f);
                    if (UnityEngine.Random.value < 0.45f) Spark();
                    else Context.Space.EmitSound(SoundId.Fiche, panel.transform.position);
                    break;
                case Task.Test:
                    _next = 1.1f;
                    Context.Space.EmitSound(SoundId.Interrupteur, panel.transform.position);
                    break;
                default:
                    _next = 0.5f;
                    break;
            }
        }

        /// <summary>Une petite étincelle entre deux fils : impressionnante, sans danger.</summary>
        private void Spark()
        {
            sparks.Emit(UnityEngine.Random.Range(10, 26));
            flash.intensity = 3.2f;
            Context.Space.EmitSound(SoundId.Arc, sparks.transform.position);
        }

        private void Hold(Task task)
        {
            _task = task;
            _next = 0.25f;
            driver.SetActive(task == Task.Screw);
            tester.SetActive(task == Task.Measure);
        }

        /// <summary>Le sol sous ses pieds, sans se compter lui-même.</summary>
        private float GroundAt(Vector3 place)
        {
            int count = Physics.RaycastNonAlloc(place + Vector3.up * StepUp, Vector3.down, s_ground, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < count; i++)
                if (!s_ground[i].collider.transform.IsChildOf(transform) && s_ground[i].collider.attachedRigidbody == null && s_ground[i].point.y < place.y + 0.6f) best = Mathf.Max(best, s_ground[i].point.y);
            return best > float.MinValue ? best : place.y;
        }
    }
}
