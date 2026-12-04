using RishUI;
using System;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class LargeButton : RishElement<LargeButtonProps>
    {
        public enum Type { Primary, Secondary }

        protected override Element Render() => AbstractButton.Create(
            isDisabled: Props.disabled,
            type: Props.soundType,
            focusable: Props.autoFocus,
            autoFocus: Props.autoFocus,
            submitsForm: Props.submitsForm,
            normal: Content.Create(
                attributes: Props.attributes,
                type: Props.type,
                icon: Props.icon,
                label: Props.label,
                ellipsisPosition: Props.ellipsisPosition,
                hexCoins: Props.hexCoins,
                state: Props.on ? State.Pressed : State.Normal),
            hovered: Content.Create(
                attributes: Props.attributes,
                type: Props.type,
                icon: Props.icon,
                label: Props.label,
                ellipsisPosition: Props.ellipsisPosition,
                hexCoins: Props.hexCoins,
                state: State.Hovered),
            pressed: Content.Create(
                attributes: Props.attributes,
                type: Props.type,
                icon: Props.icon,
                label: Props.label,
                ellipsisPosition: Props.ellipsisPosition,
                hexCoins: Props.hexCoins,
                state: State.Pressed),
            disabled: Content.Create(
                attributes: Props.attributes,
                type: Props.type,
                icon: Props.icon,
                label: Props.label,
                ellipsisPosition: Props.ellipsisPosition,
                hexCoins: Props.hexCoins,
                state: State.Disabled),
            action: SappyProps.Action);
    }

    [RishValueType]
    public struct LargeButtonProps
    {
        /// <summary>
        /// LargeButton is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public LargeButton.Type type;

        public RishString icon;
        public RishString label;
        public TextOverflowPosition? ellipsisPosition;
        public int? hexCoins;

        public bool on;
        public bool disabled;

        public bool autoFocus;
        public bool submitsForm;

        [IgnoreComparison]
        public Action action;

        public ButtonType soundType;
    }
}