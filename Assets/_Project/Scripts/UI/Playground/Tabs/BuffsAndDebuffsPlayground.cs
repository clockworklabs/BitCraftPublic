using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab BuffsAndDebuffsTab => new()
        {
            title = "Buffs & Debuffs",
            hudContent = BuffsAndDebuffsPlayground.Create()
        };

        public partial class BuffsAndDebuffsPlayground : RishElement
        {
            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "top-50",
                    "left-50",
                    "translate-middle"
                },
                children: new Children
                {
                    HStack.Create(
                        gap: 1,
                        reversed: true,
                        className: "buffs-and-debuffs",
                        children: new Children
                        {
                            Buff.Create(
                                key: 1,
                                context: UIContext.HUD,
                                name: "Conditional buff",
                                description: "Description",
                                iconName: BasicIcons.Placeholder,
                                startTime: 0,
                                duration: -1),
                            Buff.Create(
                                key: 2,
                                context: UIContext.HUD,
                                name: "Temporal buff",
                                description: "Description",
                                iconName: BasicIcons.Placeholder,
                                startTime: (int)(ServerTime.CurrentTime / 1000),
                                duration: 30)
                        }),
                    Div.Create(className: "buffs-and-debuffs-spacer"),
                    HStack.Create(
                        gap: 1,
                        className: "buffs-and-debuffs",
                        children: new Children
                        {
                            Debuff.Create(
                                key: 1,
                                context: UIContext.HUD,
                                name: "Conditional debuff",
                                description: "Description",
                                iconName: BasicIcons.Placeholder,
                                startTime: 0,
                                duration: -1),
                            Debuff.Create(
                                key: 2,
                                context: UIContext.HUD,
                                name: "Temporal debuff",
                                description: "Description",
                                iconName: BasicIcons.Placeholder,
                                startTime: (int)(ServerTime.CurrentTime / 1000),
                                duration: 15)
                        })
                });
        }
    }
}