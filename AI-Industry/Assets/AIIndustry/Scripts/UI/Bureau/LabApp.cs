using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Atelier IA : on choisit un domaine, une taille et des données, on entraîne, puis on publie.</summary>
    internal sealed class LabApp : DesktopApp
    {
        private const int ChartPoints = 60;
        private static readonly Color Blue = new Color32(47, 91, 234, 255), Grid = new Color32(220, 225, 236, 255);

        private readonly List<(Button Button, Func<bool> IsSelected, Func<bool> IsAvailable)> _choices = new List<(Button, Func<bool>, Func<bool>)>();
        private AiKind _kind;
        private AiSize _size;
        private AiData _data;

        private VisualElement _form;
        private VisualElement _training;
        private TextField _name;
        private Label _estimateTime;
        private Label _estimateQuality;
        private Label _estimateIncome;
        private Label _estimatePrice;
        private Label _problem;
        private Label _warning;
        private Label _heat;
        private Button _start;
        private Label _trainingName;
        private Label _trainingPercent;
        private Label _trainingLeft;
        private VisualElement _trainingGauge;
        private LineChart _chart;
        private VisualElement _models;
        private Label _income;

        public override string Id => "atelier";
        public override string Title => "Atelier IA";
        public override Vector2 Size => new Vector2(1320f, 930f);

        protected override void Build(VisualElement body)
        {
            _choices.Clear();
            body.AddToClassList("atelier");
            ScrollView left = body.Scroll("atelier__gauche");
            _form = left.Box("atelier__formulaire");
            _form.Text("Nouvelle IA", "titre-app");

            _form.Text("Domaine", "etiquette");
            VisualElement kinds = _form.Box("choix-ligne");
            foreach (AiKind kind in Enum.GetValues(typeof(AiKind)))
                Choice(kinds, $"domaine-{kind}", AiTexts.Icon(kind), AiTexts.Name(kind), () => AiTexts.Pitch(kind), () => _kind == kind, () => true, () => _kind = kind);

            _form.Text("Taille", "etiquette");
            VisualElement sizes = _form.Box("choix-ligne");
            foreach (AiSize size in Enum.GetValues(typeof(AiSize)))
                Choice(sizes, $"taille-{size}", "layers", AiTexts.Name(size), () => $"{AiCatalog.Memory(size)}\u00A0Go de mémoire IA", () => _size == size, () => Profile.AiMemory >= AiCatalog.Memory(size), () => _size = size);

            _form.Text("Données d'entraînement", "etiquette");
            VisualElement datas = _form.Box("choix-ligne");
            foreach (AiData data in Enum.GetValues(typeof(AiData)))
                Choice(datas, $"donnees-{data}", "folder-open", AiTexts.Name(data), () => AiTexts.Pitch(data), () => _data == data, () => true, () => _data = data);

            _form.Text("Nom", "etiquette");
            _name = new TextField { name = "atelier-nom", maxLength = AiLab.MaxNameLength, value = SuggestName() };
            _name.AddToClassList("champ");
            _name.RegisterValueChangedCallback(_ => ShowEstimate());
            _form.Add(_name);

            VisualElement summary = _form.Box("devis");
            _estimateTime = Figure(summary, "Durée");
            _estimateQuality = Figure(summary, "Qualité");
            _estimateIncome = Figure(summary, "Revenu au lancement");
            _estimatePrice = Figure(summary, "Données");
            _problem = _form.Text("", "atelier__probleme").Named("atelier-probleme");
            _warning = _form.Text("", "atelier__avis").Named("atelier-courant");
            _start = _form.IconButton("sparkles", "Lancer l'entraînement", "bouton bouton--principal bouton--grand", () => Context.Send(new TrainModelCommand(_name.value, _kind, _size, _data))).Named("atelier-lancer");

            _training = left.Box("atelier__entrainement");
            VisualElement head = _training.Box("atelier__entete");
            _trainingName = head.Text("", "titre-app");
            _trainingPercent = head.Text("", "atelier__pourcent").Named("atelier-progression");
            _trainingLeft = _training.Text("", "atelier__reste");
            _trainingGauge = _training.Gauge("");
            _training.Text("Taux de bonnes réponses", "etiquette");
            _chart = new LineChart(Blue, Grid).With("atelier__courbe");
            _training.Add(_chart);
            _training.Text("Plus vos ordinateurs allumés sont puissants, plus l'entraînement va vite. Vous pouvez quitter l'écran, il continue.", "note");
            _heat = _training.Text("", "atelier__avis").Named("atelier-chaleur");
            _training.Button("Abandonner", "bouton bouton--discret", () => Context.Send(new CancelTrainingCommand())).Named("atelier-abandonner");

            VisualElement right = body.Box("atelier__droite");
            VisualElement title = right.Box("atelier__entete");
            title.Text("Vos IA", "titre-app");
            _income = title.Text("", "atelier__revenu").Named("atelier-revenu");
            _models = right.Scroll("atelier__liste").Named("atelier-liste");
        }

        public override void Refresh()
        {
            IReadOnlyAiModel training = Profile.Lab.Training;
            _form.Show(training == null);
            _training.Show(training != null);
            if (training != null) _trainingName.text = training.Name;
            else if (Profile.Lab.Models.Any(model => model.Name == _name.value)) _name.SetValueWithoutNotify(SuggestName());
            ShowEstimate();
            ShowModels();
            Tick();
        }

        public override void Tick()
        {
            IReadOnlyAiLab lab = Profile.Lab;
            if (lab.Training == null) return;
            _heat.text = EnergyTexts.Advice(Profile, out bool alert);
            _heat.Show(alert);
            _trainingPercent.text = $"{Math.Floor(lab.TrainingProgress * 100)} %";
            _trainingGauge.Fill(lab.TrainingProgress);
            _trainingLeft.text = double.IsInfinity(lab.TrainingSecondsLeft)
                ? "En pause : allumez un ordinateur pour continuer."
                : $"Encore {Ui.Duration(lab.TrainingSecondsLeft)}, avec {HardwareTexts.Compute(Profile.Compute)}";
            // Courbe d'apprentissage : rapide au début, puis de plus en plus lente jusqu'à la qualité finale.
            int count = Mathf.Max(2, Mathf.CeilToInt((float)lab.TrainingProgress * ChartPoints));
            int seed = lab.Training.Name.Length * 7;
            _chart.Set(Enumerable.Range(0, count).Select(i =>
            {
                float t = i / (float)(ChartPoints - 1);
                return lab.Training.Quality * (1f - Mathf.Exp(-3.6f * t)) / (1f - Mathf.Exp(-3.6f)) + (Mathf.PerlinNoise(i * 0.47f, seed) - 0.5f) * 9f * (1f - t);
            }), 100f, ChartPoints);
        }

        private void Choice(VisualElement parent, string name, string icon, string title, Func<string> detail, Func<bool> isSelected, Func<bool> isAvailable, Action select)
        {
            Button button = parent.Button("", "choix", () =>
            {
                select();
                ShowEstimate();
            }).Named(name);
            button.Icon(icon, "choix__ico");
            button.Text(title, "choix__titre");
            button.Text(detail(), "choix__detail");
            _choices.Add((button, isSelected, isAvailable));
        }

        private static Label Figure(VisualElement parent, string label)
        {
            VisualElement box = parent.Box("devis__case");
            box.Text(label, "devis__titre");
            return box.Text("", "devis__valeur");
        }

        private void ShowEstimate()
        {
            foreach ((Button button, Func<bool> isSelected, Func<bool> isAvailable) in _choices)
            {
                button.EnableInClassList("choix--actif", isSelected());
                button.EnableInClassList("choix--verrouille", !isAvailable());
            }
            int quality = AiCatalog.Quality(_size, _data);
            Money price = AiCatalog.DataPrice(_size, _data);
            _estimateTime.text = Profile.Compute > 0 ? Ui.Duration(AiCatalog.Work(_size) / (double)Profile.Compute) : "Aucun PC allumé";
            _estimateQuality.text = $"{quality} sur 100";
            _estimateIncome.text = $"{Money.FromCents(quality * quality * 2)} par min";
            _estimatePrice.text = price.IsPositive ? price.ToString() : "Gratuites";
            RejectionReason reason = Profile.Lab.CanTrain(_name.value, _kind, _size, _data).Reason;
            _problem.text = reason == RejectionReason.None || reason == RejectionReason.TrainingInProgress ? "" : RejectionTexts.For(reason);
            _problem.Show(_problem.text.Length > 0);
            IReadOnlyPlayerEnergy energy = Profile.Energy;
            _warning.text = $"L'entraînement demandera {EnergyTexts.Watts(energy.WattsWhileTraining)}, votre installation en fournit {EnergyTexts.Watts(energy.Capacity)} : le courant va sauter. Voyez l'application Énergie.";
            _warning.Show(energy.WattsWhileTraining > energy.Capacity);
            _start.SetEnabled(reason == RejectionReason.None);
        }

        private string SuggestName()
        {
            string[] names = { "Pixel", "Nova", "Marlo", "Sillage", "Orbe", "Lueur", "Tandem", "Basalte", "Comète", "Hélice" };
            int count = Profile.Lab.Models.Count;
            for (int i = 0; ; i++)
            {
                string name = names[(count + i) % names.Length] + (count + i >= names.Length ? " " + ((count + i) / names.Length + 1) : "");
                if (Profile.Lab.Models.All(model => !string.Equals(model.Name, name, StringComparison.OrdinalIgnoreCase))) return name;
            }
        }

        private void ShowModels()
        {
            _income.text = Profile.Lab.IncomePerMinute.IsPositive ? $"+{Profile.Lab.IncomePerMinute} par min" : "";
            _models.Clear();
            if (Profile.Lab.Models.Count == 0) _models.Text("Vos IA terminées apparaîtront ici. Publiez-les pour gagner de l'argent.", "vide");
            foreach (IReadOnlyAiModel model in Profile.Lab.Models)
            {
                VisualElement card = _models.Box("ia");
                card.EnableInClassList("ia--publiee", model.IsPublished);
                VisualElement line = card.Box("ia__ligne");
                line.Box("ia__pastille").Icon(AiTexts.Icon(model.Kind), "ia__ico");
                VisualElement texts = line.Box("ia__textes");
                texts.Text(model.Name, "ia__nom");
                texts.Text($"{AiTexts.Name(model.Kind)}, taille {AiTexts.Name(model.Size).ToLowerInvariant()}", "ia__detail");
                VisualElement score = line.Box("ia__note");
                score.Text(model.Quality.ToString(), "ia__qualite");
                score.Text("qualité", "ia__detail");
                VisualElement foot = card.Box("ia__pied");
                foot.Text(model.IsPublished ? $"+{model.IncomePerMinute} par min, intérêt {Math.Round(model.Interest * 100)} %"
                    : model.Earned.IsPositive ? $"{model.Earned} gagnés" : "Pas encore publiée", "ia__detail ia__etat");
                string name = model.Name;
                bool publish = !model.IsPublished;
                foot.IconButton(publish ? "cloud-upload" : "cloud-off", publish ? "Publier" : "Retirer", publish ? "bouton bouton--principal" : "bouton bouton--discret",
                    () => Context.Send(new PublishModelCommand(name, publish))).Named($"publier-{name}");
            }
            if (Profile.Lab.Models.Count > 0) _models.Text("Une seule IA par domaine peut être en ligne. L'intérêt du public baisse avec le temps : sortez-en de nouvelles.", "note");
        }
    }
}
