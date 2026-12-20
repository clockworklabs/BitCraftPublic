using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionUnlocks : RishElement<ProgressionUnlocksProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    className: "flex-grow-1",
                    children: new Children
                    {
                        HStack.Create(
                            className: "p-2",
                            gap: 2,
                            children: new Children
                            {
                                H5.Create(className: "compendium-progression-lv-column", text: "LV"),
                                H5.Create(text: "Unlocks"),
                            }),
                        VStack.Create(
                            className: "bg-azure--20",
                            children: new Children
                            {
                                SimpleProgressBar.Create(value: Props.progress),
                                HStack.Create(
                                    gap: 3,
                                    children: new Children
                                    {
                                        Div.Create(
                                            className: new ClassName
                                            {
                                                "position-absolute",
                                                "compendium-progression-lv-bar",
                                                "themed",
                                                "bg-azure",
                                                "top-0",
                                                "bottom-0",
                                                "left-0"
                                            }),
                                        HStack.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "py-3",
                                                "px-2",
                                                "justify-content-between"
                                            },
                                            children: new Children
                                            {
                                                H6.Create(text: $"{{0}} / {{1}} EXP|~{Props.experience}|~{Props.nextTarget}"),
                                                P.Create(text: $"{{0}} EXP to {{1}}|~{Props.nextTarget - Props.experience}|~{Props.level + 1}")
                                            })
                                    }),
                            }),
                        ProgressionUnlocksList.Create(id: Props.id, level: Props.level),
                    });
            }
        }

        [RishValueType]
        public struct ProgressionUnlocksProps
        {
            public int id;
            public int level;
            public int experience;
            public int nextTarget;
            public float progress;
        }
    }
}