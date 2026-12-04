using System;
using System.Text.RegularExpressions;

namespace BitCraft.Internationalization
{
    public static class I18N
    {
        public const bool ENABLED = true;
        public const bool DISABLED = !ENABLED;
        public const string TEMPLATE_SEPARATOR = "|~";
        public const string NO_LOCALIZATION_MARKER = "[[NoI18n]]";
        public const string SANITIZATION_MARKER = "\uE000"; //Guaranteed reserved character

        private static string[] FormatArgs = new string[16];
        private static Regex TemplateArgRegex = new Regex(@"\{(\d+)\}"); //Match "{#}"

        public static string Get(string value) => Get(value, UserPrefs.Language.Value);
        public static string Get(string value, Language language)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (DISABLED || language == null) return value;

            var parts = value.Split(TEMPLATE_SEPARATOR);

            //Trivial cases
            if (parts.Length == 1)
            {
                return LocalizeInternal(value, language);
            }
            if (parts.Length == 2)
            {
                var format = LocalizeInternal(parts[0], language);
                var arg = LocalizeInternal(parts[1], language);
                return string.Format(format, arg);
            }

            if (FormatArgs.Length < parts.Length - 1)
            {
                FormatArgs = new string[parts.Length];
            }

            parts[^1] = LocalizeInternal(parts[^1], language);
            var availableArgs = 1;

            //Process parts backwards, replace localized and templated pieces in-place
            for (var i = parts.Length - 2; i >= 0; i--)
            {
                var piece = LocalizeInternal(parts[i], language);
                var argsCount = RegexMaxTemplatedArg(piece);
                if (argsCount > 0) //Piece has templated args. Resolve templating
                {
                    if (argsCount > availableArgs) throw new Exception($"Incorrect number of template parameters for string '{value}'");

                    var argStartIndex = i + 1;
                    Array.Copy(parts, argStartIndex, FormatArgs, 0, argsCount);
                    piece = string.Format(piece, FormatArgs);
                    availableArgs -= argsCount;
                    if (availableArgs > 0) //There are leftover arguments, likely to be used by next formatted piece
                    {
                        //Move excess args not used by this format
                        Array.Copy(parts, argStartIndex + argsCount, parts, argStartIndex, availableArgs);
                    }
                }

                parts[i] = piece;
                availableArgs++;
            }

            if (availableArgs != 1) throw new Exception($"Too many arguments in a templated string '{value}'");

            return parts[0];
        }

        private static int RegexMaxTemplatedArg(string str)
        {
            var stringSpan = str.AsSpan();
            var matches = TemplateArgRegex.Matches(str);
            var c = matches.Count;
            var max = -1;
            for (var i = 0; i < c; i++)
            {
                var m = matches[i];
                var start = m.Index + 1;
                var end = m.Index + m.Length - 1;
                max = Math.Max(max, int.Parse(stringSpan[start..end]));
            }
            return max + 1;
        }

        private static string LocalizeInternal(string value, Language language)
        {
            value = Unsanitize(value);
            if (value.StartsWith(NO_LOCALIZATION_MARKER, StringComparison.CurrentCultureIgnoreCase))
            {
                return value[NO_LOCALIZATION_MARKER.Length..];
            }
            return language.HashCode == Languages.Default.HashCode || !language.TryGetRaw(value, out var rawValue) ? value : rawValue;
        }

        public static string DontLocalize(string s)
        {
            return $"{NO_LOCALIZATION_MARKER}{s}";
        }

        public static string Unsanitize(string s)
        {
            return s?.Replace(SANITIZATION_MARKER, TEMPLATE_SEPARATOR);
        }
    }
}

[System.AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = false)]
sealed class SkipI18nAttribute : Attribute
{
    public enum FSkipType
    {
        None = 0,
        DontScrapeStrings = 1,
        DontReformatStrings = 2,

        All = DontScrapeStrings | DontReformatStrings,
    }

    public readonly FSkipType SkipType;

    public SkipI18nAttribute(FSkipType skipType = FSkipType.All)
    {
        SkipType = skipType;
    }
}