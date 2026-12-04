using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class AbstractEmpireEmblem : RishElement<AbstractEmpireEmblemProps>
    {
        protected override Element Render()
        {
            var icon = EmpireIconDesc.Get(Props.iconId).IconUnicode;
            var shape = EmpireIconDesc.Get(Props.shapeId).IconUnicode;
            var iconColor = EmpireColorDesc.Get(Props.primaryColorId).Color1;
            var secondaryColor = EmpireColorDesc.Get(Props.secondaryColorId);
            var shapeColor = secondaryColor.Color1;
            var backgroundColor = secondaryColor.Color2;

            return Div.Create(
                name: Props.containerAttributes.name,
                className: Props.containerAttributes.className,
                style: Props.containerAttributes.style + (Props.solidBackground ? new Style { backgroundColor = backgroundColor } : default),
                children: new Children
                {
                    !Props.containerSpriteAddress.IsEmpty
                        ? Image.Create(
                            className: "absolute-fill",
                            tintColor: backgroundColor,
                            scaleMode: ScaleMode.ScaleToFit,
                            spriteAddress: Props.containerSpriteAddress)
                        : Element.Null,
                    Div.Create(
                        name: Props.emblemAttributes.name,
                        className: Props.emblemAttributes.className + new ClassName
                        {
                            "justify-content-center",
                            "align-items-center"
                        },
                        style: Props.emblemAttributes.style,
                        children: new Children
                        {
                            Icon.Create(
                                style: new Style { color = shapeColor },
                                size: true,
                                symbol: shape),
                            Div.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "w-50",
                                    "mx-50",
                                    "h-50",
                                    "mh-50"
                                },
                                children: Icon.Create(
                                    style: new Style { color = iconColor },
                                    size: true,
                                    symbol: icon,
                                    showOutline: true,
                                    outlineStyle: new Style { color = shapeColor }))
                        })
                });
        }
    }

    [RishValueType]
    public struct AbstractEmpireEmblemProps
    {
        [Expand]
        public VisualAttributes containerAttributes;
        [Expand]
        public VisualAttributes emblemAttributes;

        public int iconId;
        public int shapeId;
        public int primaryColorId;
        public int secondaryColorId;

        public bool solidBackground;
        public RishString containerSpriteAddress;
    }
}