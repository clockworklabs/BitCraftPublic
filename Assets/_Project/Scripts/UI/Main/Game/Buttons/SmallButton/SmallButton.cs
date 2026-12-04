using RishUI;

using System;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SmallButton : RishElement<SmallButtonProps>
    {
        public enum Type { Primary, Secondary }

        protected override Element Render() => AbstractButton.Create(
            type: Props.soundType,
            isDisabled: Props.disabled,
            normal: Content.Create(
                attributes: Props.attributes,
                context: Props.context,
                type: Props.type,
                irreversible: Props.irreversible,
                icon: Props.icon,
                label: Props.label,
                pip: Props.pip,
                state: Props.defaultVisualState),
            hovered: Content.Create(
                attributes: Props.attributes,
                context: Props.context,
                type: Props.type,
                irreversible: Props.irreversible,
                icon: Props.icon,
                label: Props.label,
                pip: Props.pip,
                state: VisualState.Hovered),
            pressed: Content.Create(
                attributes: Props.attributes,
                context: Props.context,
                type: Props.type,
                irreversible: Props.irreversible,
                icon: Props.icon,
                label: Props.label,
                pip: Props.pip,
                state: VisualState.Pressed),
            disabled: Content.Create(
                attributes: Props.attributes,
                context: Props.context,
                type: Props.type,
                irreversible: Props.irreversible,
                icon: Props.icon,
                label: Props.label,
                pip: Props.pip,
                state: VisualState.Disabled),
            submitsForm: Props.submitsForm,
            action: Sappy.DoAction);

        [SapTarget]
        private void DoAction()
        {
            if (Props.irreversible) return;

            Action();
        }
    }

    [RishValueType]
    public struct SmallButtonProps
    {
        /// <summary>
        /// SmallButton is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;
        public SmallButton.Type type;

        public SmallButton.VisualState defaultVisualState;

        public RishString icon;
        public RishString label;

        public int pip;

        public bool irreversible;

        public bool disabled;
        public bool submitsForm;

        public Action action;

        public ButtonType soundType;
    }
}