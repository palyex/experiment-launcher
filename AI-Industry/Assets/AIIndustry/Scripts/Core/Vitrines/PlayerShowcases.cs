using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    public enum ShowcaseChange
    {
        /// <summary>Le menuisier est en route.</summary>
        CarpenterCalled = 0,
        Installed,
        Customized
    }

    public interface IReadOnlyShowcase
    {
        ShowcaseSpot Spot { get; }
        ShowcaseFinish Finish { get; }
        ShowcaseLight Light { get; }
        ShowcaseBack Back { get; }
    }

    public interface IReadOnlyPlayerShowcases
    {
        /// <summary>Tous les endroits de ce logement où le menuisier peut poser une vitrine.</summary>
        IReadOnlyList<ShowcaseSpot> Spots { get; }
        IReadOnlyList<IReadOnlyShowcase> Installed { get; }

        /// <summary>Vitrine posée à cet endroit, ou null.</summary>
        IReadOnlyShowcase Find(string spotId);

        /// <summary>Vitrine que le menuisier est en train de poser, ou null.</summary>
        IReadOnlyShowcase Job { get; }
        double JobSecondsLeft { get; }

        Money PriceOf(ShowcaseSpot spot);
        CommandResult CanOrder(string spotId);
    }

    /// <summary>Vitrines d'un joueur. Elles sont fixées aux murs : elles restent dans l'ancien logement quand il déménage.</summary>
    public sealed class PlayerShowcases : IReadOnlyPlayerShowcases
    {
        private sealed class Showcase : IReadOnlyShowcase
        {
            public ShowcaseSpot Spot { get; set; }
            public ShowcaseFinish Finish { get; set; }
            public ShowcaseLight Light { get; set; }
            public ShowcaseBack Back { get; set; }
        }

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly List<Showcase> _installed = new List<Showcase>();
        private SpaceLayout _layout;
        private Showcase _job;

        public PlayerShowcases(Wallet wallet, PlayerProgress progress, SpaceLayout layout)
        {
            _wallet = wallet;
            _progress = progress;
            _layout = layout;
        }

        public event Action<ShowcaseChange, IReadOnlyShowcase> Changed;

        public IReadOnlyList<ShowcaseSpot> Spots => _layout.Showcases;
        public IReadOnlyList<IReadOnlyShowcase> Installed => _installed;
        public IReadOnlyShowcase Job => _job;
        public double JobSecondsLeft { get; private set; }

        public IReadOnlyShowcase Find(string spotId) => _installed.Find(showcase => showcase.Spot.Id == spotId);
        public Money PriceOf(ShowcaseSpot spot) => ShowcaseCatalog.Price(_progress.Premises, spot.Slots, _installed.Count);

        public CommandResult CanOrder(string spotId)
        {
            ShowcaseSpot spot = SpotOf(spotId);
            if (spot == null) return Rejected(RejectionReason.UnknownShowcase);
            if (Find(spotId) != null) return Rejected(RejectionReason.AlreadyOwned);
            if (_job != null) return Rejected(RejectionReason.CarpenterBusy);
            return PriceOf(spot) > _wallet.Balance ? Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Fait venir le menuisier, payé d'avance.</summary>
        public CommandResult Order(string spotId, ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back)
        {
            if (!ShowcaseCatalog.Exists(finish, light, back)) return Rejected(RejectionReason.UnknownShowcase);
            CommandResult result = CanOrder(spotId);
            if (result.IsAccepted) result = _wallet.Debit(PriceOf(SpotOf(spotId)), TransactionReason.Carpenter);
            if (!result.IsAccepted) return result;
            _job = new Showcase { Spot = SpotOf(spotId), Finish = finish, Light = light, Back = back };
            JobSecondsLeft = ShowcaseCatalog.CarpenterSeconds;
            Changed?.Invoke(ShowcaseChange.CarpenterCalled, _job);
            return result;
        }

        /// <summary>Change le bois, la lumière et le fond d'une vitrine posée. C'est offert.</summary>
        public CommandResult Customize(string spotId, ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back)
        {
            Showcase showcase = _installed.Find(item => item.Spot.Id == spotId);
            if (showcase == null || !ShowcaseCatalog.Exists(finish, light, back)) return Rejected(RejectionReason.UnknownShowcase);
            showcase.Finish = finish;
            showcase.Light = light;
            showcase.Back = back;
            Changed?.Invoke(ShowcaseChange.Customized, showcase);
            return CommandResult.Accepted;
        }

        internal void Advance(double seconds)
        {
            if (_job == null) return;
            JobSecondsLeft = Math.Max(0, JobSecondsLeft - seconds);
            if (JobSecondsLeft > 0) return;
            Showcase done = _job;
            _job = null;
            _installed.Add(done);
            Changed?.Invoke(ShowcaseChange.Installed, done);
        }

        internal void MoveTo(SpaceLayout layout)
        {
            _layout = layout;
            _installed.Clear();
            _job = null;
            JobSecondsLeft = 0;
        }

        internal ShowcasesSave CreateSave()
        {
            var save = new ShowcasesSave { jobSeconds = JobSecondsLeft };
            foreach (Showcase showcase in _installed) save.installed.Add(Write(showcase));
            if (_job != null) save.job.Add(Write(_job));
            return save;
        }

        internal void Restore(ShowcasesSave save)
        {
            if (save == null) return;
            foreach (ShowcaseSave entry in save.installed ?? new List<ShowcaseSave>())
                if (Read(entry) is Showcase showcase && Find(showcase.Spot.Id) == null) _installed.Add(showcase);
            _job = save.job != null && save.job.Count > 0 ? Read(save.job[0]) : null;
            if (_job != null && Find(_job.Spot.Id) != null) _job = null;
            JobSecondsLeft = _job != null ? EnergyCatalog.Clamp(save.jobSeconds, 0, ShowcaseCatalog.CarpenterSeconds) : 0;
        }

        private static ShowcaseSave Write(Showcase showcase) =>
            new ShowcaseSave { id = showcase.Spot.Id, finish = (int)showcase.Finish, light = (int)showcase.Light, back = (int)showcase.Back };

        private Showcase Read(ShowcaseSave entry)
        {
            ShowcaseSpot spot = entry == null ? null : SpotOf(entry.id);
            var finish = (ShowcaseFinish)(entry?.finish ?? 0);
            var light = (ShowcaseLight)(entry?.light ?? 0);
            var back = (ShowcaseBack)(entry?.back ?? 0);
            return spot != null && ShowcaseCatalog.Exists(finish, light, back) ? new Showcase { Spot = spot, Finish = finish, Light = light, Back = back } : null;
        }

        private ShowcaseSpot SpotOf(string spotId)
        {
            foreach (ShowcaseSpot spot in _layout.Showcases) if (spot.Id == spotId) return spot;
            return null;
        }

        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
