using System;
using System.Globalization;
using System.Linq;
using System.Text;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Terminal : les actions du jeu au clavier, pour ceux qui préfèrent taper.</summary>
    internal sealed class TerminalApp : DesktopApp
    {
        private const int MaxLines = 200;

        private readonly System.Collections.Generic.List<string> _history = new System.Collections.Generic.List<string>();
        private ScrollView _output;
        private TextField _input;
        private int _recall;

        public override string Id => "terminal";
        public override string Title => "Terminal";
        public override Vector2 Size => new Vector2(900f, 560f);
        public override bool IsDark => true;

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("terminal");
            _output = body.Scroll("terminal__sortie").Named("terminal-sortie");
            VisualElement line = body.Box("terminal__saisie");
            line.Text("moi@pc:~$", "terminal__invite");
            _input = new TextField { name = "terminal-saisie" };
            _input.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            line.Add(_input);
            body.RegisterCallback<PointerUpEvent>(_ => Focus());
            Write("Tapez « aide » pour voir les commandes.", "terminal__doux");
        }

        public override void Focus() => _input.schedule.Execute(() => _input.Focus());

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow)
            {
                _recall = Mathf.Clamp(_recall + (evt.keyCode == KeyCode.UpArrow ? -1 : 1), 0, _history.Count);
                _input.value = _recall < _history.Count ? _history[_recall] : "";
                evt.StopPropagation();
                return;
            }
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter && evt.character != '\n') return;
            evt.StopPropagation();
            if (evt.character == '\n' || _input.value.Length == 0) return; // Unity envoie deux événements par touche
            string text = _input.value;
            _input.value = "";
            Run(text);
            Focus();
        }

        internal void Run(string text)
        {
            Write("moi@pc:~$ " + text, "terminal__commande");
            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return;
            _history.Add(text);
            _recall = _history.Count;
            switch (Plain(words[0]))
            {
                case "aide":
                    Write("etat                  résumé de la partie\n" +
                          "pc                    pièces montées dans votre PC\n" +
                          "ia                    votre IA, ses versions et ses gains\n" +
                          "creer NOM [texte|image|code|voix]\n" +
                          "entrainer [publiques|triees|expertes]   lance la version suivante\n" +
                          "tester                fait passer le test à la version prête\n" +
                          "energie               courant, facture et températures\n" +
                          "colis                 suit vos livraisons\n" +
                          "ouvrir APPLICATION    boutique, atelier, clients, energie, immobilier, style,\n                      moniteur, banque, guide, reglages\n" +
                          "effacer               vide l'écran");
                    break;
                case "etat": WriteStatus(); break;
                case "pc": WriteComputer(); break;
                case "ia": WriteModel(); break;
                case "energie": WriteEnergy(); break;
                case "colis": WriteParcels(); break;
                case "entrainer": Train(words); break;
                case "creer": Create(words); break;
                case "tester": Send(new TestVersionCommand(), Profile.Lab.IsReadyToTest ? RejectionReason.None : RejectionReason.NothingToTest, () => $"{Profile.Lab.Model.Name} passe en version {Profile.Lab.Model.Version}."); break;
                case "ouvrir":
                    if (words.Length > 1) Context.OpenApp(Plain(words[1]));
                    else Write("Précisez une application, par exemple : ouvrir boutique", "terminal__erreur");
                    break;
                case "effacer": _output.Clear(); break;
                default: Write($"Commande inconnue : {words[0]}. Tapez « aide ».", "terminal__erreur"); break;
            }
        }

        private void WriteStatus()
        {
            Write($"argent      {Profile.Wallet.Balance}\nrevenus     {Profile.Lab.IncomePerMinute} par min\nniveau      {Profile.Progress.Level}\npuissance   {HardwareTexts.Compute(Profile.Compute)}\nmémoire IA  {Profile.AiMemory} Go");
            if (Profile.Lab.IsTraining)
                Write($"version {Profile.Lab.NextVersion} {Bar(Profile.Lab.TrainingProgress)} {Math.Floor(Profile.Lab.TrainingProgress * 100)} %, encore {Ui.Duration(Profile.Lab.TrainingSecondsLeft)}", "terminal__succes");
        }

        private void WriteComputer()
        {
            if (Profile.Hardware.Computers.Count == 0) Write("Aucun PC monté.");
            foreach (IReadOnlyComputer item in Profile.Hardware.Computers) WriteComputer(item);
        }

        private void WriteComputer(IReadOnlyComputer item)
        {
            IReadOnlyComputerBuild computer = item.Build;
            Write($"{HardwareTexts.Name(Profile.Hardware, item)}, {EnergyTexts.Degrees(item.Temperature)}");
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                Write($"{HardwareTexts.Name(category),-22}{computer.Installed(category)?.Product.Name ?? "-"}");
            Write(computer.IsRunning ? "En marche." : computer.FindFaults().Count == 0 ? "Prêt à démarrer." : RejectionTexts.For(computer.FindFaults()[0]), computer.IsRunning ? "terminal__succes" : "terminal__erreur");
        }

        private void WriteModel()
        {
            IReadOnlyAiModel model = Profile.Lab.Model;
            if (model == null) Write("Aucune IA. Essayez : creer Pixel texte");
            else Write($"nom         {model.Name}\ndomaine     {AiTexts.Name(model.Kind)}\nversion     {model.Version}\nscore       {(model.Version > 0 ? model.Quality.ToString() : "-")}\ngagné       {model.Earned}\nrevenus     {Profile.Lab.IncomePerMinute} par min");
        }

        private void WriteEnergy()
        {
            IReadOnlyPlayerEnergy energy = Profile.Energy;
            Write($"courant     {EnergyTexts.Watts(energy.WattsUsed)} sur {EnergyTexts.Watts(energy.Capacity)}\nfacture     {energy.Due}, prélevée dans {Ui.Duration(energy.SecondsToBill)}\npièce       {EnergyTexts.Degrees(energy.RoomTemperature)}\npc          {EnergyTexts.Degrees(energy.ComputerTemperature)}");
            string advice = EnergyTexts.Advice(Profile, out bool alert);
            Write(advice, alert ? "terminal__erreur" : "terminal__succes");
        }

        private void WriteParcels()
        {
            IReadOnlyHardwareItem[] parcels = Profile.Hardware.Items.Where(item => item.Place == ItemPlace.InTransit || item.Place == ItemPlace.Parcel).ToArray();
            if (parcels.Length == 0) Write("Aucune livraison en cours.");
            foreach (IReadOnlyHardwareItem item in parcels)
                Write($"{item.Product.Name,-26}{(item.Place == ItemPlace.Parcel ? "sur le parking" : $"en route, {Math.Ceiling(item.SecondsLeft)} s")}");
        }

        private void Create(string[] words)
        {
            var kind = AiKind.Text;
            if (words.Length < 2 || words.Length > 2 && !Match(words[2], ref kind, AiTexts.Name))
            {
                Write("Donnez un nom et un domaine, par exemple : creer Pixel texte", "terminal__erreur");
                return;
            }
            RejectionReason reason = Profile.Lab.Model != null ? RejectionReason.AlreadyOwned : AiLab.IsValidName(words[1]) ? RejectionReason.None : RejectionReason.InvalidName;
            Send(new CreateModelCommand(words[1], kind), reason, () => $"{words[1]} est née.");
        }

        private void Train(string[] words)
        {
            var data = AiData.Public;
            if (words.Length > 1 && !Match(words[1], ref data, AiTexts.Name))
            {
                Write($"Je ne connais pas « {words[1]} ». Tapez « aide ».", "terminal__erreur");
                return;
            }
            Send(new TrainVersionCommand(data), Profile.Lab.CanTrain(data).Reason, () => $"Entraînement de la version {Profile.Lab.NextVersion} lancé.");
        }

        private void Send(IGameCommand command, RejectionReason reason, Func<string> success)
        {
            Context.Send(command);
            if (reason == RejectionReason.None) Write(success(), "terminal__succes");
            else Write(RejectionTexts.For(reason), "terminal__erreur");
        }

        private static bool Match<T>(string word, ref T value, Func<T, string> nameOf) where T : Enum
        {
            foreach (T candidate in Enum.GetValues(typeof(T)))
                if (Plain(nameOf(candidate)) == Plain(word))
                {
                    value = candidate;
                    return true;
                }
            return false;
        }

        /// <summary>Minuscules sans accents : « Géante » et « geante » sont la même réponse.</summary>
        private static string Plain(string text)
        {
            var result = new StringBuilder();
            foreach (char c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) result.Append(c);
            return result.ToString();
        }

        private static string Bar(double ratio)
        {
            int full = (int)Math.Round(ratio * 24);
            return "[" + new string('#', full) + new string('.', 24 - full) + "]";
        }

        private void Write(string text, string look = "terminal__texte")
        {
            Label line = _output.Text(text, "terminal__ligne " + look);
            line.enableRichText = false; // le joueur tape librement
            while (_output.contentContainer.childCount > MaxLines) _output.contentContainer.RemoveAt(0);
            _output.schedule.Execute(() => _output.scrollOffset = new Vector2(0f, float.MaxValue)).ExecuteLater(20);
        }
    }
}
