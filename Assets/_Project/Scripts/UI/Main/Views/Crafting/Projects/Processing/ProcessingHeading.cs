using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProcessingHeading : RishElement<ProcessingHeadingProps>
        {
            protected override Element Render() => HStack.Create(
                className: new ClassName { "projects-heading", "align-items-stretch", "text-middle" },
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
                            // Square.Create(
                            //     className: new ClassName
                            //     {
                            //         "p-2",
                            //         "themed",
                            //         "tint-sand--3",
                            //         "justify-content-center",
                            //         Props.processingLimitReached
                            //             ? "text-red"
                            //             : "text-azure"
                            //     },
                            //     children: P.Create(
                            //         text: Props.queueTime > 0f
                            //             ? $"{TimeFormat.Short(Props.queueTime)} queue time"
                            //             : "No queue time")),
                            Square.Create(
                                className: new ClassName
                                {
                                    "p-2",
                                    "themed",
                                    "tint-sand--3",
                                    "justify-content-center",
                                    Props.processingLimitReached
                                        ? "text-red"
                                        : "text-azure"
                                },
                                children: P.Create(text: $"{{0}}/{{1}}|~{Props.processingCount}|~{Props.maxProcessingCount}")),
                            H6.Create(text: "Processing")
                        })
                });
        }

        [RishValueType]
        public struct ProcessingHeadingProps
        {
            public ulong entityId;

            public int playerCount;
            public int playerLimit;
            public int processingCount;
            public int maxProcessingCount;

            public float queueTime;

            public bool playerLimitReached => playerCount >= playerLimit;
            public bool processingLimitReached => processingCount >= maxProcessingCount;
        }
    }
}