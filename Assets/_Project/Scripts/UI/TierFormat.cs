using BitCraft.Internationalization;

namespace BitCraft.UI.Randy
{
    public static class TierFormat
    {
        public static string LongName(Tier tier) => tier.v switch
        {
            0 => "Untiered",
            1 => "Tier 1",
            2 => "Tier 2",
            3 => "Tier 3",
            4 => "Tier 4",
            5 => "Tier 5",
            6 => "Tier 6",
            7 => "Tier 7",
            8 => "Tier 8",
            9 => "Tier 9",
            10 => "Tier 10"
        };
        // Numerals read the same in every language. Keeping them out of the scrape
        // also stops a bare "I" from sharing a translation with unrelated text.
        public static string Roman(Tier tier) => tier.v == 0 ? "Untiered" : I18N.DontLocalize(RomanNumeral(tier.v));

        [SkipI18n]
        private static string RomanNumeral(int tier) => tier switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            6 => "VI",
            7 => "VII",
            8 => "VIII",
            9 => "IX",
            10 => "X"
        };
    }
}