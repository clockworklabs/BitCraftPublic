using UnityEngine;

namespace BitCraft.UI.Randy
{
    public struct Tier
    {
        public const int Max = 10;

        private int _value;

        public int v => this;

        private Tier(int value)
        {
            _value = Mathf.Clamp(value, 0, Max);
        }

        public static implicit operator Tier(int value) => new Tier(value);
        public static implicit operator int(Tier spacer) => spacer._value;

        public override string ToString() => _value switch
        {
            0 => "untiered",
            1 => "tier-1",
            2 => "tier-2",
            3 => "tier-3",
            4 => "tier-4",
            5 => "tier-5",
            6 => "tier-6",
            7 => "tier-7",
            8 => "tier-8",
            9 => "tier-9",
            10 => "tier-10"
        };
    }
}