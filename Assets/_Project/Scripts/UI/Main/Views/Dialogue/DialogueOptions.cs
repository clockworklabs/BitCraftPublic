using System;
using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class DialogueOptions : RishElement<DialogueOptionsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            for (int i = 0; i < Props.options.Count; i++)
            {
                var opt = Props.options[i];
                if (string.IsNullOrWhiteSpace(opt.text) && string.IsNullOrWhiteSpace(opt.icon)) continue;

                children.Add(RightLargeButton.Create(
                    type: LargeButton.Type.Primary,
                    label: $"{{0}}. {{1}}|~{children.Count + 1}|~{opt.text}",
                    ellipsisPosition: TextOverflowPosition.End,
                    icon: opt.icon,
                    disabled: opt.disabled,
                    action: () =>
                    {
                        opt.action?.Invoke();
                        Props.dismissDialogueAction?.Invoke();
                    },
                    soundType: ButtonType.DialogueOption));
            }

            return VStack.Create(
                gap: 2,
                className: new ClassName
                {
                    "pointer-detection",
                    "position-absolute",
                    "dialogue-options",
                    "right-0"
                },
                children: children
            );
        }
    }

    [RishValueType]
    public struct DialogueOptionsProps
    {
        public RishList<DialogueOptionProps> options;

        [IgnoreComparison]
        public Action dismissDialogueAction;
    }

    [RishValueType]
    public struct DialogueOptionProps
    {
        public RishString icon;
        public RishString text;
        public bool disabled;

        [IgnoreComparison]
        public Action action;
    }
}