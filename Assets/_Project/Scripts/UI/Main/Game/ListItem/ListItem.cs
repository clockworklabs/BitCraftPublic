using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ListItem : RishElement<ListItemProps>
    {
        protected override Element Render() => HStack.Create(
            name: Props.attributes.name,
            className: Props.attributes.className + new ClassName
            {
                "list-item",
                "align-items-center",
                "p-2"
            },
            style: Props.attributes.style,
            gap: 2,
            children: new Children
            {
                Props.prefixData,
                H6.Create(className: "flex-grow-1", text: Props.title),
                Props.metadata.IsEmpty ? Element.Null : P.Create(text: Props.metadata),
                Props.actions
            });
    }

    [RishValueType]
    public struct ListItemProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString title;
        public RishString metadata;
        public Children prefixData;
        public Children actions;
    }
}