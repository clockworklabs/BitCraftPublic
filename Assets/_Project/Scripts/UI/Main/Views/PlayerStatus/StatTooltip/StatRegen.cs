using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class StatRegen : RishElement<StatRegenProps>
        {
            protected override Element Render()
            {
                var tick = Props.tick;
                var rate = Props.rate;

                if (Mathf.Abs(rate) < 0.999f && tick < 59.999f) //per min
                {
                    rate = rate * 60f / tick;
                    tick = 60;
                }
                if (Mathf.Abs(rate) < 0.999f && tick < 3599.999f) //per hour
                {
                    rate = rate * 3600f / tick;
                    tick = 3600;
                }

                return Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-azure--10"
                    },
                    radius: 1,
                    children: VStack.Create(
                        className: "p-2",
                        gap: 2,
                        children: new Children
                        {
                            P.Create(className: "alpha-70", text: Props.title),
                            P.Create(text: $"{{0}}{{1}}/{{2}}|~{(rate > 0 ? "+" : string.Empty)}|~{rate:0.##}|~{TimeFormat.Short(tick)}")
                        }));
            }
        }

        [RishValueType]
        public struct StatRegenProps
        {
            public RishString title;
            public float rate;
            public float tick;
        }
    }
}