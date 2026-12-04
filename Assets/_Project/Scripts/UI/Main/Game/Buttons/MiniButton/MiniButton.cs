using RishUI;
using System;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MiniButton : RishElement<MiniButtonProps>
    {
        protected override Element Render() => Props.icon.IsEmpty
            ? Element.Null
            : AbstractButton.Create(
                type: Props.soundType,
                isDisabled: Props.disabled,
                normal: Content.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    icon: Props.icon,
                    state: Props.on
                        ? ContentState.Pressed
                        : ContentState.Normal),
                hovered: Content.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    icon: Props.icon,
                    state: ContentState.Hovered),
                pressed: Content.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    icon: Props.icon,
                    state: ContentState.Pressed),
                disabled: Content.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    icon: Props.icon,
                    state: ContentState.Disabled),
                action: OnAction);

        private void OnAction() => Props.action?.Invoke();
    }

    [RishValueType]
    public struct MiniButtonProps
    {
        /// <summary>
        /// MiniButton is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public RishString icon;

        public bool on;

        public bool disabled;

        [IgnoreComparison]
        public Action action;

        public ButtonType soundType;
    }
}