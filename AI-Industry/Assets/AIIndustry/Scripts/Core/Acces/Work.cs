namespace AIIndustry.Core
{
    /// <summary>Où un joueur a les mains en ce moment : chez lui, ou chez un ami qu'il aide.</summary>
    public readonly struct Work
    {
        public Work(PlayerId owner, IReadOnlyPlayerHardware hardware)
        {
            Owner = owner;
            Hardware = hardware;
        }

        /// <summary>À qui est ce matériel.</summary>
        public PlayerId Owner { get; }

        /// <summary>Ce matériel, avec les mains du joueur.</summary>
        public IReadOnlyPlayerHardware Hardware { get; }
    }
}
