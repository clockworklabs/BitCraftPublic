using BitCraft.UI.Randy;
using RishUI;

namespace BitCraft.UI
{
    public partial class SimpleContainer : RishElement<SimpleContainerProps>
    {
        public enum Color { Default, Green, Blue, Red, Yellow }

        protected override Element Render() => Square.Create(
            radius: 2,
            name: Props.attributes.name,
            className: Props.attributes.className + new ClassName
            {
                Props.inModal
                    ? new ClassName
                    {
                        "themed",
                        Props.color switch
                        {
                            Color.Green => new ClassName { "tint-green--10", "dm-tint-mint--05" },
                            Color.Blue => new ClassName { "tint-sea--10", "dm-tint-mint--05" },
                            Color.Red => new ClassName { "tint-red--10", "dm-tint-maroon--05" },
                            Color.Yellow => new ClassName { "tint-yellow--10", "dm-tint-mud--05" },
                            _ => "tint-white--10"
                        }
                    }
                    : Props.color switch
                    {
                        Color.Green => "tint-mint--8",
                        Color.Blue => "tint-azure--8",
                        Color.Red => "tint-maroon--8",
                        Color.Yellow => "tint-mud--8",
                        _ => new ClassName
                        {
                            "themed",
                            "tint-white--60",
                            "dm-tint-wine--95"
                        }
                    },
                Props.showOverflow ? null : "overflow-hidden"
            },
            style: Props.attributes.style,
            children: new Children
            {
                Square.Create(
                    radius: 2,
                    outline: true,
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.inModal
                            ? new ClassName
                            {
                                "themed",
                                Props.color switch
                                {
                                    Color.Green => new ClassName { "tint-green--30", "dm-tint-mint--10" },
                                    Color.Blue => new ClassName { "tint-sea--30", "dm-tint-mint--10" },
                                    Color.Red => new ClassName { "tint-red--30", "dm-tint-maroon--10" },
                                    Color.Yellow => new ClassName { "tint-yellow--30", "dm-tint-mud--10" },
                                    _ => new ClassName { "tint-sand--50", "dm-tint-royal--30" }
                                }
                            }
                            : Props.color == Color.Default
                                ? new ClassName
                                {
                                    "themed",
                                    "tint-white",
                                    "dm-tint-wine"
                                }
                                : "tint-wine--3"
                    }),
                Props.content
            });
    }

    [RishValueType]
    public struct SimpleContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;
        public SimpleContainer.Color color;
        public Element content;

        public bool inModal => context == UIContext.Modal;

        public bool showOverflow;
    }
}