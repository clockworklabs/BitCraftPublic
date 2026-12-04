using System;
using UnityEngine;
using SpacetimeRarity = BitCraft.Spacetime.Rarity;
using GlobalRarity = BitCraft.Global.Rarity;

namespace BitCraft.UI.Randy
{
    public struct Rarity
    {
        private int _value;

        public int v => this;

        private Rarity(int value)
        {
            _value = Mathf.Clamp(value, 0, 6);
        }

        public Rarity(SpacetimeRarity rarity) : this((int)rarity) { }
        public Rarity(GlobalRarity rarity) : this((int)rarity) { }

        public static Rarity Basic() => 0;
        public static Rarity Common() => 1;
        public static Rarity Uncommon() => 2;
        public static Rarity Rare() => 3;
        public static Rarity Epic() => 4;
        public static Rarity Legendary() => 5;
        public static Rarity Mythic() => 6;

        public static implicit operator Rarity(int value) => new Rarity(value);
        public static implicit operator int(Rarity spacer) => spacer._value;

        public static implicit operator Rarity(SpacetimeRarity rarity) => new((int)rarity);

        public string GetName() => _value switch
        {
            0 => "Basic",
            1 => "Common",
            2 => "Uncommon",
            3 => "Rare",
            4 => "Epic",
            5 => "Legendary",
            6 => "Mythic"
        };

        public override string ToString() => _value switch
        {
            0 => "basic",
            1 => "common",
            2 => "uncommon",
            3 => "rare",
            4 => "epic",
            5 => "legendary",
            6 => "mythic"
        };
    }
}