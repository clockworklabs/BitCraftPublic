using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Group : RishElement<ProcessingGroupProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 2,
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure--70",
                            "align-items-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            H5.Create(key: 1, text: $"{Props.number}"),
                            Icon.Create(size: 3, symbol: Props.icon),
                            H5.Create(key: 2, text: Props.title),
                            Props.otherNumber > 0
                                ? P.Create(text: $"+ {{0}} other player projects|~{Props.otherNumber}")
                                : Element.Null,
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            Props.actionLabel.IsEmpty
                                ? Element.Null
                                : SmallButton.Create(
                                    label: Props.actionLabel,
                                    type: Props.isActionSecondary
                                        ? SmallButton.Type.Secondary
                                        : SmallButton.Type.Primary,
                                    action: SappyProps.Action)
                        }),
                    Grid.Create(
                        gap: 1,
                        alignment: Grid.Alignment.Left,
                        children: Props.children)
                });
        }

        [RishValueType]
        public struct ProcessingGroupProps
        {
            public int number;
            public RishString icon;
            public RishString title;
            public int otherNumber;
            public RishString actionLabel;
            public bool isActionSecondary;

            public Children children;
            
            public Action action;
        }
    }
}