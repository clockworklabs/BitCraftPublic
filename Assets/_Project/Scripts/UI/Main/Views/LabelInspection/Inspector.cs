using System;
using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LabelInspectionModal
    {
        public partial class Inspector : RishElement<InspectorProps, InspectorState>, IMountingListener, IPropsListener
        {
            private Language _language;
            private Language Language
            {
                get => _language;
                set
                {
                    if (_language == value) return;

                    _language = value;

                    if (value != null)
                    {
                        Setup(value);
                    }
                }
            }

            void IMountingListener.ElementDidMount()
            {
                Language.OnLoaded.Add(Sappy.OnLanguageLoaded);
            }

            void IMountingListener.ElementWillUnmount()
            {
                Language.OnLoaded.Remove(Sappy.OnLanguageLoaded);
            }

            void IPropsListener.PropsDidChange()
            {
                Language = Languages.Get(Props.languageHashCode);
            }
            void IPropsListener.PropsWillChange()
            {
                Language = null;
            }

            protected override Element Render()
            {
                var header = Props.title.IsEmpty && !Props.editable
                    ? Element.Null
                    : HStack.Create(
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            H5.Create(text: Props.title),
                            Props.editable
                                ? State.editable
                                    ? HStack.Create(
                                        className: "align-items-center",
                                        gap: 3,
                                        children: new Children
                                        {
                                            P.Create(text: $"ID: {{0}}|~{State.id}"),
                                            State.validated.HasValue
                                                ? SimpleTooltip.Create(
                                                    text: State.validated.Value.ToString("o"),
                                                    content: SmallBadge.Sufficient)
                                                : Element.Null,
                                            State.editing
                                                ? HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 1,
                                                    children: new Children
                                                    {
                                                        SmallButton.Create(action: Sappy.SaveEdit, icon: BasicIcons.Check),
                                                        SmallButton.Create(action: Sappy.CancelEdit, icon: BasicIcons.Cross),
                                                    })
                                                : SmallButton.Create(action: Sappy.StartEdit, icon: BasicIcons.Pencil)
                                        })
                                    : P.Create(className: "text-red", text: "Not in CSV")
                                : Element.Null
                        });

                var raw = VStack.Create(
                    gap: 1,
                    children: new Children
                    {
                        H6.Create(text: Props.editable ? "Key" : "Raw"),
                        P.Create(text: Props.text, skipI18N: true),
                    });
#if UNITY_EDITOR
                const string label = "CSV";
#else
                const string label = "Translation";
#endif

                var content = !Props.editable || State.editable
                    ? VStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            H6.Create(text: Props.editable ? label : "Localized Result"),
                            State.editing
                                ? TextInput.Create(value: State.editedText, updateOnEveryKeystroke: true, onChange: Sappy.SetEditedText)
                                : P.Create(text: Props.editable ? State.textInFile : Props.text, skipI18N: Props.editable),
                        })
                    : Element.Null;

                return VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        header,
                        raw,
                        content,
                    });
            }

            [SapTarget]
            private void StartEdit() => SetEditedText(State.textInFile);

            [SapTarget]
            private void CancelEdit() => SetEditedText((string)null);

            [SapTarget]
            private void SaveEdit()
            {
#if UNITY_EDITOR
                Language.OverrideCsvRaw(State.id, State.editedText);
#else
                Language.CorrectTranslation(State.id, State.editedText);
#endif
                CancelEdit();
            }

            [SapTarget]
            private void SetEditedText(string v) => SetEditedText((RishString)v);

            [SapTarget]
            private void OnLanguageLoaded(Language language)
            {
                if (language != Language) return;

                Setup(language);
            }

            private void Setup(Language language)
            {
                var id = language.GetIndex(Props.text);
                SetId(id);
                SetTextInFile(language.GetRaw(id));
                if (language.TryGetValidatedDateTime(id, out var validatedDateTime))
                {
                    SetValidated(validatedDateTime);
                }
                else
                {
                    SetValidated(null);
                }
            }
        }

        [RishValueType]
        public struct InspectorProps
        {
            public RishString title;
            public RishString text;
            public bool editable;
            public int languageHashCode;
        }

        [RishValueType]
        public struct InspectorState
        {
            public int id;
            public RishString textInFile;
            public DateTime? validated;
            public RishString editedText;

            public bool editable => id > 0 && !textInFile.IsEmpty;
            public bool editing => !editedText.IsEmpty;
        }
    }
}