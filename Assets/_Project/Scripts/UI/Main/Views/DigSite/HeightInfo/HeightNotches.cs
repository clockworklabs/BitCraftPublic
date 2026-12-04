using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightNotches : RishElement<DigSiteNotchesProps>
        {
            protected override Element Render()
            {
                var start = Props.elevation - Props.amountOfNotches / 2;
                var end = Props.elevation + Props.amountOfNotches / 2;

                var notches = new Children();
                for (var i = start; i <= end; i++)
                {
                    notches.Add(HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            i > 0 ? P.Create(text: i.ToString()) : Element.Null,
                            FlexibleRTL.Create(className: "flex-grow-1")
                        }));
                }

                return VStack.Create(
                    reversed: true,
                    className: new ClassName
                    {
                        "flex-basis-50",
                        "justify-content-between"
                    },
                    children: notches
                );
            }
        }

        [RishValueType]
        public struct DigSiteNotchesProps
        {
            public int elevation;
            public int amountOfNotches;
        }
    }
}