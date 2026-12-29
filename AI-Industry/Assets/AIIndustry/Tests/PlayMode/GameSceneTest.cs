using System.Collections;
using System.IO;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using AIIndustry.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>Charge la vraie scène et la pilote avec un clavier et une souris simulés.</summary>
    public abstract class GameSceneTest
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private string _saves;

        protected string SavePath => Path.Combine(_saves, "partie.json");

        protected Keyboard Keys { get; private set; }
        protected Mouse Pointer { get; private set; }
        protected LocalGame Game { get; private set; }
        protected VisualElement Root { get; private set; }
        protected IReadOnlyPlayerProfile Profile => Game.Gateway.TryGetProfile(Game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile) ? profile : null;
        protected Transform Player => Game.Player.transform;
        protected Transform Head => Game.Player.ViewCamera.transform;

        /// <summary>Voitures et passants : seulement pour les tests qui les regardent.</summary>
        protected virtual bool HasTraffic => false;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _input.Setup(); // isole les tests du vrai clavier et de la vraie souris
            // L'éditeur jette les touches datées de son passage en mode Lecture. L'horloge simulée part donc
            // très loin de cet instant ; sinon elle le retraverse et des touches disparaissent au hasard.
            _input.currentTime = 100000;
            Keys = InputSystem.AddDevice<Keyboard>();
            Pointer = InputSystem.AddDevice<Mouse>();
            Time.captureDeltaTime = 1f / 60f; // durée fixe par image : résultat identique sur tous les ordinateurs
            _saves = Path.Combine(Application.temporaryCachePath, "Tests", System.Guid.NewGuid().ToString());
            GameBootstrap.SaveDirectory = _saves; // ne touche jamais à la vraie partie
            GameBootstrap.StartsAtTitle = false;
            TownLife.IsEnabled = HasTraffic;
            yield return OpenGame();
            Game.Preferences.IsMouseInverted = false; // un essai interrompu peut avoir laissé ce réglage
        }

        /// <summary>Ferme puis rouvre le jeu, comme le ferait le joueur.</summary>
        protected IEnumerator ReopenGame()
        {
            Scene played = SceneManager.GetSceneByName("Jeu");
            SceneManager.SetActiveScene(SceneManager.CreateScene("Vide " + System.Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(played);
            yield return OpenGame();
        }

        protected IEnumerator OpenGame()
        {
            yield return SceneManager.LoadSceneAsync("Jeu");
            yield return null;
            FindGame();
            yield return Frames(30); // le personnage se pose au sol
        }

        protected void FindGame()
        {
            Game = Object.FindFirstObjectByType<GameBootstrap>().Game;
            Root = Object.FindFirstObjectByType<GameUI>().GetComponent<UIDocument>().rootVisualElement;
        }

        [UnityTearDown]
        public IEnumerator ResetTime()
        {
            Time.captureDeltaTime = 0f;
            Scene played = SceneManager.GetSceneByName("Jeu");
            SceneManager.SetActiveScene(SceneManager.CreateScene("Vide " + System.Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(played);
            if (Multiplayer.Current != null) Multiplayer.Current.Close();
            Multiplayer.LastFarewell = null;
            _input.TearDown();
            GameBootstrap.SaveDirectory = null;
            if (Directory.Exists(_saves)) Directory.Delete(_saves, true);
        }

        protected void Press(UnityEngine.InputSystem.Controls.KeyControl key) => _input.Press(key);
        protected void Release(UnityEngine.InputSystem.Controls.KeyControl key) => _input.Release(key);
        protected void MoveMouse(Vector2 pixels) => _input.Set(Pointer.delta, pixels);

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        protected IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        /// <summary>Place le joueur puis tourne son regard vers un point, uniquement avec la souris.</summary>
        protected IEnumerator StandAndLookAt(Vector3 feet, Vector3 point)
        {
            Game.Player.GetComponent<PlayerMotor>().Teleport(feet, 0f);
            yield return null;
            Vector3 direction = point - Head.position;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(direction.normalized.y) * Mathf.Rad2Deg;
            float currentPitch = Mathf.DeltaAngle(0f, Head.localEulerAngles.x);
            float degreesPerPixel = 0.09f * Game.Preferences.MouseSensitivity;
            MoveMouse(new Vector2(Mathf.DeltaAngle(Player.eulerAngles.y, yaw), currentPitch - pitch) / degreesPerPixel);
            yield return null;
            MoveMouse(Vector2.zero);
            yield return Frames(2);
        }

        protected static DeviceView Device(string id) =>
            Object.FindObjectsByType<DeviceView>(FindObjectsSortMode.None).Single(device => device.DeviceId == id);

        protected IEnumerator Use(string id, Vector3 feet)
        {
            DeviceView device = Device(id);
            yield return StandAndLookAt(feet, device.GetComponent<Collider>().bounds.center);
            Assert.AreSame(device, Game.Player.Interactor.Target, $"Le joueur devrait viser « {device.DisplayName} ».");
            yield return Tap(Keys.eKey);
        }

        protected string Text(string element) => Root.Q<Label>(element).text.Replace('\u00A0', ' ');
        protected bool Has(string element, string className) => Root.Q(element).ClassListContains(className);
        protected string[] Notifications => Root.Q("notifications").Query<Label>().ToList().Select(label => label.text).ToArray();

        protected static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
