using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Atelier IA. Le joueur n'a qu'une IA : l'escalier du haut montre ses versions, le panneau du dessous
    /// prépare, entraîne puis teste la suivante.
    /// </summary>
    internal sealed class LabApp : DesktopApp
    {
        private enum Page { Create, Prepare, Train, Test, Result, Finished }

        private const int ChartPoints = 60;
        private const float FirstStep = 14f, LastStep = 85f; // hauteur des marches, en %
        private static readonly Color Blue = new Color32(47, 91, 234, 255), Grid = new Color32(220, 225, 236, 255);

        private readonly List<(Button Button, Func<bool> IsSelected)> _choices = new List<(Button, Func<bool>)>();
        private readonly List<VisualElement> _steps = new List<VisualElement>();
        private readonly Dictionary<Page, VisualElement> _pages = new Dictionary<Page, VisualElement>();
        private AiKind _kind;
        private AiData _data;

        // Création
        private VisualElement _create;
        private TextField _name;
        private Label _nameProblem;
        private Button _createButton;

        // Tableau de bord
        private VisualElement _board;
        private VisualElement _icon;
        private Label _modelName;
        private Label _modelDetail;
        private TextField _rename;
        private Label _income;
        private Label _incomeDetail;
        private Label _earned;

        // Préparation
        private Label _prepareTitle;
        private Label _needMemory;
        private Label _needTime;
        private Label _needIncome;
        private Label _needScore;
        private readonly Dictionary<AiData, Label> _prices = new Dictionary<AiData, Label>();
        private Label _problem;
        private Label _warning;
        private Button _start;

        // Entraînement
        private Label _trainTitle;
        private Label _percent;
        private Label _left;
        private VisualElement _gauge;
        private Label _chartTitle;
        private LineChart _chart;
        private Label _heat;

        // Test
        private Label _testTitle;
        private Label _testHint;
        private VisualElement _questions;
        private Label _score;
        private Button _testButton;
        private int _answered = -1; // -1 : le test n'est pas commencé
        private bool _showsResult;
        private Label _resultTitle;
        private Label _resultScore;
        private Label _resultDetail;
        private Button _continue;

        public override string Id => "atelier";
        public override string Title => "Atelier IA";
        public override Vector2 Size => new Vector2(1240f, 900f);

        protected override void Build(VisualElement body)
        {
            _choices.Clear();
            _steps.Clear();
            _pages.Clear();
            _prices.Clear();
            _answered = -1;
            _showsResult = false;
            body.AddToClassList("labo");
            BuildCreate(body);
            _board = body.Box("labo__tableau");
            BuildHeader(_board);
            BuildSteps(_board);
            VisualElement stage = _board.Scroll("labo__scene").contentContainer;
            BuildPrepare(_pages[Page.Prepare] = stage.Box("labo__page"));
            BuildTraining(_pages[Page.Train] = stage.Box("labo__page"));
            BuildTest(_pages[Page.Test] = stage.Box("labo__page"));
            BuildResult(_pages[Page.Result] = stage.Box("labo__page labo__page--centre"));
            VisualElement finished = _pages[Page.Finished] = stage.Box("labo__page labo__page--centre");
            finished.Text("Votre IA a atteint sa dernière version", "labo__resultat-titre");
            finished.Text("Elle continue de servir ses utilisateurs et de rapporter de l'argent tant que vos PC tournent.", "labo__resultat-detail");
        }

        // ---------- Construction ----------

        private void BuildCreate(VisualElement body)
        {
            _create = _pages[Page.Create] = body.Box("creation");
            _create.Text("Créez votre IA", "creation__titre");
            _create.Text("Vous n'en aurez qu'une. Vous l'améliorerez de version en version, avec des PC de plus en plus puissants.", "creation__detail");
            _create.Text("Son domaine", "etiquette");
            VisualElement kinds = _create.Box("choix-ligne");
            foreach (AiKind kind in Enum.GetValues(typeof(AiKind)))
                Choice(kinds, $"domaine-{kind}", AiTexts.Icon(kind), AiTexts.Name(kind), AiTexts.Pitch(kind), () => _kind == kind, () => _kind = kind);
            _create.Text("Son nom", "etiquette");
            _name = NameField(_create, "atelier-nom", "Pixel");
            _name.RegisterValueChangedCallback(_ => ShowCreate());
            _nameProblem = _create.Text("", "atelier__probleme");
            _createButton = _create.IconButton("sparkles", "Créer mon IA", "bouton bouton--principal bouton--grand labo__bouton", () => Context.Send(new CreateModelCommand(_name.value, _kind))).Named("atelier-creer");
        }

        private void BuildHeader(VisualElement parent)
        {
            VisualElement header = parent.Box("labo__entete");
            _icon = header.Box("labo__pastille").Icon("sparkles", "labo__ico");
            VisualElement texts = header.Box("labo__identite");
            VisualElement line = texts.Box("labo__nom-ligne");
            _modelName = line.Text("", "labo__nom").Named("atelier-ia");
            _rename = NameField(line, "atelier-renommer", "");
            _rename.Show(false);
            _rename.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) EndRename();
            }, TrickleDown.TrickleDown);
            _rename.RegisterCallback<FocusOutEvent>(_ => EndRename());
            line.IconButton("pencil", null, "labo__crayon", StartRename).Named("atelier-crayon");
            _modelDetail = texts.Text("", "labo__detail");
            VisualElement income = header.Box("labo__gain");
            _income = income.Text("", "labo__gain-valeur").Named("atelier-revenu");
            _incomeDetail = income.Text("", "labo__detail");
            _earned = income.Text("", "labo__detail");
        }

        /// <summary>Une marche par version : pleine si elle est acquise, en cours si elle s'entraîne.</summary>
        private void BuildSteps(VisualElement parent)
        {
            VisualElement stairs = parent.Box("escalier").Named("atelier-versions");
            for (int version = 1; version <= AiCatalog.MaxVersion; version++)
            {
                VisualElement column = stairs.Box("marche");
                VisualElement bar = column.Box("marche__barre");
                bar.style.height = Length.Percent(Mathf.Lerp(FirstStep, LastStep, (version - 1) / (AiCatalog.MaxVersion - 1f)));
                bar.Box("marche__plein");
                column.Text(version.ToString(), "marche__numero");
                _steps.Add(column);
            }
        }

        private void BuildPrepare(VisualElement page)
        {
            _prepareTitle = page.Text("", "titre-app").Named("atelier-suivante");
            VisualElement needs = page.Box("devis");
            _needMemory = Figure(needs, "Mémoire IA");
            _needTime = Figure(needs, "Durée avec vos PC");
            _needIncome = Figure(needs, "Gain pendant l'entraînement");
            _needScore = Figure(needs, "Score au test");
            page.Text("Données d'entraînement", "etiquette");
            VisualElement datas = page.Box("choix-ligne");
            foreach (AiData data in Enum.GetValues(typeof(AiData)))
            {
                Button card = Choice(datas, $"donnees-{data}", null, AiTexts.Name(data), AiTexts.Pitch(data), () => _data == data, () => _data = data);
                _prices[data] = card.Text("", "choix__prix");
            }
            _problem = page.Text("", "atelier__probleme").Named("atelier-probleme");
            _warning = page.Text("", "atelier__avis").Named("atelier-courant");
            VisualElement line = page.Box("labo__actions");
            _start = line.IconButton("play", " ", "bouton bouton--principal bouton--grand", () =>
            {
                _showsResult = false;
                Context.Send(new TrainVersionCommand(_data));
            }).Named("atelier-lancer");
            line.IconButton("shopping-bag", "Améliorer mon PC", "bouton bouton--discret bouton--grand", () => Context.OpenApp("boutique")).Named("atelier-boutique");
        }

        private void BuildTraining(VisualElement page)
        {
            VisualElement head = page.Box("atelier__entete");
            _trainTitle = head.Text("", "titre-app");
            _percent = head.Text("", "atelier__pourcent").Named("atelier-progression");
            _left = page.Text("", "atelier__reste");
            _gauge = page.Gauge("labo__jauge");
            _chartTitle = page.Text("", "etiquette");
            _chart = new LineChart(Blue, Grid).With("labo__courbe");
            page.Add(_chart);
            _heat = page.Text("", "atelier__avis").Named("atelier-chaleur");
            VisualElement line = page.Box("labo__actions");
            line.Button("Abandonner", "bouton bouton--discret", () => Context.Send(new CancelTrainingCommand())).Named("atelier-abandonner");
            line.Text("Vous pouvez fermer l'écran, l'entraînement continue tant qu'un PC est allumé.", "note labo__conseil");
        }

        private void BuildTest(VisualElement page)
        {
            VisualElement head = page.Box("atelier__entete");
            _testTitle = head.Text("", "titre-app");
            _score = head.Text("", "atelier__pourcent").Named("atelier-score");
            _testHint = page.Text("", "atelier__reste");
            _questions = page.Box("examen").Named("atelier-examen");
            _testButton = page.IconButton("badge-check", "Lancer le test", "bouton bouton--principal bouton--grand labo__bouton", () =>
            {
                _answered = 0;
                ShowTest();
            }).Named("atelier-tester");
        }

        private void BuildResult(VisualElement page)
        {
            _resultTitle = page.Text("", "labo__resultat-titre").Named("atelier-resultat");
            _resultScore = page.Text("", "labo__resultat-score");
            _resultDetail = page.Text("", "labo__resultat-detail");
            _continue = page.IconButton("chevron-right", " ", "bouton bouton--principal bouton--grand labo__bouton", () =>
            {
                _showsResult = false;
                Refresh();
            }).Named("atelier-continuer");
        }

        private static TextField NameField(VisualElement parent, string name, string value)
        {
            var field = new TextField { name = name, maxLength = AiLab.MaxNameLength, value = value };
            field.AddToClassList("champ");
            parent.Add(field);
            return field;
        }

        private Button Choice(VisualElement parent, string name, string icon, string title, string detail, Func<bool> isSelected, Action select)
        {
            Button button = parent.Button("", "choix", () =>
            {
                select();
                Refresh();
            }).Named(name);
            if (icon != null) button.Icon(icon, "choix__ico");
            button.Text(title, "choix__titre");
            button.Text(detail, "choix__detail");
            _choices.Add((button, isSelected));
            return button;
        }

        private static Label Figure(VisualElement parent, string label)
        {
            VisualElement box = parent.Box("devis__case");
            box.Text(label, "devis__titre");
            return box.Text("", "devis__valeur");
        }

        // ---------- Affichage ----------

        private Page Current
        {
            get
            {
                IReadOnlyAiLab lab = Profile.Lab;
                return lab.Model == null ? Page.Create : lab.IsReadyToTest ? Page.Test : lab.IsTraining ? Page.Train
                    : _showsResult ? Page.Result : lab.NextVersion == 0 ? Page.Finished : Page.Prepare;
            }
        }

        public override void Refresh()
        {
            Page current = Current;
            foreach (KeyValuePair<Page, VisualElement> page in _pages) page.Value.Show(page.Key == current);
            _board.Show(current != Page.Create);
            foreach ((Button button, Func<bool> isSelected) in _choices) button.EnableInClassList("choix--actif", isSelected());
            if (current == Page.Create)
            {
                ShowCreate();
                return;
            }
            IReadOnlyAiModel model = Profile.Lab.Model;
            _modelName.text = model.Name;
            _icon.ClearClassList();
            _icon.With("labo__ico ico--" + AiTexts.Icon(model.Kind));
            _modelDetail.text = model.Version == 0 ? $"{AiTexts.Name(model.Kind)}, pas encore de version" : $"{AiTexts.Name(model.Kind)}, version {model.Version} en service, score {model.Quality}";
            if (current == Page.Test) ShowTest();
            Tick();
        }

        public override void Tick()
        {
            IReadOnlyAiLab lab = Profile.Lab;
            if (lab.Model == null) return;
            ShowIncome(lab);
            ShowSteps(lab);
            switch (Current)
            {
                case Page.Prepare: ShowPrepare(lab); break;
                case Page.Train: ShowTraining(lab); break;
                case Page.Test when _answered >= 0:
                    _answered++;
                    ShowTest();
                    if (_answered > AiTexts.Questions(lab.Model.Kind).Length) Pass(lab);
                    break;
            }
        }

        private void ShowCreate()
        {
            bool valid = AiLab.IsValidName(_name.value);
            _nameProblem.text = valid || _name.value.Length == 0 ? "" : RejectionTexts.For(RejectionReason.InvalidName);
            _createButton.SetEnabled(valid);
        }

        private void ShowIncome(IReadOnlyAiLab lab)
        {
            _income.text = $"+{lab.IncomePerMinute} par min";
            _income.EnableInClassList("labo__gain-valeur--arret", !lab.IncomePerMinute.IsPositive);
            _incomeDetail.text = lab.IncomePerMinute.IsPositive ? lab.IsTraining ? "Plein tarif pendant l'entraînement" : "Entraînez-la pour gagner le double"
                : Profile.Compute <= 0 ? "Allumez un ordinateur pour gagner de l'argent" : "Entraînez-la pour gagner de l'argent";
            _earned.text = $"{lab.Model.Earned} gagnés en tout";
        }

        private void ShowSteps(IReadOnlyAiLab lab)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                int version = i + 1;
                bool isNext = version == lab.NextVersion;
                _steps[i].EnableInClassList("marche--acquise", version <= lab.Model.Version);
                _steps[i].EnableInClassList("marche--suivante", isNext);
                _steps[i][0][0].style.height = Length.Percent(version <= lab.Model.Version ? 100f : isNext ? (float)lab.TrainingProgress * 100f : 0f);
            }
        }

        private void ShowPrepare(IReadOnlyAiLab lab)
        {
            int version = lab.NextVersion, memory = AiCatalog.Memory(version);
            _prepareTitle.text = $"Prochaine étape, la version {version}";
            _needMemory.text = $"{memory}\u00A0Go, vous avez {Profile.AiMemory}\u00A0Go";
            _needMemory.EnableInClassList("devis__valeur--manque", Profile.AiMemory < memory);
            _needTime.text = Profile.Compute > 0 ? Ui.Duration(AiCatalog.Work(version) / (Profile.Compute * AiCatalog.Speed(_data))) : "Aucun PC allumé";
            _needIncome.text = $"{lab.TrainingIncomePerMinute} par min";
            int gain = AiCatalog.Quality(version) - (lab.Model.Version > 0 ? lab.Model.Quality : 0);
            _needScore.text = lab.Model.Version > 0 ? $"{AiCatalog.Quality(version)}, soit +{gain}" : AiCatalog.Quality(version).ToString();
            foreach (KeyValuePair<AiData, Label> price in _prices)
            {
                Money cost = Profile.Progress.Local(AiCatalog.DataPrice(version, price.Key));
                price.Value.text = cost.IsPositive ? cost.ToString() : "Gratuites";
            }
            RejectionReason reason = lab.CanTrain(_data).Reason;
            _problem.text = reason == RejectionReason.None ? "" : RejectionTexts.For(reason);
            _problem.Show(_problem.text.Length > 0);
            IReadOnlyPlayerEnergy energy = Profile.Energy;
            _warning.text = $"L'entraînement demandera {EnergyTexts.Watts(energy.WattsWhileTraining)}, votre installation en fournit {EnergyTexts.Watts(energy.Capacity)} : le courant va sauter. Voyez l'application Énergie.";
            _warning.Show(energy.WattsWhileTraining > energy.Capacity);
            _start.Q<Label>().text = $"Entraîner la version {version}";
            _start.SetEnabled(reason == RejectionReason.None);
        }

        private void ShowTraining(IReadOnlyAiLab lab)
        {
            _trainTitle.text = $"La version {lab.NextVersion} apprend";
            _heat.text = EnergyTexts.Advice(Profile, out bool alert);
            _heat.Show(alert);
            _percent.text = $"{Math.Floor(lab.TrainingProgress * 100)} %";
            _gauge.Fill(lab.TrainingProgress);
            _left.text = !double.IsInfinity(lab.TrainingSecondsLeft) ? $"Encore {Ui.Duration(lab.TrainingSecondsLeft)}, avec {HardwareTexts.Compute(Profile.Compute)}"
                : Profile.Compute <= 0 ? "En pause. Allumez un ordinateur pour continuer." : $"En pause. Il faut {AiCatalog.Memory(lab.NextVersion)}\u00A0Go de mémoire IA.";
            // Courbe d'apprentissage : rapide au début, puis de plus en plus lente jusqu'au score final.
            int count = Mathf.Max(2, Mathf.CeilToInt((float)lab.TrainingProgress * ChartPoints)), seed = lab.NextVersion * 7;
            float quality = AiCatalog.Quality(lab.NextVersion);
            _chartTitle.text = $"Score pendant l'apprentissage, objectif {AiCatalog.Quality(lab.NextVersion)}";
            _chart.Set(Enumerable.Range(0, count).Select(i =>
            {
                float t = i / (float)(ChartPoints - 1);
                return quality * (1f - Mathf.Exp(-3.6f * t)) / (1f - Mathf.Exp(-3.6f)) + (Mathf.PerlinNoise(i * 0.47f, seed) - 0.5f) * quality * 0.16f * (1f - t);
            }), quality * 1.15f, ChartPoints);
        }

        /// <summary>Les questions se cochent une à une pendant que le score monte.</summary>
        private void ShowTest()
        {
            IReadOnlyAiLab lab = Profile.Lab;
            string[] questions = AiTexts.Questions(lab.Model.Kind);
            int done = Mathf.Clamp(_answered, 0, questions.Length);
            _testTitle.text = $"La version {lab.NextVersion} est prête";
            _testHint.text = _answered < 0 ? "Faites-lui passer son test. Si elle réussit, elle remplace la version en service." : "Test en cours";
            _score.text = _answered < 0 ? "" : Mathf.RoundToInt(AiCatalog.Quality(lab.NextVersion) * done / (float)questions.Length).ToString();
            _testButton.Show(_answered < 0);
            if (_questions.childCount != questions.Length)
            {
                _questions.Clear();
                foreach (string question in questions)
                {
                    VisualElement row = _questions.Box("question");
                    row.Box("question__marque").Icon("check", "question__ico");
                    row.Text(question, "question__texte");
                }
            }
            for (int i = 0; i < questions.Length; i++)
            {
                _questions[i].EnableInClassList("question--reussie", i < done);
                _questions[i].EnableInClassList("question--encours", _answered >= 0 && i == done);
            }
        }

        private void Pass(IReadOnlyAiLab lab)
        {
            int before = lab.Model.Version > 0 ? lab.Model.Quality : 0;
            _answered = -1;
            _showsResult = true;
            Context.Send(new TestVersionCommand());
            IReadOnlyAiModel model = lab.Model;
            _resultTitle.text = $"{model.Name} passe en version {model.Version}";
            _resultScore.text = before > 0 ? $"{before} → {model.Quality}" : model.Quality.ToString();
            _resultDetail.text = "Elle répond mieux, donc elle rapporte plus à puissance égale. " + (lab.NextVersion > 0 ? $"La version {lab.NextVersion} demandera {AiCatalog.Memory(lab.NextVersion)}\u00A0Go de mémoire IA." : "");
            _continue.Q<Label>().text = lab.NextVersion > 0 ? $"Préparer la version {lab.NextVersion}" : "Continuer";
            Refresh();
        }

        // ---------- Nom ----------

        private void StartRename()
        {
            _rename.SetValueWithoutNotify(Profile.Lab.Model.Name);
            _modelName.Show(false);
            _rename.Show(true);
            _rename.schedule.Execute(() => _rename.Focus());
        }

        private void EndRename()
        {
            if (_rename.style.display == DisplayStyle.None) return;
            _rename.Show(false);
            _modelName.Show(true);
            if (_rename.value.Trim() != Profile.Lab.Model.Name) Context.Send(new RenameModelCommand(_rename.value));
        }
    }
}
