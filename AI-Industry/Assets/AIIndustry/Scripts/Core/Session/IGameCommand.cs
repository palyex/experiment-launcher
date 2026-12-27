namespace AIIndustry.Core
{
    /// <summary>
    /// Demande d'un joueur (« je bascule cette lampe »). Une commande décrit une intention ;
    /// c'est la session, donc le serveur, qui décide si elle est acceptée.
    /// </summary>
    public interface IGameCommand
    {
        CommandResult Execute(GameSession session, PlayerProfile sender);
    }
}
