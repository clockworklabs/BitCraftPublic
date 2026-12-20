using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LabelInspectionModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>
        {
            protected override Element Render()
            {
                var pieces = Props.text.value.Split(I18N.TEMPLATE_SEPARATOR);
                var children = new Children();
                foreach (var piece in pieces)
                {
                    children.Add(Inspector.Create(
                        title: $"Piece {{0}}|~{children.Count + 1}",
                        text: piece,
                        editable: !Props.languageHashCode.HasValue || Props.languageHashCode.Value == State.languageHashCode,
                        languageHashCode: State.languageHashCode));
                }

                return LanguageContext.Create(
                    languageHashCode: State.languageHashCode,
                    children: VStack.Create(
                        gap: 4,
                        children: new Children
                        {
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "justify-content-between",
                                            "align-items-center"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            P.Create(text: "Language"),
                                            FlexibleRTL.Create(className: "flex-grow-1"),
                                            LanguageDropdown.Create(
                                                className: "settings-dropdown",
                                                value: State.languageCode,
                                                action: Sappy.SetLanguageCode)
                                        }),
                                    FlexibleRTL.Create()
                                }),
                            Inspector.Create(text: Props.text, languageHashCode: State.languageHashCode),
                            children
                        }));
            }

            [SapTarget]
            private void SetLanguageCode(string v) => SetLanguageCode((RishString)v);

            private void SetLanguageCode(RishString v)
            {
                RishSetLanguageCode(v);
                SetLanguageHashCode(v.value.GetHashCode());
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public RishString text;
            public int? languageHashCode;
        }

        [RishValueType]
        public struct ContentState
        {
            public RishString languageCode;
            public int languageHashCode;

            [Default]
            private static ContentState Default
            {
                get
                {
                    var language = UserPrefs.Language.Value;
                    return new ContentState
                    {
                        languageCode = language.Code,
                        languageHashCode = language.HashCode
                    };
                }
            }
        }
    }
}