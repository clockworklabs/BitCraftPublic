using System;
using System.Text;
using System.Text.RegularExpressions;
using BitCraft.Internationalization;

namespace BitCraft.UI.Randy
{
    public static class TextUtilities
    {
        public static string InsertScript(this string text, Scripts? script) => script.HasValue ? InsertScript(text, script.Value) : text;
        public static string InsertScript(this string text, Scripts script) => $"<style={script.GetCode()}-body>{text}</style>";

        public static string Replace(this string text, string pattern, Func<StringBuilder, Match, bool> replace)
        {
            if (replace == null) return text;
            
            var matches = Regex.Matches(text, pattern);
            
            if(matches.Count <= 0) return text;

            var builder = new StringBuilder();
            var index = 0;
            foreach (Match match in matches)
            {
                builder.Append(text.Substring(index, match.Index - index));
                index = match.Index + match.Length;

                if (!match.Success || !replace.Invoke(builder, match))
                {
                    builder.Append(match.Value);
                }
            }

            if (index < text.Length)
            {
                builder.Append(text.Substring(index, text.Length - index));
            }
            
            return builder.ToString();
        }
    }
}