using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ComingSoon : RishElement<ComingSoonProps, ComingSoonState>
    {
        protected override Element Render()
        {
            return Square.Create(
                radius: 2,
                className: new ClassName
                {
                    "absolute-fill",
                    "tint-red--1",
                    "overflow-hidden",
                    "align-items-center",
                    "justify-content-center"
                },
                children: new Children
                {
                    Square.Create(
                        radius: 2,
                        outline: true,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "tint-red"
                        }),
                    Div.Create(className: new ClassName {
                        "text-middle-center",
                        "text-red",
                        "align-items-center",
                        "justify-content-center"
                    }, style: new Style
                    {
                        width = 400,
                        height = 86
                    }, children: new Children
                    {
                        Image.Create(
                            className: "absolute-fill",
                            spriteAddress: "UI/comingsoon-background"),
                        H5.Create(text: "Coming Soon")
                    })
                });
        }
    }

    [RishValueType]
    public struct ComingSoonProps { }

    [RishValueType]
    public struct ComingSoonState { }
}
