using UnityEngine.UIElements;

namespace BitCraft.Internationalization
{
    // Sorted by ISO code (https://en.wikipedia.org/wiki/ISO_15924)
    public enum Scripts { Arabic, Cyrillic, Greek, Hangul, HanziSimplified, HanziTraditional, Hebrew, HiraganaKatakanaKanji, Latin, Thai }

    public static class ScriptsExtensions
    {
        public static string GetCode(this Scripts script) => script switch
        {
            Scripts.Arabic => "arab",
            Scripts.Cyrillic => "cyrl",
            Scripts.Greek => "greek",
            Scripts.Hangul => "hang",
            Scripts.HanziSimplified => "hans",
            Scripts.HanziTraditional => "hant",
            Scripts.Hebrew => "hebr",
            Scripts.HiraganaKatakanaKanji => "jpan",
            Scripts.Latin => "latn",
            Scripts.Thai => "thai"
        };

        public static LanguageDirection GetLanguageDirection(this Scripts script) => script switch
        {
            Scripts.Hebrew or Scripts.Arabic => LanguageDirection.RTL,
            _ => LanguageDirection.LTR,
        };
    }
}