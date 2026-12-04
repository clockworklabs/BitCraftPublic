using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using BitCraft.Internationalization;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefLanguage : UserPrefString
    {
        public new event Action<Language> ValueSaved;

        private static ReadOnlyCollection<LanguageOption> _options;
        public static ReadOnlyCollection<LanguageOption> Options
        {
            get
            {
                if (_options == null)
                {
                    var count = Languages.All.Count;
                    var options = new List<LanguageOption>(count);
                    for (var i = 0; i < count; i++)
                    {
                        var language = Languages.All[i];
                        if (language.SupportLevel == SupportLevel.ChatOnly) continue;
                        options.Add(new LanguageOption
                        {
                            hashCode = language.HashCode,
                            code = language.Code,
                            nativeName = language.GetNativeName()
                        });
                    }
                    options.Sort((a, b) => string.Compare(a.nativeName, b.nativeName, StringComparison.InvariantCultureIgnoreCase));
                    _options = options.AsReadOnly();
                }
                return _options;
            }
        }

        private static ReadOnlyCollection<LanguageOption> _chatOptions;
        public static ReadOnlyCollection<LanguageOption> ChatOptions
        {
            get
            {
                if (_chatOptions == null)
                {
                    var count = Languages.All.Count;
                    var options = new List<LanguageOption>(count);
                    for (var i = 0; i < count; i++)
                    {
                        var language = Languages.All[i];
                        options.Add(new LanguageOption
                        {
                            hashCode = language.HashCode,
                            code = language.Code,
                            nativeName = language.GetNativeName()
                        });
                    }
                    options.Sort((a, b) => string.Compare(a.nativeName, b.nativeName, StringComparison.InvariantCultureIgnoreCase));
                    _chatOptions = options.AsReadOnly();
                }
                return _chatOptions;
            }
        }

        public bool IncludeChatOnly { get; }

        private Language _value;
        public new Language Value
        {
            get => _value ?? Languages.SystemLanguage;
            private set => _value = value;
        }

        public UserPrefLanguage(string label, bool includeChatOnly, [CallerMemberName] string name = "") : base(label, Languages.SystemLanguage.Code, name)
        {
            IncludeChatOnly = includeChatOnly;

            base.OnDirty += Dirty;
            base.ValueSaved += OnValueSaved;
            OnValueSaved(base.Value);
        }

        private void Dirty()
        {
            Apply();
            Save();
        }

        private void OnValueSaved(string code)
        {
            var value = Languages.Get(code.GetHashCode());
            Value = IncludeChatOnly || value.SupportLevel != SupportLevel.ChatOnly ? value : Languages.SystemLanguage;
            ValueSaved?.Invoke(Value);
        }
    }

    public struct LanguageOption
    {
        public int hashCode;
        public string code;
        public string nativeName;
    }
}