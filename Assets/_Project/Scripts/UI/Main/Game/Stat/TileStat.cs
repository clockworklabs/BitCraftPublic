using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TileStat : RishElement<TileStatProps>
    {
        protected override Element Render()
        {
            var notEnough = Props.count < Props.required;

            return Div.Create(
                children: new Children
                {
                    SimpleContainer.Create(
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "p-3",
                                "align-children-center"
                            },
                            gap: 2,
                            children: new Children
                            {
                                Image.Create(className: Props.largeIcon ? "requirement-large-icon" : "requirement-icon", spriteAddress: Props.iconSpriteAddress),
                                VStack.Create(
                                    className: "text-left",
                                    gap: 2,
                                    children: new Children
                                    {
                                        P.Create(text: Props.name),
                                        H6.Create(className: notEnough ? "text-red" : string.Empty, text: $"{{0}} / {{1}}|~{Props.count}|~{Props.required}"),
                                        Props.body.IsValid ? Props.body : Element.Null
                                    })
                            })),
                    notEnough
                        ? Div.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "right-0",
                                "m-nh1"
                            },
                            children: SmallBadge.Insufficient)
                        : Element.Null
                });
        }
    }

    [RishValueType]
    public struct TileStatProps
    {
        public RishString name;
        public RishString iconSpriteAddress;
        public bool largeIcon;
        public int count;
        public int required;
        public Element body;
    }
}