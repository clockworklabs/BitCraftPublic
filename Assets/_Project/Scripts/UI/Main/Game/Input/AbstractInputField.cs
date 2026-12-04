using System;
using BitCraft.Internationalization;
using Roots;
using RishUI;
using RishUI.Events;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class AbstractInputField : RishElement<AbstractInputFieldProps, AbstractInputFieldState>, IMountingListener
    {
        public static event Action OnChanged;

        public enum Size { Regular, Small }
        public enum Type { Text, Integer, Float }

        private LanguageContext _context;
        private LanguageContext Context
        {
            get => _context;
            set
            {
                _context?.OnLanguageUpdate.Remove(Sappy.OnLanguageUpdate);
                value?.OnLanguageUpdate.Add(Sappy.OnLanguageUpdate);
                _context = value;
            }
        }

        public AbstractInputField()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart);
            RegisterCallback<HoverEndEvent>(OnHoverEnd);

            RegisterCallback<FocusInEvent>(OnFocus);
            RegisterCallback<FocusOutEvent>(OnBlur);
        }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<LanguageContext>();
#if UNITY_EDITOR
            LabelInspection.OnInspection.Add(Sappy.SetInspecting);
#endif
        }
        void IMountingListener.ElementWillUnmount()
        {
            Context = null;
#if UNITY_EDITOR
            LabelInspection.OnInspection.Remove(Sappy.SetInspecting);
#endif
        }

        protected override Element Render()
        {
            var inModal = Props.context == UIContext.Modal;
            var showDisplayValue = !Props.displayValue.IsEmpty && !State.focused && (!Props.displayValueIsPlaceholder || Props.value.IsEmpty);
            var isPlaceholder = showDisplayValue && Props.displayValueIsPlaceholder;
            var displayedValue = showDisplayValue ? Props.displayValue : Props.value;
            if (Props.skipI18N || !showDisplayValue)
            {
                displayedValue = I18N.Unsanitize(displayedValue.value?.Replace(I18N.NO_LOCALIZATION_MARKER, ""));
            }
            else
            {
                displayedValue = I18N.Get(displayedValue, Context.Language);
            }

            var textInputClassName = new ClassName
            {
                "flex-grow-1",
                "align-self-stretch",
                "input-field"
            };

            var textElementClassName = new ClassName
            {
                "p",
                Props.alignment switch
                {
                    TextAnchor.UpperLeft => "text-upper-left",
                    TextAnchor.UpperCenter => "text-upper-center",
                    TextAnchor.UpperRight => "text-upper-right",
                    TextAnchor.MiddleLeft => "text-middle-left",
                    TextAnchor.MiddleCenter => "text-middle-center",
                    TextAnchor.MiddleRight => "text-middle-right",
                    TextAnchor.LowerLeft => "text-lower-left",
                    TextAnchor.LowerCenter => "text-lower-center",
                    TextAnchor.LowerRight => "text-lower-right"
                }
            };

            var textInput = InputField.Create(
                className: textInputClassName,
                type: showDisplayValue || Props.type == Type.Text
                    ? InputField.Type.Text
                    : Props.type == Type.Integer
                        ? InputField.Type.Integer
                        : InputField.Type.Float,
                isPassword: !isPlaceholder && Props.isPassword,
                textElementClassName: textElementClassName,
                value: displayedValue,
                updateOnEveryKeystroke: Props.updateOnEveryKeystroke,
                multiline: Props.multiline,
                readOnly: Props.disabled,
                maxLength: Props.maxLength,
                autoFocus: Props.autoFocus,
                richTextEnabled: Props.richTextEnabled,
                onChange: Sappy.OnChange);

#if UNITY_EDITOR
            var content = State.inspecting && showDisplayValue
                ? Div.Create(
                    className: new ClassName
                    {
                        textInputClassName,
                        "pointer-detection"
                    },
                    style: new Style
                    {
                        padding = new StyleLengthsShorthand(30, 0)
                    },
                    children: P.Create(className: textElementClassName, text: displayedValue))
                : textInput;
#else
            var content = textInput;
#endif

            var border = Square.Create(
                key: 1,
                radius: 2,
                outline: true,
                className: new ClassName
                {
                    "absolute-fill",
                    inModal ? "themed" : string.Empty,
                    Props.invalid
                        ? Props.disabled
                            ? "tint-red--2"
                            : State.focused
                                ? "tint-red"
                                : State.hovered
                                    ? "tint-red--5"
                                    : "tint-red--2"
                        : inModal
                            ? Props.disabled
                                ? "tint-azure--2"
                                : State.focused
                                    ? "tint-azure"
                                    : State.hovered
                                        ? "tint-azure--5"
                                        : "tint-azure--2"
                            : Props.disabled
                                ? "tint-white--2"
                                : State.focused
                                    ? "tint-white"
                                    : State.hovered
                                        ? "tint-white--5"
                                        : "tint-white--2",
                    "pointer-none"
                });

            return Div.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + new ClassName
                {
                    "input",
                    Props.size == Size.Small ? "small-input" : null,
                    inModal
                        ? new ClassName
                        {
                            "themed",
                            isPlaceholder || Props.disabled
                                ? "text-azure--2"
                                : "text-azure"
                        }
                        : new ClassName
                        {
                            isPlaceholder || Props.disabled
                                ? "text-white--2"
                                : "text-white"
                        }
                },
                style: Props.attributes.style,
                children: new Children
                {
                    Props.context == UIContext.HUD
                        ? Square.Create(
                            key: 2,
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-wine--30"
                            },
                            radius: 2)
                        : Element.Null,
                    HStack.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.leftChildren.Count > 0
                                ? "input-children"
                                : "input-no-left-children",
                            "align-items-center"
                        },
                        gap: 1,
                        children: new Children
                        {
                            Props.leftChildren,
                            content,
                            Props.rightChildren
                        }),
                    border
                });
        }

        [SapTarget]
        private void OnChange(string v)
        {
            // var newValue = v.Replace("<style=p><noparse>", string.Empty).Replace("</noparse></style>", string.Empty);
            // if (newValue == Props.value)
            // {
            //     return;
            // }

            if (v == Props.displayValue && Props.value.Length == 0) return;

            OnChanged?.Invoke();

            Props.onChange?.Invoke(v);
        }

        private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);
        private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);

        private void OnFocus(FocusInEvent evt) => SetFocused(true);
        private void OnBlur(FocusOutEvent evt) => SetFocused(false);

        [SapTarget]
        private void OnLanguageUpdate() => Dirty();

#if UNITY_EDITOR
        [SapTarget]
        private void SetInspecting(bool value) => RishSetInspecting(value);
#endif
    }

    [RishValueType]
    public struct AbstractInputFieldProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public AbstractInputField.Size size;
        public AbstractInputField.Type type;

        public RishString value;
        public RishString displayValue;
        public bool displayValueIsPlaceholder;
        public bool skipI18N;
        public int? maxLength;
        public bool autoFocus;

        public bool updateOnEveryKeystroke;

        public bool richTextEnabled;

        public bool disabled;
        public bool invalid;
        public bool multiline;
        public bool isPassword;

        [DefaultValue(TextAnchor.MiddleCenter)]
        public TextAnchor alignment;

        public Action<string> onChange;

        public Children leftChildren;
        public Children rightChildren;
    }

    [RishValueType]
    public struct AbstractInputFieldState
    {
        public bool hovered;
        public bool focused;
#if UNITY_EDITOR
        public bool inspecting;

        [Default]
        private static AbstractInputFieldState Default => new() { inspecting = LabelInspection.Inspecting };
#endif
    }
}