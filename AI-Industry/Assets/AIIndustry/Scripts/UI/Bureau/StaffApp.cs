using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Équipe : l'atelier filmé en direct, les PC en cours, et les personnes à recruter.</summary>
    internal sealed class StaffApp : DesktopApp
    {
        private readonly List<(VisualElement Gauge, Label Text, IReadOnlyWorkshopJob Job)> _progress = new List<(VisualElement, Label, IReadOnlyWorkshopJob)>();
        private string _leaving;
        /// <summary>Métier affiché dans une entreprise, où tous ne tiennent pas côte à côte.</summary>
        private StaffRole _role;
        private VisualElement _page;
        private VisualElement _screen;

        public override string Id => "equipe";
        public override string Title => "Équipe";
        public override Vector2 Size => new Vector2(1240f, 860f);

        /// <summary>« Awa monte le PC » : où en est une commande confiée à l'atelier.</summary>
        public static string StageText(IReadOnlyWorkshopJob job)
        {
            switch (job.Stage)
            {
                case JobStage.Building: return $"{job.Employee.Name} monte le PC, encore {Ui.Duration(job.SecondsLeft)}";
                case JobStage.Ready: return "Monté, attend un livreur";
                case JobStage.Delivering: return $"{job.Employee.Name} est en route, encore {Ui.Duration(job.SecondsLeft)}";
                default: return job.NeedsMoney ? "Il manque l'argent des pièces" : "Attend un monteur";
            }
        }

        protected override void Build(VisualElement body) => _page = body.Box("equipe");

        public override void Refresh()
        {
            _page.Clear();
            _progress.Clear();
            _screen = null;
            IReadOnlyPlayerStaff staff = Profile.Staff;
            if (!staff.HasWorkshop)
            {
                Context.Game.Space.Preview.Hide();
                VisualElement empty = _page.Box("clients__vide");
                empty.Icon("users", "clients__vide-ico equipe__vide-ico");
                empty.Text("Une équipe a besoin d'un atelier", "clients__vide-titre").Named("equipe-vide");
                empty.Text(RegionCatalog.Of(Profile.Progress.Premises).HasSea ? "Le palais du lagon en a un au premier étage. Au Japon, chaque bâtiment en a un." : "L'observatoire, tout en haut de la montagne, en a un au premier étage.", "clients__vide-detail");
                empty.Button("Voir les logements", "bouton bouton--principal bouton--grand", () => Context.OpenApp("immobilier"));
                return;
            }
            VisualElement top = _page.Box("equipe__haut");
            _screen = top.Box("equipe__direct");
            _screen.Text("Votre atelier, en direct", "perso__indication");
            VisualElement side = top.Box("equipe__cote");
            ShowSummary(side, staff);
            ShowJobs(side, staff);
            if (IsCompany) ShowCompany(staff);
            else
            {
                VisualElement lists = _page.Box("equipe__listes");
                ShowRole(lists, staff, StaffRole.Builder);
                ShowRole(lists, staff, StaffRole.Courier);
            }
            Film();
            Tick();
        }

        private PremisesDefinition Home => PremisesCatalog.Get(Profile.Progress.Premises);
        private bool IsCompany => RegionCatalog.Get(Home.Region).IsCompany;
        private static string RoleName(StaffRole role) => role == StaffRole.Builder ? "Monteurs" : role == StaffRole.Courier ? "Livreurs" : role == StaffRole.Seller ? "Commerciaux" : "Ingénieurs";

        /// <summary>L'entreprise : un onglet par métier, et ce que ce métier apporte.</summary>
        private void ShowCompany(IReadOnlyPlayerStaff staff)
        {
            VisualElement tabs = _page.Box("equipe__metiers");
            foreach (StaffRole role in new[] { StaffRole.Builder, StaffRole.Courier, StaffRole.Seller, StaffRole.Engineer })
            {
                StaffRole shown = role;
                Button tab = tabs.Button($"{RoleName(role)}  {Count(staff, role)}/{StaffCatalog.Max(role, Home)}", "filtre", () => { _role = shown; Refresh(); }).Named($"equipe-metier-{role}");
                tab.EnableInClassList("filtre--actif", _role == role);
            }
            tabs.Text(_role == StaffRole.Seller ? staff.SalesBoost > 0 ? $"Vos ventes rapportent {staff.SalesBoost}\u00A0% de plus" : "Ils trouvent des clients et vendent plus cher"
                : _role == StaffRole.Engineer ? staff.AiBoost > 0 ? $"Votre IA rapporte {staff.AiBoost}\u00A0% de plus" : "Ils améliorent votre IA, jour et nuit"
                : _role == StaffRole.Builder ? "Ils montent les PC de vos clients" : "Ils les portent dans toute la ville", "equipe__apport");
            ScrollView list = _page.Scroll("equipe__recrues");
            foreach (EmployeeDefinition person in StaffCatalog.For(Home).Where(item => item.Role == _role)) ShowPerson(list, staff, person);
        }

        private static int Count(IReadOnlyPlayerStaff staff, StaffRole role) => staff.Team.Count(item => item.Definition.Role == role);

        private void ShowSummary(VisualElement side, IReadOnlyPlayerStaff staff)
        {
            VisualElement line = side.Box("equipe__bilan");
            VisualElement money = line.Box("equipe__chiffre");
            money.Text(staff.Profit.ToString(), "equipe__somme").Named("equipe-benefice");
            money.Text(staff.Profit.IsNegative ? "avancés pour les pièces, remboursés à la livraison" : staff.Sold == 0 ? "gagnés par l'atelier" : staff.Sold == 1 ? "gagnés avec 1 PC vendu" : $"gagnés avec {staff.Sold} PC vendus", "equipe__legende");
            bool takes = staff.TakesOrders;
            line.Button(takes ? "Commandes automatiques" : "Prendre les commandes seuls", takes ? "bouton equipe__auto equipe__auto--actif" : "bouton equipe__auto", () => Context.Send(new SetWorkshopAutoCommand(!takes))).Named("equipe-auto");
        }

        private void ShowJobs(VisualElement side, IReadOnlyPlayerStaff staff)
        {
            VisualElement list = side.Box("equipe__travaux");
            if (staff.Jobs.Count == 0)
            {
                bool isReady = staff.Team.Any(item => item.Definition.Role == StaffRole.Builder) && staff.Team.Any(item => item.Definition.Role == StaffRole.Courier);
                list.Text(!isReady ? "Recrutez au moins un monteur et un livreur : ils fabriquent les PC de vos clients et les livrent à votre place."
                    : staff.TakesOrders ? "Tout est livré. La prochaine commande partira toute seule." : "Tout est livré. Confiez une commande depuis l'application Clients, ou laissez l'équipe les prendre seule.", "equipe__conseil");
                return;
            }
            foreach (IReadOnlyWorkshopJob job in staff.Jobs.Take(4))
            {
                VisualElement row = list.Box("travail");
                VisualElement line = row.Box("travail__ligne");
                line.Text($"PC de {job.Customer.Name}", "travail__nom");
                line.Text(job.Reward.ToString(), "travail__prix");
                Label text = row.Text("", "travail__etape");
                _progress.Add((row.Gauge("travail__jauge"), text, job));
            }
            if (staff.Jobs.Count > 4) list.Text($"et {staff.Jobs.Count - 4} de plus en attente", "equipe__conseil");
        }

        private void ShowRole(VisualElement lists, IReadOnlyPlayerStaff staff, StaffRole role)
        {
            VisualElement group = lists.Box("equipe__groupe");
            VisualElement head = group.Box("equipe__entete");
            head.Text(RoleName(role), "equipe__titre");
            head.Text($"{Count(staff, role)} sur {StaffCatalog.Max(role, Home)}", "equipe__postes");
            VisualElement row = group.Box("equipe__cartes");
            foreach (EmployeeDefinition person in StaffCatalog.For(Home).Where(item => item.Role == role)) ShowPerson(row, staff, person);
        }

        private void ShowPerson(VisualElement row, IReadOnlyPlayerStaff staff, EmployeeDefinition person)
        {
            string id = person.Id;
            IReadOnlyEmployee member = staff.Team.FirstOrDefault(item => item.Definition == person);
            VisualElement card = row.Box("personne").Named($"personne-{id}");
            card.EnableInClassList("personne--recrutee", member != null);
            VisualElement head = card.Box("personne__tete");
            head.Text(person.Name.Substring(0, 1), "personne__initiale" + (person.Role == StaffRole.Courier ? " personne__initiale--livreur" : person.Role == StaffRole.Seller ? " personne__initiale--commercial" : person.Role == StaffRole.Engineer ? " personne__initiale--ingenieur" : ""));
            head.Text(person.Name, "personne__nom");
            card.Text($"«\u00A0{person.Motto}\u00A0»", "personne__devise");
            VisualElement speed = card.Box("personne__ligne");
            speed.Text("Rapidité", "personne__libelle");
            speed.Gauge("personne__jauge").Fill(person.Speed / StaffCatalog.All.Max(item => item.Speed));
            if (person.Boost > 0)
            {
                VisualElement boost = card.Box("personne__ligne");
                boost.Text(person.Role == StaffRole.Seller ? "Prix des ventes" : "Revenus de l'IA", "personne__libelle");
                boost.Text($"+{person.Boost}\u00A0%", "personne__valeur");
            }
            VisualElement share = card.Box("personne__ligne");
            share.Text("Sa part", "personne__libelle");
            share.Text(person.Share > 0 ? $"{person.Share}\u00A0% de chaque vente" : "Aucune, payé à l'embauche", "personne__valeur");
            VisualElement foot = card.Box("personne__pied");
            if (member == null)
            {
                foot.Text(person.HirePrice.ToString(), "personne__prix");
                foot.Button("Recruter", "bouton bouton--principal", () => Context.Send(new HireCommand(id))).Named($"recruter-{id}").SetEnabled(staff.CanHire(id).IsAccepted);
                return;
            }
            foot.Text(person.Role == StaffRole.Builder ? $"{member.Done} PC montés" : person.Role == StaffRole.Courier ? $"{member.Done} PC livrés" : "Au travail", "personne__fait");
            if (_leaving == id) foot.Button("Confirmer", "bouton contrat__renoncer", () => { _leaving = null; Context.Send(new DismissCommand(id)); }).Named($"renvoyer-confirmer-{id}");
            else foot.Button("Remercier", "bouton bouton--sombre", () => { _leaving = id; Refresh(); }).Named($"renvoyer-{id}");
        }

        private void Film()
        {
            WorkshopView workshop = Context.Game.Space.Workshop;
            if (_screen == null || workshop == null) return;
            (Vector3 position, Quaternion rotation) = workshop.Viewpoint;
            _screen.style.backgroundImage = Background.FromRenderTexture(Context.Game.Space.Preview.Show(position, rotation));
        }

        public override void RefreshMoney()
        {
            if (!Profile.Staff.HasWorkshop) return;
            foreach (EmployeeDefinition person in StaffCatalog.All) _page.Q<Button>($"recruter-{person.Id}")?.SetEnabled(Profile.Staff.CanHire(person.Id).IsAccepted);
        }

        public override void Tick()
        {
            Film();
            foreach ((VisualElement gauge, Label text, IReadOnlyWorkshopJob job) in _progress)
            {
                gauge.Fill(job.Progress);
                text.text = StageText(job);
            }
        }

        public override void Hide()
        {
            _leaving = null;
            Context.Game.Space.Preview.Hide();
        }
    }
}
