using System;

namespace BitCraft.UI.Randy
{
    public static class RarityFormat
    {
        public static string Default(int rarity) => rarity switch
        {
            0 => "Basic",
            1 => "Common",
            2 => "Uncommon",
            3 => "Rare",
            4 => "Epic",
            5 => "Legendary",
            6 => "Mythic",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}