using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerStyle
    {
        /// <summary>Style posé, ou null pour l'aspect d'origine.</summary>
        StyleDefinition Current(StyleTarget target);
        bool Owns(StyleDefinition style);
        CommandResult CanBuy(StyleDefinition style);
    }

    /// <summary>Styles achetés et posés par un joueur. Un style acheté l'est pour toujours, et suit les déménagements.</summary>
    public sealed class PlayerStyle : IReadOnlyPlayerStyle
    {
        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly HashSet<StyleDefinition> _owned = new HashSet<StyleDefinition>();
        private readonly Dictionary<StyleTarget, StyleDefinition> _current = new Dictionary<StyleTarget, StyleDefinition>();

        public PlayerStyle(Wallet wallet, PlayerProgress progress)
        {
            _wallet = wallet;
            _progress = progress;
        }

        public event Action<StyleTarget> Changed;

        public StyleDefinition Current(StyleTarget target) => _current.TryGetValue(target, out StyleDefinition style) ? style : null;
        public bool Owns(StyleDefinition style) => style != null && _owned.Contains(style);

        public CommandResult CanBuy(StyleDefinition style)
        {
            if (style == null) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (Owns(style)) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (style.RequiredLevel > _progress.Level) return CommandResult.Rejected(RejectionReason.LevelTooLow);
            return _progress.Local(style.Price) > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Achète un style et le pose aussitôt.</summary>
        public CommandResult Buy(string id)
        {
            StyleDefinition style = StyleCatalog.Find(id);
            CommandResult result = CanBuy(style);
            if (result.IsAccepted) result = _wallet.Debit(_progress.Local(style.Price), TransactionReason.Style);
            if (!result.IsAccepted) return result;
            _owned.Add(style);
            return Set(style.Target, style);
        }

        /// <param name="id">Style déjà acheté, ou null pour revenir à l'aspect d'origine.</param>
        public CommandResult Apply(StyleTarget target, string id)
        {
            if (!Enum.IsDefined(typeof(StyleTarget), target)) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            StyleDefinition style = StyleCatalog.Find(id);
            if (id != null && (!Owns(style) || style.Target != target)) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            return Set(target, style);
        }

        private CommandResult Set(StyleTarget target, StyleDefinition style)
        {
            if (Current(target) == style) return CommandResult.Accepted;
            if (style == null) _current.Remove(target);
            else _current[target] = style;
            Changed?.Invoke(target);
            return CommandResult.Accepted;
        }

        internal void Reset()
        {
            _owned.Clear();
            _current.Clear();
        }

        internal StyleSave CreateSave() => new StyleSave { owned = _owned.Select(style => style.Id).ToList(), current = _current.Values.Select(style => style.Id).ToList() };

        internal void Restore(StyleSave save)
        {
            foreach (string id in save?.owned ?? new List<string>())
                if (StyleCatalog.Find(id) is StyleDefinition style) _owned.Add(style);
            foreach (string id in save?.current ?? new List<string>())
                if (StyleCatalog.Find(id) is StyleDefinition style && Owns(style)) _current[style.Target] = style;
        }
    }
}
