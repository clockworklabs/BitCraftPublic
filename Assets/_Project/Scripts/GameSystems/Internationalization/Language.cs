using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BitCraft.GameSystems.AssetManagement;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using BitCraft.Global;

namespace BitCraft.Internationalization
{
    public class Language
    {
        private static SapStem<Language> OnLoadedStem { get; } = new();
        public static SapTargets<Language> OnLoaded => OnLoadedStem.Targets;

        public string Code { get; }
        public Scripts Script { get; }
        public SupportLevel SupportLevel { get; }
        private Language Fallback { get; }

        public int HashCode { get; }
        public LanguageDirection Direction { get; }

        private Dictionary<string, int> _indices;
        private Dictionary<string, int> Indices
        {
            get
            {
                if (_indices == null)
                {
                    _indices = new Dictionary<string, int>();
                    AddressableAssetsManager.LoadI18NCsv(Code, OnPackLoaded);
                }

                return _indices;
            }
        }
        private Dictionary<int, string> CsvValues { get; } = new();
        private Dictionary<int, string> LocalCorrections { get; } = new();
        private Dictionary<int, string> RemoteCorrections { get; } = new();

        public Language(string code, Scripts script, SupportLevel supportLevel, Language fallback = null)
        {
            Code = code;
            Script = script;
            SupportLevel = supportLevel;
            Fallback = fallback;

            HashCode = code.GetHashCode();
            Direction = script.GetLanguageDirection();

            GameInitializer.OnSubscriptionsLoaded += SubscribeToRemoteCorrections;
        }

        private void SubscribeToRemoteCorrections()
        {
            RemoteCorrections.Clear();
            foreach (var correction in SpacetimeService.global.Db.TranslationCorrections.Lang.Filter(Code))
            {
                RemoteCorrections[(int)correction.StringIndex] = correction.Translation;
            }

            OnLoadedStem.Send(this);

            SpacetimeService.global.Db.TranslationCorrections.OnInsert += TranslationCorrections_OnInsert;
            SpacetimeService.global.Db.TranslationCorrections.OnDelete += TranslationCorrections_OnDelete;
            SpacetimeService.global.Db.TranslationCorrections.OnUpdate += TranslationCorrections_OnUpdate;
        }

        private void TranslationCorrections_OnInsert(EventContext context, TranslationCorrections row)
        {
            if (row.Lang != Code) return;

            RemoteCorrections[(int)row.StringIndex] = row.Translation;
            OnLoadedStem.Send(this);
        }
        private void TranslationCorrections_OnDelete(EventContext context, TranslationCorrections row)
        {
            if (row.Lang != Code || !RemoteCorrections.Remove((int)row.StringIndex)) return;

            OnLoadedStem.Send(this);
        }
        private void TranslationCorrections_OnUpdate(EventContext context, TranslationCorrections oldRow, TranslationCorrections newRow)
        {
            if (newRow.Lang != Code) return;

            RemoteCorrections[(int)newRow.StringIndex] = newRow.Translation;
            OnLoadedStem.Send(this);
        }

        public bool Contains(string key) => Indices.ContainsKey(key);

        public int GetIndex(string key)
        {
            if (Indices.TryGetValue(key, out var id))
            {
                return id;
            }
            // TextFinder stores \r as \n
            if (key.IndexOf('\r') >= 0 && Indices.TryGetValue(key.Replace("\r\n", "\n").Replace('\r', '\n'), out id))
            {
                return id;
            }
            return Fallback?.GetIndex(key) ?? 0;
        }
        public bool TryGetIndex(string key, out int result)
        {
            result = GetIndex(key);
            return result > 0;
        }

        public string GetRaw(int index)
        {
            if (!LocalCorrections.TryGetValue(index, out var raw))
            {
                if (!RemoteCorrections.TryGetValue(index, out raw))
                {
                    raw = CsvValues.GetValueOrDefault(index);
                }
            }

            return string.IsNullOrWhiteSpace(raw) ? Fallback?.GetRaw(index) : raw;
        }

        public bool TryGetRaw(int index, out string result)
        {
            result = GetRaw(index);
            return result != null;
        }

        public string GetRaw(string key) => TryGetIndex(key, out var id) ? GetRaw(id) : null;
        public bool TryGetRaw(string key, out string result)
        {
            result = GetRaw(key);
            return result != null;
        }

        public void CorrectTranslation(int index, string value)
        {
            if (!Update(index, value)) return;

            SpacetimeService.global.Reducers.CorrectTranslation((uint)index, Code, value);

            OnLoadedStem.Send(this);
        }

