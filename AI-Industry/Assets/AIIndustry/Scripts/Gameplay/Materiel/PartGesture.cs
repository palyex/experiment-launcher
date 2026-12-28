using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Le geste qui met une pièce en place, comme dans la vraie vie : une barrette s'enfonce d'un côté puis de l'autre,
    /// une carte graphique s'engage de biais, un ventirad se visse d'un quart de tour. Repère de la place : la pièce entre vers +Z.
    /// </summary>
    internal sealed class PartGesture
    {
        /// <summary>Une étape du geste, depuis la précédente.</summary>
        public readonly struct Step
        {
            public Step(float seconds, float height, Vector3 tilt, SoundId? sound, float strength = 0f)
            {
                Seconds = seconds;
                Height = height;
                Tilt = tilt;
                Sound = sound;
                Strength = strength;
            }

            public float Seconds { get; }

            /// <summary>Distance qui reste avant d'être en place, en mètres.</summary>
            public float Height { get; }
            public Vector3 Tilt { get; }

            /// <summary>Son à la fin de l'étape, au contact.</summary>
            public SoundId? Sound { get; }

            /// <summary>Force du choc : il secoue un peu le PC et fait jaillir des éclats.</summary>
            public float Strength { get; }
        }

        private PartGesture(params Step[] steps)
        {
            Steps = steps;
            foreach (Step step in steps) Seconds += step.Seconds;
        }

        /// <summary>La première étape donne la pose de départ, au-dessus de la place.</summary>
        public Step[] Steps { get; }
        public float Seconds { get; }

        private static readonly PartGesture
            Case = new PartGesture(new Step(0f, 0.02f, Vector3.zero, null), new Step(0.1f, 0f, Vector3.zero, SoundId.Boitier, 0.4f)),
            PowerSupply = new PartGesture(new Step(0f, 0.09f, new Vector3(0f, -9f, 0f), null), new Step(0.16f, 0.03f, new Vector3(0f, -3f, 0f), null), new Step(0.12f, 0f, Vector3.zero, SoundId.Alimentation, 1f)),
            Motherboard = new PartGesture(new Step(0f, 0.08f, new Vector3(0f, 14f, 0f), null), new Step(0.2f, 0.014f, new Vector3(0f, 7f, 0f), null), new Step(0.14f, 0f, Vector3.zero, SoundId.CarteMere, 0.7f)),
            Processor = new PartGesture(new Step(0f, 0.05f, new Vector3(0f, 0f, 24f), null), new Step(0.24f, 0.008f, Vector3.zero, null), new Step(0.16f, 0f, Vector3.zero, SoundId.Processeur, 0.35f)),
            Memory = new PartGesture(new Step(0f, 0.06f, new Vector3(5f, 0f, 0f), null), new Step(0.13f, 0.006f, new Vector3(3.2f, 0f, 0f), SoundId.Barrette, 0.3f), new Step(0.15f, 0.004f, new Vector3(1.6f, 0f, 0f), null), new Step(0.07f, 0f, Vector3.zero, SoundId.Barrette, 0.6f)),
            Storage = new PartGesture(new Step(0f, 0.05f, new Vector3(0f, 22f, 0f), null), new Step(0.18f, 0.008f, new Vector3(0f, 16f, 0f), null), new Step(0.13f, 0f, Vector3.zero, SoundId.Barrette, 0.4f)),
            Cooler = new PartGesture(new Step(0f, 0.08f, new Vector3(0f, 0f, -28f), null), new Step(0.18f, 0.01f, new Vector3(0f, 0f, -20f), null), new Step(0.2f, 0f, Vector3.zero, SoundId.Ventirad, 0.7f)),
            GraphicsCard = new PartGesture(new Step(0f, 0.1f, new Vector3(0f, 8f, 0f), null), new Step(0.2f, 0.022f, new Vector3(0f, 4f, 0f), null), new Step(0.12f, 0.018f, new Vector3(0f, 1f, 0f), null), new Step(0.09f, 0f, Vector3.zero, SoundId.CarteGraphique, 1f));

        /// <summary>Pièces d'un serveur : elles coulissent dans la baie, bien droites, et se verrouillent au fond.</summary>
        private static PartGesture Drawer(float travel, SoundId sound, float strength) => new PartGesture(
            new Step(0f, travel, Vector3.zero, null), new Step(0.2f + travel * 0.5f, 0.03f, Vector3.zero, null), new Step(0.09f, 0f, Vector3.zero, sound, strength));

        public static PartGesture For(ComponentCategory category, bool isServer)
        {
            if (isServer)
                switch (category)
                {
                    case ComponentCategory.Case: return Case;
                    case ComponentCategory.PowerSupply: return Drawer(0.6f, SoundId.Alimentation, 0.9f);
                    case ComponentCategory.Motherboard: return Drawer(0.5f, SoundId.CarteMere, 0.7f);
                    case ComponentCategory.Processor: return Drawer(0.24f, SoundId.Processeur, 0.4f);
                    case ComponentCategory.Cooler: return Drawer(0.3f, SoundId.Ventirad, 0.6f);
                    case ComponentCategory.Memory: return Drawer(0.24f, SoundId.Barrette, 0.5f);
                    case ComponentCategory.Storage: return Drawer(0.4f, SoundId.Alimentation, 0.7f);
                    case ComponentCategory.GraphicsCard: return Drawer(0.6f, SoundId.CarteGraphique, 1f);
                }
            switch (category)
            {
                case ComponentCategory.Case: return Case;
                case ComponentCategory.PowerSupply: return PowerSupply;
                case ComponentCategory.Motherboard: return Motherboard;
                case ComponentCategory.Processor: return Processor;
                case ComponentCategory.Memory: return Memory;
                case ComponentCategory.Storage: return Storage;
                case ComponentCategory.Cooler: return Cooler;
                case ComponentCategory.GraphicsCard: return GraphicsCard;
                default: throw new ArgumentOutOfRangeException(nameof(category), category, null);
            }
        }

        /// <summary>Pose de la pièce à cet instant du geste. Elle accélère vers chaque contact.</summary>
        /// <param name="done">Nombre d'étapes terminées, départ compris.</param>
        public (Vector3 Position, Quaternion Rotation) At(float time, out int done)
        {
            done = 1;
            while (done < Steps.Length && time >= Steps[done].Seconds) time -= Steps[done++].Seconds;
            Step from = Steps[done - 1];
            if (done == Steps.Length) return (Vector3.zero, Quaternion.identity);
            Step to = Steps[done];
            float t = time / to.Seconds;
            t *= t;
            return (new Vector3(0f, 0f, -Mathf.Lerp(from.Height, to.Height, t)), Quaternion.Euler(Vector3.Lerp(from.Tilt, to.Tilt, t)));
        }
    }
}
