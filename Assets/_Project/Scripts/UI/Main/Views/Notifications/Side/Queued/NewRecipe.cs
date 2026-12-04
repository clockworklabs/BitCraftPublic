using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class NewRecipe : RishElement<NewRecipeProps>
        {
            protected override Element Render() => AbstractNotification.Create(
                tagIcon: Props.tagIcon,
                tagTitle: Props.tagTitle,
                index: Props.index,
                total: Props.total,
                action: SappyProps.Action,
                content: HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Image.Create(className: "queued-notification-sprite", spriteAddress: Props.spriteAddress),
                        TierBadge.Create(tier: Props.tier),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                H6.Create(text: Props.title),
                                P.Create(text: Props.description, enableRichText: true)
                            })
                    }));
        }

        [RishValueType]
        public struct NewRecipeProps
        {
            public RishString tagIcon;
            public RishString tagTitle;
            public int index;
            public int total;
            public int tier;
            public RishString spriteAddress;
            public RishString title;
            public RishString description;

            [IgnoreComparison]
            public Action action;
        }
    }
}