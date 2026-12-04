using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineItem : RishElement<InlineItemProps>
    {
        protected override Element Render() => ItemDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.Name,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconAssetName,
                hyperlink: Hyperlinks.CreateItemHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineItemProps
    {
        public int id;
    }
}