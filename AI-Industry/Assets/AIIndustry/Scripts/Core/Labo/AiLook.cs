using System;

namespace AIIndustry.Core
{
    public enum AiShape { Round = 0, Square, Hexagon, Drop, Flower, Pebble }
    public enum AiEyes { Tall = 0, Round, Happy, Square, Visor, Star }
    public enum AiTint { Blue = 0, Violet, Pink, Red, Orange, Yellow, Green, Turquoise, White, Black }
    public enum AiAura { None = 0, Ring, Orbit, Waves, Sparks }

    /// <summary>Sa façon de parler et de se tenir. Ne change rien aux gains.</summary>
    public enum AiMood { Kind = 0, Joker, Serious, Dreamy, Lively }

    /// <summary>Apparence de l'IA, choisie par le joueur dans l'Atelier. Gratuite et modifiable à tout moment.</summary>
    public readonly struct AiLook : IEquatable<AiLook>
    {
        public AiLook(AiShape shape, AiEyes eyes, AiTint tint, AiAura aura, AiMood mood)
        {
            Shape = shape;
            Eyes = eyes;
            Tint = tint;
            Aura = aura;
            Mood = mood;
        }

        public AiShape Shape { get; }
        public AiEyes Eyes { get; }
        public AiTint Tint { get; }
        public AiAura Aura { get; }
        public AiMood Mood { get; }

        public bool IsValid => Enum.IsDefined(typeof(AiShape), Shape) && Enum.IsDefined(typeof(AiEyes), Eyes) && Enum.IsDefined(typeof(AiTint), Tint)
            && Enum.IsDefined(typeof(AiAura), Aura) && Enum.IsDefined(typeof(AiMood), Mood);

        public AiLook With(AiShape shape) => new AiLook(shape, Eyes, Tint, Aura, Mood);
        public AiLook With(AiEyes eyes) => new AiLook(Shape, eyes, Tint, Aura, Mood);
        public AiLook With(AiTint tint) => new AiLook(Shape, Eyes, tint, Aura, Mood);
        public AiLook With(AiAura aura) => new AiLook(Shape, Eyes, Tint, aura, Mood);
        public AiLook With(AiMood mood) => new AiLook(Shape, Eyes, Tint, Aura, mood);

        public bool Equals(AiLook other) => Shape == other.Shape && Eyes == other.Eyes && Tint == other.Tint && Aura == other.Aura && Mood == other.Mood;
        public override bool Equals(object other) => other is AiLook look && Equals(look);
        public override int GetHashCode() => (int)Shape | (int)Eyes << 4 | (int)Tint << 8 | (int)Aura << 12 | (int)Mood << 16;
    }
}
