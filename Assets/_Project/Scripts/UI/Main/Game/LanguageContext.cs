using System;
using BitCraft.Internationalization;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LanguageContext : RishElement<LanguageContextProps, LanguageContextState>, IMountingListener, IPropsListener<LanguageContextProps>
    {
        private SapStem OnLanguageUpdateStem { get; } = new();
        public SapTargets OnLanguageUpdate => OnLanguageUpdateStem.Targets;

        private Language _language;
        public Language Language
        {
            get => _language;
            private set
            {
                if (_language == value) return;

                if (value != null)
                {
                    SetScript(value.SupportLevel == SupportLevel.ChatOnly && Props.skipChatOnly ? Languages.Default.Script : value.Script);
                    if (!Props.skipChatOnly || _language?.SupportLevel != SupportLevel.ChatOnly || value.SupportLevel != SupportLevel.ChatOnly)
                    {
                        OnLanguageUpdateStem.Send();
                    }
                }

                _language = value;
            }
        }

        void IMountingListener.ElementDidMount()
        {
            Language.OnLoaded.Add(Sappy.OnLanguageLoaded);
        }
        void IMountingListener.ElementWillUnmount()
        {
            Language.OnLoaded.Remove(Sappy.OnLanguageLoaded);
            Language = null;
        }

        void IPropsListener<LanguageContextProps>.PropsDidChange(LanguageContextProps? prev)
        {
            if (prev.HasValue && prev.Value.languageHashCode == Props.languageHashCode) return;

            Language = Languages.Get(Props.languageHashCode) ?? Languages.SystemLanguage;
        }
        void IPropsListener<LanguageContextProps>.PropsWillChange() { }

        protected override Element Render() => Div.Create(attributes: Props.attributes + State.script.GetCode(), children: Props.children);

        [SapTarget]
        private void OnLanguageLoaded(Language language)
        {
            if (language.HashCode != Props.languageHashCode) return;

            OnLanguageUpdateStem.Send();
        }
    }

    [RishValueType]
    public struct LanguageContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        public int languageHashCode;
        public bool skipChatOnly;

        public Children children;
    }

    [RishValueType]
    public struct LanguageContextState
    {
        public Scripts script;
    }
}