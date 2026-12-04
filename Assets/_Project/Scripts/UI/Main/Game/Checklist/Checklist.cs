using RishUI;

using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Checklist : RishElement<ChecklistProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var entry in Props.entries)
            {
                children.Add(Entry.Create(context: Props.context, reversed: Props.reversed, check: entry.check, label: entry.label));
            }

            return VStack.Create(gap: 1, children: children);
        }

        // TODO: This should be in a different file
        private partial class Entry : RishElement<EntryProps>
        {
            protected override Element Render()
            {
                var inHUD = Props.context == UIContext.HUD;

                var check = Div.Create(className: new ClassName {
                    "checkbox",
                    "align-items-center",
                    "justify-content-center"
                }, children: new Children
                {
                    inHUD ? Image.Create(spriteAddress: "UI/checkbox-shadow", className: new ClassName
                    {
                        "tint-wine",
                        "absolute-fill",
                        "m-n1"
                    }) : Element.Null,
                    Square.Create(radius: 1, outline: true, className: new ClassName
                    {
                        "absolute-fill",
                        inHUD ? "tint-white" : new ClassName {

                            "themed",
                            "tint-azure"
                        }
                    }),
                    Props.check ? Icon.Create(size: 3, symbol: BasicIcons.Check) : Element.Null
                });
                var label = P.Create(text: Props.label, parseHyperlinks: true);

                return HStack.Create(gap: 2, reversed: Props.reversed, className: new ClassName
                {
                    "align-items-center",
                    inHUD ? new ClassName
                    {
                        "text-white",
                        "text-drop-shadow"
                    } : new ClassName
                    {

                        "themed",
                        "text-azure"
                    },
                    Props.check ? "alpha-5" : string.Empty
                }, children: new Children { check, label });
            }
        }

        [RishValueType]
        public struct EntryProps
        {
            public UIContext context;
            public bool reversed;
            public bool check;
            public RishString label;
        }
    }


    public struct ChecklistEntry
    {
        public bool check;
        public RishString label;

        public ChecklistEntry(bool check, string label)
        {
            this.check = check;
            this.label = label;
        }

        public static implicit operator ChecklistEntry((bool check, string label) entry) =>
            new ChecklistEntry(entry.check, entry.label);
    }

    [RishValueType]
    public struct ChecklistProps
    {
        public UIContext context;
        public bool reversed;
        public RishList<ChecklistEntry> entries;
    }
}