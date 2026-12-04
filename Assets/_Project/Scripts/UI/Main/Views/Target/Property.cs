using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class Property : RishElement<PropertyProps>
        {
            public enum IconColor { Neutral, Positive, Negative }

            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "themed",
                    "text-azure"
                },
                gap: 2,
                children: new Children
                {
                    Props.icon.IsEmpty
                        ? Element.Null
                        : Icon.Create(
                            className: Props.iconColor switch
                            {
                                IconColor.Neutral => null,
                                IconColor.Positive => "text-green",
                                IconColor.Negative => "text-red"
                            },
                            size: 1,
                            symbol: Props.icon),
                    Props.bolded ? P.Create(text: Props.text) : H6.Create(text: Props.text)
                });
        }

        [RishValueType]
        public struct PropertyProps
        {
            public RishString text;
            public bool bolded;
            public RishString icon;
            public Property.IconColor iconColor;

            public bool IsEmpty => text.IsEmpty && icon.IsEmpty;

            public static PropertyProps Bolded(RishString text) => new() { text = text, bolded = true };
            public static PropertyProps Bolded(RishString text, RishString icon, Property.IconColor iconColor) => new() { text = text, bolded = true, icon = icon, iconColor = iconColor };

            public static implicit operator PropertyProps(RishString text) => new() { text = text };
        }
    }
}