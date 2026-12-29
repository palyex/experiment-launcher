using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le nom de chaque valeur est aussi celui de ses fichiers dans le dossier Audio (Achat.ogg, PasBois_1.ogg...).</summary>
    public enum SoundId
    {
        Interrupteur = 0,
        PorteOuvre,
        PorteFerme,
        Armoire,
        Achat,
        Livraison,
        Deballer,
        Prendre,
        Ranger,
        Monter,
        Brancher,
        Refus,
        Bouton,
        PasBois,
        PasDur,
        PasHerbe,
        Visser,
        Demarrage,
        Reussite,
        Niveau,
        Disjoncteur,
        /// <summary>Un carton vide que l'on plie.</summary>
        Plier,
        /// <summary>Des cartons qui tombent dans la poubelle.</summary>
        Jeter,

        // Montage : un son par geste.
        Boitier,
        Alimentation,
        CarteMere,
        Processeur,
        Barrette,
        Ventirad,
        CarteGraphique,
        Fiche,
        Panneau,
        /// <summary>Note de progression, de plus en plus haute.</summary>
        Carillon,
        /// <summary>Le PC est complet.</summary>
        Termine,
        Klaxon,
        /// <summary>Un véhicule heurte un mur.</summary>
        Choc,
        PasNeige,
        PasSable,
        /// <summary>Tôle et verre d'un gros choc.</summary>
        Accident,
        Verre,
        /// <summary>On sonne chez un client.</summary>
        Sonnette,
        Perceuse,
        /// <summary>Étincelle électrique.</summary>
        Arc,
        /// <summary>Baie vitrée qui coulisse sur son rail.</summary>
        BaieOuvre,
        BaieFerme,
        /// <summary>Pneus bloqués, juste avant un accident.</summary>
        Derapage
    }

    /// <summary>Associe chaque son à un ou plusieurs enregistrements ; plusieurs évitent l'effet de répétition.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Sons", fileName = "Sons")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SoundId id;
            [Range(0f, 1f)] public float volume = 1f;
            public AudioClip[] clips = Array.Empty<AudioClip>();
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Entry Find(SoundId id) => Array.Find(entries, entry => entry.id == id);

        public void Define(Entry[] value) => entries = value;
    }
}
