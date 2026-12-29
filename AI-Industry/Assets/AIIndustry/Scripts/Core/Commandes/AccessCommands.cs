using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// Agir chez un ami : monter ses PC, livrer ses clients, commander pour lui. La demande passe par les mêmes règles que les siennes,
    /// avec son argent et ses mains à soi. La partie vérifie le droit, quoi que dise l'ordinateur qui l'envoie.
    /// </summary>
    public sealed class ActForCommand : IGameCommand
    {
        private const AccessRight Hands = AccessRight.Build | AccessRight.Deliver;

        /// <summary>Un seul de ces droits suffit. Ce qui n'est pas ici ne se fait jamais pour un autre : vendre, déménager, couper le courant…</summary>
        private static readonly Dictionary<Type, AccessRight> Rights = new Dictionary<Type, AccessRight>
        {
            { typeof(PickUpParcelsCommand), AccessRight.Build }, { typeof(OpenBoxCommand), AccessRight.Build }, { typeof(TakeItemCommand), AccessRight.Build },
            { typeof(StoreHeldCommand), AccessRight.Build }, { typeof(TakeEmptyBoxCommand), AccessRight.Build }, { typeof(ThrowBoxesCommand), AccessRight.Build },
            { typeof(InstallHeldCommand), AccessRight.Build }, { typeof(ConnectCableCommand), AccessRight.Build }, { typeof(ToggleComputerCommand), AccessRight.Build },
            { typeof(TakeCableEndCommand), AccessRight.Build }, { typeof(PlugEndCommand), AccessRight.Build }, { typeof(DropCableEndCommand), AccessRight.Build },
            { typeof(PlaceHeldCommand), Hands }, { typeof(LiftComputerCommand), Hands }, { typeof(PullOutCommand), Hands },
            { typeof(LoadVehicleCommand), Hands }, { typeof(UnloadComputerCommand), Hands }, { typeof(UnloadItemCommand), Hands },
            { typeof(DeliverOrderCommand), AccessRight.Deliver }, { typeof(SetUpOrderCommand), AccessRight.Deliver }, { typeof(ConnectOrderCommand), AccessRight.Deliver }, { typeof(OrderCommand), AccessRight.Buy }
        };

        public ActForCommand(PlayerId owner, IGameCommand action)
        {
            Owner = owner;
            Action = action;
        }

        public PlayerId Owner { get; }
        public IGameCommand Action { get; }

        /// <summary>Vrai si cette action peut se faire pour un ami, à condition d'y être autorisé.</summary>
        public static bool CanAsk(IGameCommand action) => action != null && Rights.ContainsKey(action.GetType());

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (Owner == sender.Id || !session.TryGetPlayer(Owner, out PlayerProfile host)) return CommandResult.Rejected(RejectionReason.UnknownPlayer);
            if (!CanAsk(Action)) return CommandResult.Rejected(RejectionReason.NotAllowed);
            if ((host.Access.Of(sender.Id) & Rights[Action.GetType()]) == 0) return CommandResult.Rejected(RejectionReason.NoAccess);
            Work work = session.WorkOf(sender.Id);
            if (!(Action is OrderCommand) && work.Hardware.Hands != HandsContent.Empty && work.Owner != Owner) return CommandResult.Rejected(RejectionReason.HandsFull);
            return host.Hardware.As(sender.Id, () => Action.Execute(session, host));
        }
    }

    /// <summary>Rendre tout ce que l'on tient chez les autres, avant de partir par le tunnel par exemple.</summary>
    public sealed class LetGoCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            session.LetGo(sender.Id);
            return CommandResult.Accepted;
        }
    }
}
