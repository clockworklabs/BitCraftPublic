using System;
using System.Collections.Generic;
using System.Text;

namespace BitCraft.Internationalization
{
    public sealed class LocalizedSearchCache
    {
        private readonly Dictionary<string, (string english, string localized)> _names = new(StringComparer.Ordinal);
        private string _lastSearchText;
        private string _normalizedSearchText;

        public Language Language { get; }

        public LocalizedSearchCache(Language language)
        {
            Language = language ?? throw new ArgumentNullException(nameof(language));
        }

        private string GetSearchText(string searchText)
        {
            if (_lastSearchText != searchText)
            {
                _lastSearchText = searchText;
                var normalized = Normalize(searchText);
                _normalizedSearchText = string.IsNullOrWhiteSpace(normalized) ? string.Empty : normalized;
            }

            return _normalizedSearchText;
        }

        private (string english, string localized) GetNames(string sourceText)
        {
            if (!_names.TryGetValue(sourceText, out var names))
            {
                var english = Normalize(I18N.Get(sourceText, Languages.Default));
                var localized = Language.HashCode != Languages.Default.HashCode ? Normalize(I18N.Get(sourceText, Language)) : null; // The default language needs only the resolved English text, including its templates.
                names = (english, localized);
                _names[sourceText] = names;
            }

            return names;
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            try
            {
                return value.Normalize(NormalizationForm.FormKC);
            }
            catch (ArgumentException)
            {
                return value; // Input can briefly contain an incomplete surrogate pair during editing.
            }
        }

        public bool Matches(string sourceText, string searchText)
        {
            var query = GetSearchText(searchText);
            if (query.Length == 0)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(sourceText))
            {
                return false;
            }

            var (english, localized) = GetNames(sourceText);
            return english.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                   (localized != null && localized.Contains(query, StringComparison.OrdinalIgnoreCase));
        }
    }
}