using RishUI;
using UnityEngine.UIElements;


namespace BitCraft.UI.Randy
{
    public partial class ButtonLabel : RishElement<ButtonLabelProps>
    {
        protected override Element Render() => HStack.Create(
            className: "align-items-center",
            gap: 2,
            children: new Children
            {
                Props.icon.IsEmpty
                    ? Element.Null
                    : SmallBadge.Create(icon: Props.icon),
                H5.Create(
                    className: Props.ellipsisPosition switch
                        {
                            TextOverflowPosition.End => "text-ellipsis-end",
                            TextOverflowPosition.Start => "text-ellipsis-start",
                            TextOverflowPosition.Middle => "text-ellipsis-middle",
                            _ => null
                        },
                    text: Props.label)
            });
    }

    [RishValueType]
    public struct ButtonLabelProps
    {
        public RishString icon;
        public RishString label;
        public TextOverflowPosition? ellipsisPosition;
    }
}