        private List<Record> Records { get; set; }
        private Dictionary<int, int> RowIndices { get; } = new();

#if UNITY_EDITOR
        private string AssetPath { get; set; }
        private UnityEditor.GUID AssetGUID { get; set; }
        public void OverrideCsvRaw(int index, string value)
        {
            if (!RowIndices.TryGetValue(index, out var rowIndex) || !Update(index, value)) return;

            var record = Records[rowIndex];
            record.translation = value;
            record.validated = DateTime.UtcNow.ToString("o");
            Records[rowIndex] = record;

            using var streamWriter = new StreamWriter(AssetPath);
            using var csvWriter = new CsvHelper.CsvWriter(streamWriter, CultureInfo.InvariantCulture);

            csvWriter.Configuration.RegisterClassMap<RecordMap>();
            csvWriter.WriteRecords(Records);
            // UnityEditor.AssetDatabase.SaveAssetIfDirty(AssetGUID);
            // UnityEditor.AssetDatabase.ImportAsset(AssetPath);

            OnLoadedStem.Send(this);
        }
#endif

        public bool TryGetValidatedDateTime(int index, out DateTime result)
        {
            if (!RowIndices.TryGetValue(index, out var rowIndex) || rowIndex < 0 || rowIndex >= Records.Count)
            {
                result = default;
                return false;
            }

            return Records[rowIndex].TryGetValidatedDateTime(out result);
        }

        private bool Update(int index, string value)
        {
            var valid = true; // TODO: Double check amount of parameters is kept the same

            if (valid)
            {
                LocalCorrections[index] = value;
            }

            return valid;
        }

        private void OnPackLoaded(TextAsset csv)
        {
            if (csv != null)
            {
                using var stringReader = new StringReader(csv.text);
                using var csvReader = new CsvHelper.CsvReader(stringReader, CultureInfo.InvariantCulture);
                var records = csvReader.GetRecords<Record>().ToList();
#if UNITY_EDITOR
                AssetPath = UnityEditor.AssetDatabase.GetAssetPath(csv);
                AssetGUID = UnityEditor.AssetDatabase.GUIDFromAssetPath(AssetPath);
                Records = records;
                RowIndices.Clear();
#endif
                for (int i = 0, n = records.Count; i < n; i++)
                {
                    var record = records[i];
                    if (record.index <= 0 || string.IsNullOrWhiteSpace(record.source) || string.IsNullOrWhiteSpace(record.translation))
                    {
                        Debug.LogError($"Skip: {record}");
                        continue;
                    }
                    Indices[record.source] = record.index;
                    CsvValues[record.index] = record.translation;
#if UNITY_EDITOR
                    RowIndices.Add(record.index, i);
#endif
                }
            }

            OnLoadedStem.Send(this);
        }

        // TODO: These should be the keys in the csv
        public string GetName() => Code switch
        {
            "bg" => "Bulgarian",
            "cs" => "Czech",
            "da" => "Danish",
            "de" => "German",
            "el" => "Greek",
            "en" => "English",
            "es" => "Spanish",
            "fi" => "Finnish",
            "fr" => "French",
            "hu" => "Hungarian",
            "id" => "Indonesian",
            "it" => "Italian",
            "jp" => "Japanese",
            "ko" => "Korean",
            "nl" => "Dutch",
            "no" => "Norwegian",
            "pl" => "Polish",
            "pt-PT" => "Portuguese (Portugal)",
            "pt-BR" => "Portuguese (Brazil)",
            "ro" => "Romanian",
            "ru" => "Russian",
            "sv" => "Swedish",
            "th" => "Thai",
            "tr" => "Turkish",
            "uk" => "Ukrainian",
            "vi" => "Vietnamese",
            "zh-Hans" => "Chinese (Simplified)",
            "zh-Hant" => "Chinese (Traditional)",
        };
        // TODO: These should be in the csv
        public string GetNativeName() => Code switch
        {
            "bg" => "Български",
            "cs" => "Čeština",
            "da" => "Dansk",
            "de" => "Deutsch",
            "el" => "Ελληνικά",
            "en" => "English",
            "es" => "Español",
            "fi" => "Suomi",
            "fr" => "Français",
            "hu" => "Magyar",
            "id" => "Bahasa Indonesia",
            "it" => "Italiano",
            "jp" => "日本語",
            "ko" => "한국어",
            "nl" => "Nederlands",
            "no" => "Norsk",
            "pl" => "Polski",
            "pt-PT" => "Português (Portugal)",
            "pt-BR" => "Português (Brasil)",
            "ro" => "Română",
            "ru" => "Русский",
            "sv" => "Svenska",
            "th" => "ไทย",
            "tr" => "Türkçe",
            "uk" => "Українська",
            "vi" => "Tiếng Việt",
            "zh-Hans" => "简体中文",
            "zh-Hant" => "繁體中文",
        };

        public override string ToString() => Code;
        public override int GetHashCode() => HashCode;
    }

    public class LatinScriptLanguage : Language
    {
        public LatinScriptLanguage(string code, SupportLevel supportLevel, Language fallback = null) : base(code, Scripts.Latin, supportLevel, fallback) { }
    }
    public class CyrillicScriptLanguage : Language
    {
        public CyrillicScriptLanguage(string code, SupportLevel supportLevel, Language fallback = null) : base(code, Scripts.Cyrillic, supportLevel, fallback) { }
    }
}