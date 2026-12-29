using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Une carte du jeu et ce qu'on y trouve. Toutes sont dans la scène, au même endroit : GameBootstrap ne montre que celle où se trouve le joueur.
    /// </summary>
    public sealed class RegionView : MonoBehaviour
    {
        /// <summary>Lieu écrit sur la carte.</summary>
        [Serializable]
        public struct Place
        {
            public string name;
            public Vector3 position;

            /// <summary>Icône du PC, sans « ico-- ».</summary>
            public string icon;
        }

        [SerializeField] private Region region;
        [Tooltip("Décors qui n'existent que dans cette région.")]
        [SerializeField] private GameObject[] roots = Array.Empty<GameObject>();
        [Tooltip("Maisons vides, une par terrain de joueur.")]
        [SerializeField] private GameObject[] freeHouses = Array.Empty<GameObject>();
        [SerializeField] private ClothesShop shop;
        [SerializeField] private PetShop petShop;
        [Tooltip("Passages vers les autres régions : tunnels, ferry. On ressort par celui qui ramène d'où l'on vient.")]
        [SerializeField] private TunnelView[] tunnels = Array.Empty<TunnelView>();
        [Tooltip("Ce que montre l'application Carte, en x et z.")]
        [SerializeField] private Rect map;
        [Tooltip("Plus bas, on est tombé à l'eau : le joueur est ramené sur la route.")]
        [SerializeField] private float lowest = -1.5f;
        [SerializeField] private Place[] places = Array.Empty<Place>();
        [Tooltip("Trombe d'eau des orages. Vide loin de la mer.")]
        [SerializeField] private SeaStorm storm;

        [Tooltip("Avion de ligne de la région.")]
        [SerializeField] private AirplaneView airplane;

        public AirplaneView Airplane => airplane;
        public Region Region => region;
        public SeaStorm Storm => storm;
        public GameObject[] FreeHouses => freeHouses;
        public ClothesShop Shop => shop;
        public PetShop PetShop => petShop;
        public TunnelView[] Tunnels => tunnels;

        /// <summary>Passage par lequel le joueur est arrivé.</summary>
        public TunnelView Door { get; private set; }

        internal void EnterFrom(Region from)
        {
            Door = Array.Find(tunnels, tunnel => tunnel.LeadsTo == from);
            if (Door == null) Door = tunnels[0];
        }
        public Rect Map => map;
        public float Lowest => lowest;
        public Place[] Places => places;

        /// <summary>Appelé par l'éditeur.</summary>
        public RegionView Define(Rect area, params Place[] landmarks)
        {
            map = area;
            places = landmarks;
            return this;
        }

        public void SetShown(bool isShown)
        {
            foreach (GameObject root in roots) root.SetActive(isShown);
        }
    }
}
