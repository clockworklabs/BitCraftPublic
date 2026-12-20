using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class Stat : RishElement<StatProps>
        {
            protected override Element Render() => HStack.Create(
                gap: 2,
                children: new Children
                {
                    P.Create(text: Props.name),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    Props.current != Props.value
                        ? H6.Create(text: FormatValue(Props.current))
                        : Element.Null,
                    Props.current != Props.value
                        ? Icon.Create(size: 1, symbol: BasicIcons.ArrowRight)
                        : Element.Null,
                    H6.Create(text: FormatValue(Props.value)),
                });

            private string FormatValue(float value) => Props.multiplier ? $"{{0}}×|~{value:0.##}" : $"{value:0}";
        }

        [RishValueType]
        public struct StatProps
        {
            public RishString name;
            public float current;
            public float value;
            public bool multiplier;
        }
    }
}
