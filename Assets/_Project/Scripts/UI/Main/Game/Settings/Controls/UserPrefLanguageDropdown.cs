using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefLanguageDropdown : RishElement<UserPrefLanguageDropdownProps, UserPrefLanguageDropdownState>, IPropsListener
    {
        private UserPrefLanguage Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefLanguage;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueSaved += Sappy.OnSaved;

            InitialSetup();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueSaved -= Sappy.OnSaved;
        }

        protected override Element Render()
        {
            if (Pref == null) return Element.Null;

            var dropdown = LanguageDropdown.Create(
                className: "settings-dropdown",
                includeChatOnly: Pref.IncludeChatOnly,
                value: State.code,
                action: Sappy.OnValueChanged
            );

            var content = Props.minimal
                ? dropdown
                : HStack.Create(
                    className: "align-items-center",
                    gap: 3,
                    children: new Children
                    {
                        P.Create(text: State.label),
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        dropdown
                    });

            if (Pref.IncludeChatOnly) return content;

            return State.supportLevel is not SupportLevel.FullySupported || !Props.minimal
                ? VStack.Create(
                    className: Props.minimal ? "align-items-end" : null,
                    children: new Children
                    {
                        content,
                        P.Create(
                            className: new ClassName {
                                "text-right",
                                State.supportLevel switch
                                {
                                    SupportLevel.FullySupported => "text-green",
                                    _ => "text-red"
                                }
                            },
                            text: State.supportLevel switch
                            {
                                SupportLevel.ChatOnly => "Language only supported in chat.",
                                SupportLevel.PartiallySupported => "Language partially supported. Some things may not look right.",
                                SupportLevel.FullySupported => "Language fully supported."
                            })
                    })
                : content;
        }

        private void InitialSetup()
        {
            SetLabel(Pref.Label);
            SetIncludeChatOnly(Pref.IncludeChatOnly);
            OnSaved(Pref.Value);
        }

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        [SapTarget]
        private void OnSaved(Language value)
        {
            SetSupportLevel(value.SupportLevel);
            SetCode(value.Code);
        }

        [SapTarget]
        private void OnValueChanged(string v) => Pref.TargetValue = v;
    }

    [RishValueType]
    public struct UserPrefLanguageDropdownProps
    {
        public RishString userPrefName;
        public bool minimal;
    }

    [RishValueType]
    public struct UserPrefLanguageDropdownState
    {
        public RishString label;
        public bool includeChatOnly;
        public RishString code;
        public SupportLevel supportLevel;
    }
}