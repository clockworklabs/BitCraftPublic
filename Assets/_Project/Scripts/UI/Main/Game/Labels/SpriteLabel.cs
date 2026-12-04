using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SpriteLabel : RishElement<SpriteLabelProps>
    {
        public enum LabelHierarchy { P, H6, H5 }
        public enum ContainerColor { Green, Yellow, Red, Azure }

        protected override Element Render()
        {
            var hasBackgroundContainer = Props.containerColor.HasValue;

            var className = new ClassName
            {
                hasBackgroundContainer ? "text-white" : string.Empty,
                Props.ellipsis
                    ? new ClassName {
                        "text-nowrap",
                        "text-ellipsis"
                    }
                    : default,
                "flex-shrink-0"
            };

            var content = HStack.Create(
                className: new ClassName
                {
                    "sprite-label",
                    "align-items-center",
                    "flex-shrink-0"
                },
                gap: 1,
                children: new Children
                {
                    Image.Create(spriteAddress: Props.spriteAddress),
                    Props.labelHierarchy switch
                    {
                        LabelHierarchy.P => P.Create(
                            className: className,
                            text: Props.label,
                            enableRichText: true),
                        LabelHierarchy.H6 => H6.Create(
                            className: className,
                            text: Props.label,
                            enableRichText: true),
                        LabelHierarchy.H5 => H5.Create(
                            className: className,
                            text: Props.label,
                            enableRichText: true),
                    }
                }
            );

            return hasBackgroundContainer
                ? Square.Create(
                    className: new ClassName
                    {
                        "px-1",
                        Props.containerColor switch
                        {
                            ContainerColor.Green => "tint-green",
                            ContainerColor.Yellow => "tint-yellow",
                            ContainerColor.Red => "tint-red",
                            ContainerColor.Azure => "tint-azure"
                        }
                    },
                    children: content)
                : content;
        }
    }

    [RishValueType]
    public struct SpriteLabelProps
    {
        public RishString spriteAddress;
        public RishString label;
        public SpriteLabel.ContainerColor? containerColor;
        public SpriteLabel.LabelHierarchy labelHierarchy;
        public bool ellipsis;
    }
}