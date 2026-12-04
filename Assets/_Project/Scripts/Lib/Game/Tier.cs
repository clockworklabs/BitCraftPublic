using BitCraft.Internationalization;
using Unity.Collections;

namespace BitCraft
{
    public static class Tier
    {
        // Roman numerals are the same in every language, so they are never translated.
        public static string ToString(uint tier)
        {
            var numeral = Numeral(tier);
            return numeral.Length == 0 ? numeral : I18N.DontLocalize(numeral);
        }

        [SkipI18n]
        private static string Numeral(uint tier)
        {
            return tier switch
            {
                0 => "",
                1 => "I",
                2 => "II",
                3 => "III",
                4 => "IV",
                5 => "V",
                6 => "VI",
                _ => "",
            };
        }

    }
}