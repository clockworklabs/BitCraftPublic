using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class Pages : RishElement<PagesProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                for (var i = 0; i < DrawersCount; i++)
                {
                    children.Add(Icon.Create(size: 1, symbol: BasicIcons.MapMarkerMiniPlayer));
                }

                return Div.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "left-100",
                        "top-50",
                        "text-wine--30",
                        "ml-h1",
                        "translate-y"
                    },
                    children: new Children
                    {
                        VStack.Create(children: children),
                        MotionDiv.Create(
                            className: "position-absolute",
                            animate: new Target
                            {
                                top = Length.Percent(100f / DrawersCount * Props.index),
                                transition = new Transition(Spring)
                            },
                            children: Icon.Create(className: "text-white", size: 1, symbol: BasicIcons.MapMarkerMiniPlayer))
                    });
            }
        }

        [RishValueType]
        public struct PagesProps
        {
            public int index;
        }
    }
}