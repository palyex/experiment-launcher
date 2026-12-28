using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerPets
    {
        /// <summary>Animal qui suit le joueur, ou null.</summary>
        PetDefinition Current { get; }
        IReadOnlyCollection<PetDefinition> Owned { get; }
        bool Owns(PetDefinition pet);
        CommandResult CanAdopt(PetDefinition pet);
    }

    /// <summary>Animaux d'un joueur. Un seul le suit à la fois ; les autres attendent à l'animalerie.</summary>
    public sealed class PlayerPets : IReadOnlyPlayerPets
    {
        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly HashSet<PetDefinition> _owned = new HashSet<PetDefinition>();

        public PlayerPets(Wallet wallet, PlayerProgress progress)
        {
            _wallet = wallet;
            _progress = progress;
        }

        public event Action Changed;

        public PetDefinition Current { get; private set; }
        public IReadOnlyCollection<PetDefinition> Owned => _owned;
        public bool Owns(PetDefinition pet) => pet != null && _owned.Contains(pet);

        public CommandResult CanAdopt(PetDefinition pet)
        {
            if (pet == null) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (Owns(pet)) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (pet.RequiredLevel > _progress.Level) return CommandResult.Rejected(RejectionReason.LevelTooLow);
            return pet.Price > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Appelle un animal, en l'adoptant s'il n'est pas encore au joueur. Texte vide : tous restent à l'animalerie.</summary>
        internal CommandResult Call(string id)
        {
            PetDefinition pet = null;
            if (!string.IsNullOrEmpty(id))
            {
                pet = PetCatalog.Find(id);
                if (!Owns(pet))
                {
                    CommandResult result = CanAdopt(pet);
                    if (result.IsAccepted) result = _wallet.Debit(pet.Price, TransactionReason.Pet);
                    if (!result.IsAccepted) return result;
                    _owned.Add(pet);
                }
            }
            Current = pet;
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        internal PetsSave CreateSave() => new PetsSave { owned = _owned.Select(pet => pet.Id).ToList(), current = Current?.Id ?? "" };

        internal void Restore(PetsSave save)
        {
            foreach (string id in save?.owned ?? new List<string>())
                if (PetCatalog.Find(id) is PetDefinition pet) _owned.Add(pet);
            if (PetCatalog.Find(save?.current) is PetDefinition current && Owns(current)) Current = current;
        }
    }
}
