using System;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LanguageDropdown : RishElement<LanguageDropdownProps, LanguageDropdownState>, IPropsListener<LanguageDropdownProps>
    {
        private ReadOnlyCollection<LanguageOption> Options => Props.includeChatOnly ? UserPrefLanguage.ChatOptions : UserPrefLanguage.Options;

        void IPropsListener<LanguageDropdownProps>.PropsDidChange(LanguageDropdownProps? prev)
        {
            if (prev.HasValue && prev.Value.includeChatOnly == Props.includeChatOnly) return;

            SetupOptions();
        }
        void IPropsListener<LanguageDropdownProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var index = -1;
            for (int i = 0, n = State.options.Count; i < n; i++)
            {
                var code = State.options[i].metadata;
                if (code == Props.value)
                {
                    index = i;
                    break;
                }
            }

            return Dropdown.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                options: State.options,
                index: index,
                action: Sappy.OnIndexChanged
            );
        }

        [SapTarget]
        private void OnIndexChanged(int value) => Action(value >= 0 ? Options[value].code : null);

        private void SetupOptions()
        {
            using (ManagedContext.New())
            {
                SetOptions(Options.Select(option =>
                {
                    var language = Languages.Get(option.hashCode);
                    return new DropdownOption
                    {
                        label = option.nativeName.InsertScript(language.Script),
                        metadata = option.code
                    };
                }).ToArray());
            }
        }
    }

    [RishValueType]
    public struct LanguageDropdownProps
    {
        [Expand]
        public VisualAttributes attributes;

        public bool includeChatOnly;
        public string value;

        public Action<string> action;
    }

    [RishValueType]
    public struct LanguageDropdownState
    {
        public RishList<DropdownOption> options;
    }
}