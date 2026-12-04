using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class Contextual
    {
        public partial class Entry : RishElement<EntryProps>
        {
            public enum State { Normal, Hovered, Pressed }

            protected override Element Render()
            {
                var entry = Props.entry;
                if (!entry.isValid)
                {
                    return Element.Null;
                }

                var content = AbstractButton.Create(
                    action: OnAction,
                    isDisabled: entry.disabled,
                    normal: Content.Create(entry: Props.entry, state: State.Normal),
                    hovered: Content.Create(entry: Props.entry, state: State.Hovered),
                    pressed: Content.Create(entry: Props.entry, state: State.Pressed));

                if (entry.tooltip.IsEmpty)
                {
                    return content;
                }

                return SimpleTooltip.Create(
                    content: Div.Create(
                        className: "pointer-detection",
                        children: content),
                    text: entry.tooltip);
            }

            private void OnAction() => Props.action?.Invoke(Props.index);

            // TODO: This should be in a separate file
            private partial class Content : RishElement<ContentProps>
            {
                protected override Element Render() => Square.Create(
                    className: new ClassName
                    {
                        "contextual-entry",
                        "px-3",
                        "themed",
                        Props.entry.disabled
                            ? new ClassName { "text-azure--2", "tint-azure--0" }
                            : Props.state == State.Pressed
                                ? new ClassName { "text-azure", "tint-azure--2" }
                                : Props.state == State.Hovered
                                    ? new ClassName { "text-paper", "tint-azure" }
                                    : new ClassName { "text-azure", "tint-azure--0" },
                        "justify-content-center",
                        "pointer-detection"
                    },
                    radius: 2,
                    children: BadgeLabel.Create(
                        className: "pointer-none",
                        badge: Props.entry.icon,
                        label: Props.entry.label));
            }
            [RishValueType]
            public struct ContentProps
            {
                public State state;
                public ContextualEntry entry;
            }
        }

        [RishValueType]
        public struct EntryProps
        {
            public int index;
            public ContextualEntry entry;

            [IgnoreComparison]
            public Action<int> action;
        }
    }

    [RishValueType]
    public struct ContextualEntry
    {
        public RishString icon;
        public RishString label;
        public RishString tooltip;
        public bool disabled;

        [IgnoreComparison]
        public Action action;

        public bool isValid => !label.IsEmpty && !isHidden;
        public bool isHidden;
        public int priority;    // Sorted in the list by ABS value; negative value means it can't be defaulted
    }
}