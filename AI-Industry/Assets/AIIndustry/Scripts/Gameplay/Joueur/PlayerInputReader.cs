using UnityEngine;
using UnityEngine.InputSystem;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Seul script qui lit le clavier et la souris. Les touches se règlent dans l'asset « Commandes ».
    /// Les touches y sont repérées par leur position : WASD sur un clavier QWERTY est ZQSD sur un AZERTY.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private const int FramesIgnoredAfterLock = 3;

        [SerializeField] private InputActionAsset actions;

        private int _enabledFrame;
        private InputActionAsset _ownActions;
        private InputActionMap _gameplay;
        private InputActionMap _system;
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _interact;
        private InputAction _secondary;
        private InputAction _turn;
        private InputAction _wheel;
        private InputAction _tablet;
        private InputAction _friends;
        private InputAction _view;
        private InputAction _pause;
        private InputAction _debug;

        /// <summary>Faux quand un menu est ouvert : le personnage ne reçoit plus rien.</summary>
        public bool GameplayEnabled { get; private set; }

        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        /// <summary>Verrouiller la souris la recentre et crée un faux mouvement : on ignore les premières images.</summary>
        public Vector2 LookDelta => Time.frameCount - _enabledFrame > FramesIgnoredAfterLock ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool JumpHeld => _jump.IsPressed();
        public bool SprintHeld => _sprint.IsPressed();
        public bool InteractPressed => _interact.WasPressedThisFrame();
        public bool SecondaryPressed => _secondary.WasPressedThisFrame();
        public bool TurnPressed => _turn.WasPressedThisFrame();

        /// <summary>Sens de la molette pendant cette image : -1, 0 ou 1.</summary>
        public int WheelSteps => System.Math.Sign(_wheel.ReadValue<float>());
        public bool TabletPressed => _tablet.WasPressedThisFrame();
        public bool FriendsPressed => _friends.WasPressedThisFrame();
        public bool ViewPressed => _view.WasPressedThisFrame();
        public bool PausePressed => _pause.WasPressedThisFrame();
        public bool DebugPressed => _debug.WasPressedThisFrame();

        /// <summary>Nom de la touche tel qu'il est imprimé sur le clavier du joueur.</summary>
        public string InteractKeyName => _interact.GetBindingDisplayString(0);

        public string SecondaryKeyName => _secondary.GetBindingDisplayString(0);
        public string TurnKeyName => _turn.GetBindingDisplayString(0);
        public string TabletKeyName => _tablet.GetBindingDisplayString(0);

        public string ViewKeyName => _view.GetBindingDisplayString(0);

        public string FriendsKeyName => _friends.GetBindingDisplayString(0);

        /// <summary>« ZQSD » sur un clavier français, « WASD » sur un clavier américain.</summary>
        public string MoveKeyNames
        {
            get
            {
                string names = "";
                foreach (string part in new[] { "up", "left", "down", "right" })
                    names += _move.GetBindingDisplayString(_move.bindings.IndexOf(binding => binding.name == part));
                return names;
            }
        }

        public void SetGameplayEnabled(bool value)
        {
            if (value && !GameplayEnabled) _enabledFrame = Time.frameCount;
            GameplayEnabled = value;
            if (value) _gameplay.Enable();
            else _gameplay.Disable();
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        private void Awake()
        {
            // Copie personnelle : désactiver un joueur ne doit pas couper les commandes d'un autre.
            _ownActions = Instantiate(actions);
            _gameplay = _ownActions.FindActionMap("Jeu", true);
            _system = _ownActions.FindActionMap("Systeme", true);
            _move = _gameplay.FindAction("Deplacer", true);
            _look = _gameplay.FindAction("Regarder", true);
            _jump = _gameplay.FindAction("Sauter", true);
            _sprint = _gameplay.FindAction("Courir", true);
            _interact = _gameplay.FindAction("Interagir", true);
            _secondary = _gameplay.FindAction("Seconde", true);
            _turn = _gameplay.FindAction("Tourner", true);
            _wheel = _gameplay.FindAction("Molette", true);
            _tablet = _gameplay.FindAction("Tablette", true);
            _friends = _gameplay.FindAction("Amis", true);
            _view = _gameplay.FindAction("Vue", true);
            _pause = _system.FindAction("Pause", true);
            _debug = _system.FindAction("Test", true);
        }

        private void OnEnable() => _system.Enable();

        private void OnDisable()
        {
            _system.Disable();
            SetGameplayEnabled(false);
        }

        private void OnDestroy() => Destroy(_ownActions);
    }
}
