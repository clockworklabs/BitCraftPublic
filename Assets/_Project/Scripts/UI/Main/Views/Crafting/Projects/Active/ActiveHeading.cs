using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveHeading : RishElement<ActiveHeadingProps>
        {
            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "projects-heading",
                    "align-items-stretch",
                    "text-middle"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: $"{{0}} Projects|~{Props.playerCount}"),
                    Square.Create(
                        className: new ClassName
                        {
                            "p-2",
                            "themed",
                            "tint-sand--3",
                            "justify-content-center",
                            Props.playerLimitReached
                                ? "text-red"
                                : "text-azure"
                        },
                        children: P.Create(
                            text: Props.playerLimitReached
                                ? "Reached project limit"
                                : $"Can start {{0}} projects|~{Props.playerLimit - Props.playerCount}")),
                    HStack.Create(
                        className: "flex-grow-1",
                        gap: 2,
                        reversed: true,
                        children: new Children
                        {
                            H6.Create(text: "Crafting"),
                            Square.Create(
                                className: new ClassName
                                {
                                    "p-2",
                                    "themed",
                                    "tint-sand--3",
                                    "justify-content-center",
                                    Props.craftingLimitReached
                                        ? "text-red"
                                        : "text-azure"
                                },
                                children: P.Create(text: $"{{0}}/{{1}}|~{Props.craftingCount}|~{Props.maxCraftingCount}"))
                        })
                });
        }

        [RishValueType]
        public struct ActiveHeadingProps
        {
            public ulong entityId;

            public int playerCount;
            public int playerLimit;
            public int craftingCount;
            public int maxCraftingCount;

            public float queueTime;

            public bool playerLimitReached => playerCount >= playerLimit;
            public bool craftingLimitReached => craftingCount >= maxCraftingCount;
        }
    }
}