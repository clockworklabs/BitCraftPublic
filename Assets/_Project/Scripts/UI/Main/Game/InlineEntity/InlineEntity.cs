using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class InlineEntity : RishElement<InlineEntityProps>
    {
        public enum SpriteSize { Small, Medium, Large }

        protected override Element Render() => HStack.Create(
            className: "flex-nowrap",
            gap: 1,
            children: new Children
            {
                Props.spriteAddress.IsEmpty
                    ? Element.Null
                    : Image.Create(
                        className: Props.spriteSize switch
                        {
                            SpriteSize.Small => "ie-sm-icon",
                            SpriteSize.Medium => "ie-md-icon",
                            SpriteSize.Large => "ie-lg-icon",
                        },
                        spriteAddress: Props.spriteAddress),
                H6.Create(
                    className: new ClassName
                    {
                        "text-nowrap",
                        "text-ellipsis"
                    },
                    text: Props.hyperlink.IsEmpty ? Props.name : Props.hyperlink,
                    parseHyperlinks: !Props.hyperlink.IsEmpty)
            });
    }

    [RishValueType]
    public struct InlineEntityProps
    {
        public InlineEntity.SpriteSize spriteSize;
        public RishString spriteAddress;
        public RishString name;
        public RishString hyperlink;
    }
}